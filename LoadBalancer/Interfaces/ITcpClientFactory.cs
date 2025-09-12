using System.Net;
using System.Net.Sockets;

namespace LoadBalancer.Interfaces;

public interface ITcpClientFactory
{ 
    ITcpClient GetClient();
}