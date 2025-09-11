using System.Net;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Core.Strategies;

public class IpHashStrategy : IBackendSelectionStrategy
{
    
    public IBackendServer PickServer(List<IBackendServer> allServers, IPEndPoint? clientEndpoint = null)
    {
        if (allServers == null || allServers.Count == 0)
            throw new InvalidOperationException("No backend servers available to handle the request.");

        if (clientEndpoint == null)
            throw new ArgumentNullException(nameof(clientEndpoint), "Client endpoint must be provided for IP hash strategy.");
        int hashValue = Hash(clientEndpoint.Address);
        int index = hashValue % allServers.Count;
        
        return allServers[index];
    }

    private static int Hash(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        unchecked
        {
            // salt
            var hash = 17;
            foreach (var b in bytes)
            {
                // use small prime number to reduce the chance of collisions
                hash = hash * 31 + b;
            }
            return hash & Int32.MaxValue; 
        }
    }
}