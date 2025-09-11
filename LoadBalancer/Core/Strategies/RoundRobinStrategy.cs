using System.Net;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Core.Strategies;

public class RoundRobinStrategy : IBackendSelectionStrategy
{
    private int _runningCounter = 0;
    private readonly object _lock = new();
    
    public IBackendServer PickServer(List<IBackendServer> allServers, IPEndPoint? clientEndpoint = null)
    {
        if (allServers == null || allServers.Count == 0)
        {
            throw new InvalidOperationException("No backend servers available to handle the request.");
        }
        
        lock (_lock)
        {
            var currentIndex = _runningCounter % allServers.Count;
            _runningCounter++;
            // if counter is negative, reset it to 0
            if (_runningCounter < 0)
            {
                _runningCounter = 0;
            }
            return allServers[currentIndex];
        }
    }
}