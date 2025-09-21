using Microsoft.Win32;
using MQTTnet;
using MQTTnet.Protocol;
using Newtonsoft.Json;
using OCPPSimonCore;
using OCPPSimonServer.LifeCycle;
using OCPPSimonServer.Metrics;
using OCPPSimonServer.Websockets;
using System.Collections.Concurrent;
using System.Text;

namespace OCPPSimonServer.Mqtt
{
    public class MQTTService
    {
        private readonly IMqttClient _mqttClient;
        private readonly ILogger<MQTTService> _logger;
        private readonly ConcurrentDictionary<string, ChargepointService> _chargePointsByBoxId;
        private readonly IConfiguration _configuration;
        private readonly OCPPSimonServer.Websockets.WebSocketManager _webSocketManager;
        private readonly ShutdownManager _shutdownManager;
        private readonly CancellationTokenSource _shutdownCts;

        private readonly string _instanceId;
        private readonly string _broker;

        private readonly MqttClientOptions _options;
        private readonly SemaphoreSlim _reconnectGate = new(1, 1);
        private volatile bool _isConnected;

        public bool IsConnected => _isConnected;

        #region ctor
        public MQTTService(IConfiguration configuration, Websockets.WebSocketManager WebSocketManager, ShutdownManager shutdownManager, ILogger<MQTTService> logger,CancellationTokenSource shutdownCts)
        {
            _logger = logger;
            _configuration = configuration;
            _webSocketManager = WebSocketManager;
            _shutdownManager = shutdownManager;
            _shutdownCts = shutdownCts;

            _instanceId = _configuration["Mqtt:ClientId"]!;
            _broker = _configuration["Mqtt:Broker"]!;

            _mqttClient = new MqttClientFactory().CreateMqttClient();
            _chargePointsByBoxId = new();

            // callback de mensajes
            _mqttClient.ApplicationMessageReceivedAsync += HandleIncomingAsync;

            // callback conectado/desconectado
            _mqttClient.ConnectedAsync += args =>
            {
                _logger.LogInformation("MQTT connected to {Broker}", _broker);
                _isConnected = true;
                return Task.CompletedTask;
            };

            _mqttClient.DisconnectedAsync += async args =>
            {
                _logger.LogWarning("MQTT Disconnected: {Reason}", args.ReasonString);
                _isConnected = false;
                await ReconnectLoopAsync();
            };

            // Metrics Publishing
            var t = Task.Run(PublishMetricsLoop, _shutdownCts.Token);
            _shutdownManager.Register(t);

            _options = new MqttClientOptionsBuilder()
                .WithClientId(_instanceId)
                .WithTcpServer(_broker)
                .WithCleanSession()
                .Build();
        }
        #endregion

        #region Registro / des-registro de puntos
        public bool TryGetService(string boxId, out ChargepointService? service) =>
            _chargePointsByBoxId.TryGetValue(boxId, out service);

        public async Task RegisterChargePointAsync(string boxId, ChargepointService service)
        {
            _chargePointsByBoxId[boxId] = service;

            if (_isConnected)
            {
                await _mqttClient.SubscribeAsync($"box/{boxId}/in");
#if SIMULATE_SERVER
                await _mqttClient.SubscribeAsync($"box/{boxId}/out");
#endif
            }
        }

        public async Task UnregisterChargePointAsync(string boxId)
        {
            if (_chargePointsByBoxId.TryGetValue(boxId, out var service))
            {
                await PublishChargePointMetrics(boxId, service.chargePointMetrics);
            }

            _chargePointsByBoxId.TryRemove(boxId, out _);

            if (_isConnected)
            {               
                await _mqttClient.UnsubscribeAsync($"box/{boxId}/in");
#if SIMULATE_SERVER
                await _mqttClient.UnsubscribeAsync($"box/{boxId}/out");
#endif
            }
        }
        #endregion

        #region Conexión / reconexión
        public async Task StartAsync() => await ConnectAsync();

