using System.Net;

namespace LoadBalancer.Interfaces;

public interface IBackendPool
{
    IReadOnlyList<IBackendServer> AllServers { get; }
    IBackendServer PickServer(IPEndPoint clientEndpoint);
}