using System.Net;
using System.Net.Sockets;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Core.Factories;

public class TcpClientFactory : ITcpClientFactory
{
    public TcpClient GetClient()
    {
        return new TcpClient();
    }
    
}