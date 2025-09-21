using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace OCPPSimonServer.Websockets
{
    public class WebSocketManager
    {
        private readonly ConcurrentDictionary<Guid, ChargepointService> _chargepoints = new();
        private readonly ILogger<WebSocketManager> _logger;

        public event Action? OnConnectionsChanged;

        public IEnumerable<ChargepointService> ConnectedClients => _chargepoints.Values;

        public WebSocketManager(ILogger<WebSocketManager> logger)
        {
            _logger = logger;
        }

        public void AddClient(ChargepointService client)
        {
            _chargepoints[client.ClientId] = client;
            _logger.LogInformation($"Cliente conectado: {client.ClientId}");
            NotifyChange();
        }

        public void RemoveClient(ChargepointService client)
        {
            _chargepoints.TryRemove(client.ClientId, out _);
            _logger.LogInformation($"Cliente desconectado: {client.ClientId}");
            NotifyChange();
        }

        private void NotifyChange() => OnConnectionsChanged?.Invoke();
    }
}

