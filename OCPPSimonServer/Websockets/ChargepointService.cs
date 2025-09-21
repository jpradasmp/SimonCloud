using MongoDB.Driver;
using OCPPSimonCore;
using OCPPSimonServer.Mqtt;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading.Channels;
using OCPPCore;
using System.Buffers;
using OCPPSimonServer.Metrics;

namespace OCPPSimonServer.Websockets
{
    public class ChargepointService : OCPPChannel,IOCPPMessageManager
    {
        private readonly WebSocket _socket;
        private readonly ILogger<ChargepointService> _logger;
        private readonly OCPPTransactionLogger _OCPPlogger;
        private readonly MQTTService _mqttService;
        private readonly IConfiguration _configuration;
        
        //Connection
        public Guid ClientId { get; }
        public string? RemoteIp;
        public DateTime ConnectedFrom;
        public DateTime LastMessageFrom;
        public bool BoxIdRegistered = true; //If false => close connection. BoxId is not allowed to connect to system.
        public ChargePointMetrics chargePointMetrics = new(DateTime.Now.ToUniversalTime());

        //Inactivity Control
        const int MAX_INACTIVITY_RETRIES = 3;
        private int MaxInactivityTime = 300; //Must be two HB time interval.
        private int InactivityRetries= MAX_INACTIVITY_RETRIES;

        //Ensure publish sorted according to ws reception
        private readonly Channel<IOCPPCommand> _mqttOutChannel = Channel.CreateUnbounded<IOCPPCommand>();
        private Task? _mqttPublishingTask;

        //Ensure Decode received message sorted according to ws reception
        private readonly Channel<string> _decodeChannel = Channel.CreateUnbounded<string>();
        private Task? _decodeTask;

        public event EventHandler<OCPPCommandReceivedEventArgs>? OnOCPPCommandReceived;
                     

        public ChargepointService(string boxId,WebSocket socket, ILogger<ChargepointService> logger,OCPPTransactionLogger OCPPLogger, MQTTService mqttService,IConfiguration configuration) : base(boxId, logger, OCPPLogger)
        {
            
            _socket = socket;
            _logger = logger;
            _OCPPlogger = OCPPLogger;
            _mqttService = mqttService;
            _configuration = configuration;

            BoxId = boxId;
            ClientId = Guid.NewGuid();
            MaxInactivityTime = int.Parse(configuration["OCPPServer:HeartbeatInterval"]!) * 2;

            OnInternalRequestReceived = HandleInternalRequestReceived;
            OnInternalResponseReceived = HandleInternalResponseReceived;
            OnExternalRequestReceived = HandleExternalRequestReceived;
            OnExternalResponseReceived = HandleExternalResponseReceived;
            OnInternalRequestError = HandleOCPPErrorOnRequestReceived;
            OnErrorReceived = (sender, Code, error) =>
            {
                _logger.LogError($"Error OCPP {Code}: {error}");
                return Task.CompletedTask;
            };
                     

        }

        /// <summary>
        /// Inicialitza el servei
        /// Registre a boxid/in
        /// Activa handlers dels channels per recepció de ws i publicació mqtt
        /// </summary>
        /// <returns></returns>
        public async Task InitializeAsync()
        {
            await _mqttService.RegisterChargePointAsync(BoxId!, this);
            _mqttPublishingTask = Task.Run(() => ProcessMqttQueueAsync());
            _decodeTask = Task.Run(() => ProcessDecodeQueueAsync());
        }

        /// <summary>
        /// Internal Request Received. Send to main server via mqtt out topic
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="BoxId"></param>
        /// <param name="command"></param>
        private Task HandleInternalRequestReceived(object sender, string BoxId,IOCPPCommand command)
        {          
            _logger.LogInformation($"{BoxId}->pub INTERNAL REQUEST {command.Command}");
#if SIMULATE_SERVER
            OnOCPPCommandReceived?.Invoke(this, new OCPPCommandReceivedEventArgs(ClientId, command));
#endif
                     
            _mqttOutChannel.Writer.TryWrite(command); // no await

            return Task.CompletedTask;
        }

