using System.Net;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Core.Strategies;

public class LeastConnectionStrategy : IBackendSelectionStrategy
{
    public IBackendServer PickServer(List<IBackendServer> allServers, IPEndPoint? clientEndpoint)
    {
        if (allServers == null || allServers.Count == 0)
        {
            throw new InvalidOperationException("No backend servers available to handle the request.");
        }
        return allServers.OrderBy(x => x.NumberOfActiveConnections).First();
    }
}