using System.Net;

namespace LoadBalancer.Interfaces;

public interface IBackendServer
{
    IPEndPoint Endpoint { get; }
    bool IsHealthy { get; set; }
    int NumberOfActiveConnections { get; }
    void IncrementActiveConnections();
    void DecrementActiveConnections();
}