        /// <summary>
        /// Internal response from main server via mqtt in topic. Send to CP.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="BoxId"></param>
        /// <param name="command"></param>
        private async  Task HandleInternalResponseReceived(object sender, string BoxId, IOCPPCommand command)
        {
          
            await Send(await EncodeInternalResponse(command));
            _logger.LogInformation($"send INTERNAL RESPONSE {command.Command} to {BoxId} Id: {command.OCPPObjectId}");
            
            if (command.Command == IOCPPCommand.COMMANDS.BOOT_NOTIFICATION)
            {
                if (((CPBoot)command).Response.Status == CPBoot.BootResponse.BOOT_STATUS.Rejected)
                {
                    //The BoxId does not exist on the main server, so the connection needs to be closed.
                    BoxIdRegistered = false;
                    _logger.LogError($"{BoxId} is not defined in main system. So connection will be closed.");
                }
            }

        }

        private async Task HandleExternalRequestReceived(object sender, string BoxId, IOCPPCommand command)
        {
            _logger.LogInformation($"send EXTERNAL REQUEST to {BoxId}: {command.OCPPObjectId}");
            await Send(await EncodeExternalRequest(command));
        }

        private Task HandleExternalResponseReceived(object sender, string BoxId, IOCPPCommand command)
        {
            _logger.LogInformation($"pub EXTERNAL RESPONSE message from {BoxId}: {command.OCPPObjectId}");
            _mqttOutChannel.Writer.TryWrite(command); // no await aquí
            return Task.CompletedTask;
        }

  

        /// <summary>
        /// Error on internal request. So send error notification to CP.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="OCPPMsgId"></param>
        /// <param name="Error"></param>
        /// <param name="Description"></param>
        private async Task HandleOCPPErrorOnRequestReceived(object sender, string OCPPMsgId, IOCPPCommand.OCPP_ERRORS Error, string Description)
        {
            await Send(EncodeError(OCPPMsgId, Error,Description));
        }

        public async Task HandleAsync()
        {
            var buffer = ArrayPool<byte>.Shared.Rent(8192);
            var segment = new ArraySegment<byte>(buffer);
            Task<WebSocketReceiveResult>? receiveTask = null;
            

            try
            {


                while (_socket.State == WebSocketState.Open)
                {
                    using var ms = new MemoryStream();
                    WebSocketReceiveResult result;

                    using var cts = new CancellationTokenSource();
                    var timeoutTask = Task.Delay(TimeSpan.FromSeconds(MaxInactivityTime), cts.Token);

                    if (receiveTask == null)
                    {
                        receiveTask = _socket.ReceiveAsync(segment, cts.Token);
                    }

                    var completedTask = await Task.WhenAny(receiveTask, timeoutTask);
                                      
                    
                    //BoxId is registered
                    if (completedTask == timeoutTask)
                    {

                        InactivityRetries--;
                        await timeoutTask;

                        if ((InactivityRetries > 0) && BoxIdRegistered )
                        {
                            _logger.LogWarning($"{BoxId} seems inactive. Awaiting for response... (Retries {MAX_INACTIVITY_RETRIES - InactivityRetries})");
                            continue; // No cerramos, volvemos a esperar
                        }
                        else
                        {
                            if(!BoxIdRegistered)
                                _logger.LogWarning($"{BoxId} is not registered. Closing Socket");
                            else
                                _logger.LogWarning($"{BoxId} is inactive for a long time. Closing Socket");
                            
                            cts.Cancel();
                            _socket.Abort();
                            try
                            {
                                await receiveTask; // Esto lanza OperationCanceledException
                            }
                            catch (OperationCanceledException)
                            {
                                _logger.LogWarning($"{BoxId} OperationCanceledException");
                                // La cancelación es esperada. No hacemos nada. Continuamos el bucle.
                            }
                         
                            try 
                            {
                                await _socket.CloseAsync(WebSocketCloseStatus.EndpointUnavailable, "Timeout", CancellationToken.None);
                            }
                            catch (WebSocketException)
                            { 

                            }
                            
                            _logger.LogWarning($"{BoxId} WebSocket Closed");
                            break;
                        }
                    }

                    InactivityRetries = MAX_INACTIVITY_RETRIES; //Restore Inactivity Retries
                    cts.Cancel(); // Cancel Timeout Task 

                    result = await receiveTask;

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by server", CancellationToken.None);
                        break;
                    }

                    ms.Write(buffer, 0, result.Count);

                    while (!result.EndOfMessage)
                    {
                        result = await _socket.ReceiveAsync(segment, CancellationToken.None);
                        ms.Write(buffer, 0, result.Count);
                    }

                    var message = Encoding.UTF8.GetString(ms.ToArray());
                    _logger.LogInformation($"Message received from {BoxId}: {message}");

                    //await Decode(message);
                    LastMessageFrom = DateTime.Now;
                    await _decodeChannel.Writer.WriteAsync(message);

                    receiveTask = null;

                    //If not i registered communication ends and socket will be close.
                    if (!BoxIdRegistered)
                    {
                        _logger.LogWarning($"{BoxId} is not registered. Closing Socket");
                        break;
                    }
                }

                try
                {
                    await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "WS closed by client", CancellationToken.None);
                }
                catch (WebSocketException)
                {

                }
                