        private async Task ConnectAsync()
        {
            try
            {
                await _mqttClient.ConnectAsync(_options, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error on MQTT connection starting.");
                await ReconnectLoopAsync();
            }
        }

        private async Task ReconnectLoopAsync()
        {
            const int retrySeconds = 5;

            // evita que varios hilos entren a la vez
            if (!await _reconnectGate.WaitAsync(0)) return;

            try
            {
                while (!_mqttClient.IsConnected)
                {
                    try
                    {
                        _logger.LogInformation("Reconnecting MQTT...");
                        await _mqttClient.ConnectAsync(_options, CancellationToken.None);
                        _logger.LogInformation("MQTT connected.");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning("Connection Failed. Retrying in {Delay}s. Details: {Msg}",
                                           retrySeconds, ex.Message);
                        await Task.Delay(TimeSpan.FromSeconds(retrySeconds));
                    }
                }
            }
            finally
            {
                _reconnectGate.Release();
            }
        }
        #endregion

        #region Publicar / Suscribir
        /// <summary>
        /// Publish Object to cp out topic 
        /// </summary>
        /// <param name="boxId"></param>
        /// <param name="json"></param>
        /// <param name="qos"></param>
        /// <returns></returns>
        public async Task PublishOutAsync(string boxId, string json,
                                       MqttQualityOfServiceLevel qos = MqttQualityOfServiceLevel.AtLeastOnce )
        {
            if (!_isConnected)
            {
                _logger.LogWarning("MQTT disconnected. Publish failed.");
                return;
            }

            var message = new MqttApplicationMessageBuilder()
                .WithTopic($"box/{boxId}/out")
                .WithPayload(json)
                .WithQualityOfServiceLevel(qos)
                .Build();

            await _mqttClient.PublishAsync(message);
            //_logger.LogWarning($"Publish to out {json}");
        }

        private async Task PublishMetricsLoop()
        {
            while (true)
            {
                var metrics = new InstanceMetrics
                {
                    InstanceId = _instanceId,
                    ActiveConnections = _webSocketManager.ConnectedClients.Count()
                };


                var json = JsonConvert.SerializeObject(metrics);

                await _mqttClient.PublishAsync(
                    new MqttApplicationMessageBuilder()
                        .WithTopic($"/metrics/{_instanceId}")
                        .WithPayload(json)
                        .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                        .Build()
                );

                await Task.Delay(TimeSpan.FromSeconds(int.Parse(_configuration["Mqtt:MetricsInterval"]!))); //Metric interval 
            }
        }

        private async Task PublishChargePointMetrics(string boxId,ChargePointMetrics chargePointMetrics) 
        {
            var json = JsonConvert.SerializeObject(chargePointMetrics);
            await _mqttClient.PublishAsync(
                        new MqttApplicationMessageBuilder()
                            .WithTopic($"box/{boxId}/metrics")
                            .WithPayload(json)
                            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                            .Build()
                    );
        }

        #endregion

        #region Procesar mensajes entrantes
        private async Task HandleIncomingAsync(MqttApplicationMessageReceivedEventArgs e)
        {
            var topic = e.ApplicationMessage.Topic;      // box/{boxId}/in
            var payload = Encoding.UTF8.GetString(e.ApplicationMessage.Payload.FirstSpan);

            //_logger.LogInformation("MQTT {Topic}  Payload={Payload}", topic, payload);

            var parts = topic.Split('/');
            if (parts.Length < 3) return;

            var boxId = parts[1];

            if (_chargePointsByBoxId.TryGetValue(boxId, out var service))
            {
                //var Tmes = new CPTriggerMessage();
                //Tmes.Request.RequestedMessage = CPTriggerMessage.TriggerMessageRequest.TRIGGER_MESSAGES.BootNotification;
                //Tmes.Request.ConnectorId = 0;
                //Tmes.ProtocolState = OCPPClientBase.OCPP_PROTOCOL_STATE.REQUEST;
                //var data = OCPPMqtt.ToJson(Tmes);

                var objmqtt = OCPPMqtt.FromJson(payload);               
                await service.DecodeFromMQTT(objmqtt); // como si viniera por WebSocket
            }
            else
            {
                _logger.LogWarning("Mensaje for boxId {BoxId} but not connected.", boxId);
            }
        }
        #endregion
    }
}
