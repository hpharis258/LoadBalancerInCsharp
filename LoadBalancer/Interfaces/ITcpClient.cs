using System.Net;

namespace LoadBalancer.Interfaces;

public interface ITcpClient
{
    Task ConnectAsync(IPAddress ip, int port);
    void Close();
}