                _logger.LogWarning($"{BoxId} WebSocket Closed");

            }
            catch (Exception)
            {
                _logger.LogError($"Communication Error with Chargepoint {BoxId}");
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer); //Free Rent buffer

                _logger.LogInformation($"Disconnecting chargepoint {BoxId}");
                _mqttOutChannel.Writer.TryComplete();                   //Tancar el channel de mqtt
                await _mqttPublishingTask!;                             // Esperar el final de la tasca que el gestionava
                _decodeChannel.Writer.TryComplete();                    //Tancar el canal de comandes des de ws 
                await _decodeTask!;                                     // Esperar el final de la tasca que el gestionava
                chargePointMetrics.To=DateTime.Now.ToUniversalTime();   //Set End of communication timestamp
                await _mqttService.UnregisterChargePointAsync(BoxId);
            }
        }

        /// <summary>
        /// Send command to ws
        /// </summary>
        /// <param name="command"></param>
        /// <returns></returns>
        public async Task Send(string command)
        {
            try
            {
                var message = new ArraySegment<byte>(System.Text.Encoding.Default.GetBytes(command));
                //_logger.LogInformation($"Websocket Message Sent to {BoxId}");
                _logger.LogInformation(command);
                await _socket.SendAsync(message, WebSocketMessageType.Text, true, CancellationToken.None);
              
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error Sending data to External Websocket {BoxId}. Cause {ex.Message}");
            }
        }

        /// <summary>
        /// Try ping to device
        /// </summary>
        /// <param name="ipAddress"></param>
        /// <returns></returns>
        private async Task<bool> PingDeviceAsync(string ipAddress)
        {
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(ipAddress, 2000); // 2 segundos de timeout
                return reply.Status == IPStatus.Success;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Manage Mqtt publishing (send internal request to main server)
        /// </summary>
        /// <returns></returns>
        private async Task ProcessMqttQueueAsync()
        {
            await foreach (var ocppCommand in _mqttOutChannel.Reader.ReadAllAsync())
            {
                try
                {
                    var json = OCPPMqtt.ToJson(ocppCommand);
                    await _mqttService.PublishOutAsync(BoxId, json);
                    //_logger.LogInformation($"publishing MQTT message for {BoxId}: {ocppCommand.OCPPObjectId}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error publishing MQTT message for {BoxId}: {ocppCommand.OCPPObjectId}");
                    // Decide si deseas reintentar o descartar el mensaje
                }
            }
        }

        /// <summary>
        /// Manage Internal Request Decoding
        /// </summary>
        /// <returns></returns>
        private async Task ProcessDecodeQueueAsync()
        {
            await foreach (var message in _decodeChannel.Reader.ReadAllAsync())
            {
                try
                {
                    await Decode(message); // se ejecuta en orden, uno por uno
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error decoding message from {ClientId}: {message}");
                }
            }
        }
    }
}
