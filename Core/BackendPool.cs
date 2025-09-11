using System.Net;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Core;

public class BackendPool : IBackendPool
{
    public IReadOnlyList<IBackendServer> AllServers { get; }
    private readonly IBackendSelectionStrategy _strategy;


    public BackendPool(IEnumerable<IPEndPoint> endpoints, IBackendSelectionStrategy strategy)
    {
        AllServers = endpoints.Select(ep => new BackendServer(ep)).ToList<IBackendServer>();
        if (AllServers.Count == 0) throw new ArgumentException("At least one backend required");
        _strategy = strategy;
    }


    public IReadOnlyList<IBackendServer> All => AllServers;

    

    public IBackendServer PickServer(IPEndPoint clientEp)
    {
        var healthy = AllServers.Where(s => s.IsHealthy).ToList();
        if (healthy.Count == 0) throw new ArgumentException("At least one backend required");
        return _strategy.PickServer(healthy, clientEp);
    }
}