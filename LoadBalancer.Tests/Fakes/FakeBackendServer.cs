using System.Net;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Tests.Fakes;

public class FakeBackendServer : IBackendServer
{
    public IPEndPoint Endpoint { get; }
    public bool IsHealthy { get; set; } = true;
    public int NumberOfActiveConnections { get; private set; } = 0;
    public FakeBackendServer(IPEndPoint ep) => Endpoint = ep;
    public void IncrementActiveConnections() => NumberOfActiveConnections++;
    public void DecrementActiveConnections() => NumberOfActiveConnections--;
}
