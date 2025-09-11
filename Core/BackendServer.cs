using System.Net;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Core;

public class BackendServer(IPEndPoint endpoint) : IBackendServer
{
    public IPEndPoint Endpoint { get; } = endpoint;
    public bool IsHealthy { get; set; } = true;
    private int _activeConnections = 0;
    public int NumberOfActiveConnections => _activeConnections;
    public void IncrementActiveConnections()
    {
        // needed for thread safety to prevent race conditions 
        Interlocked.Increment(ref _activeConnections);
    }
    public void DecrementActiveConnections()
    {
        Interlocked.Decrement(ref _activeConnections);
    }
    public override string ToString() => $"Server IP and Port: {Endpoint.Address}:{Endpoint.Port} " +
                                         $"IsHealthy: {IsHealthy} " 
                                         + $"Active Connections: {NumberOfActiveConnections}";
}