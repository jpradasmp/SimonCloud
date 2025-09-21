using OCPPSimonCore;
using OCPPSimonServer.Mqtt;

namespace OCPPSimonServer.Websockets
{
    public class WebSocketMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly WebSocketManager _webSocketManager;
        private readonly ILogger<WebSocketMiddleware> _logger;
        private readonly ILogger<ChargepointService> _chargepointLogger;
        private readonly OCPPTransactionLogger _OCPPlogger;
        private readonly MQTTService _MqttService;
        private readonly IConfiguration _configuration;
        public WebSocketMiddleware(RequestDelegate next, WebSocketManager webSocketManager, ILogger<WebSocketMiddleware> logger,
            ILogger<ChargepointService> chargepointLogger, OCPPTransactionLogger oCPPlogger, MQTTService MqttService, IConfiguration configuration)
        {
            _next = next;
            _webSocketManager = webSocketManager;
            _logger = logger;
            _chargepointLogger = chargepointLogger;
            _OCPPlogger = oCPPlogger;
            _MqttService = MqttService;
            _configuration = configuration;
        }
        /// <summary>
        /// Intercepta gestió URL per detectar les peticions de WS.
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public async Task InvokeAsync(HttpContext context)
        {
            if (context.WebSockets.IsWebSocketRequest && context.Connection.LocalPort == 7030 && isValidPath(context.Request.Path.ToString()))
            {
                var PathItems = context.Request.Path.ToString().Split('/');
                var Index = PathItems.Length-1;

                if (Index < 0) return;


                var socket = await context.WebSockets.AcceptWebSocketAsync();
                var BoxId = PathItems[Index];

                _logger.LogInformation($"{BoxId} is connect just now to the server");

                var clientService = new ChargepointService(BoxId,socket, _chargepointLogger, _OCPPlogger, _MqttService,_configuration);
                await clientService.InitializeAsync();
                
                clientService.ConnectedFrom = DateTime.Now;
                clientService.RemoteIp = context.Connection.RemoteIpAddress?.ToString();
                _webSocketManager.AddClient(clientService);
                
                //cp per simulacions
                var chargePoint = new ChargePoint(clientService, int.Parse(_configuration["OCPPServer:HeartbeatInterval"]!));

                await clientService.HandleAsync();

                _logger.LogInformation($"{BoxId} has left the server");
                _webSocketManager.RemoveClient(clientService);
            }
            else if (context.WebSockets.IsWebSocketRequest)
            {
                // WebSocket pero no en ruta permitida → rechaza
                context.Response.StatusCode = 404;
                _logger.LogInformation($"Illegal Websocket from {context.Request.Path}. Refused.");
            }
            else
            {
                await _next(context);
            }
        }

        private bool isValidPath(string path)
        {
           return path.Contains("/ocpp/");
        }
    }
}
