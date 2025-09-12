using System.Net.Sockets;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Core;

using System.Net;

public class TcpClientWrapper : ITcpClient
{
    private readonly TcpClient _client = new TcpClient();

    public Task ConnectAsync(IPAddress ip, int port) => _client.ConnectAsync(ip, port);

    public void Close() => _client.Close();
}