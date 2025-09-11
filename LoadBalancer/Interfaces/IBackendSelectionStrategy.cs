using System.Net;

namespace LoadBalancer.Interfaces;

public interface IBackendSelectionStrategy
{
    IBackendServer PickServer(List<IBackendServer> allServers ,IPEndPoint? clientEndpoint = null);
}