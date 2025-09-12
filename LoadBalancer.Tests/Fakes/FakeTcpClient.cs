using System.Net;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Tests.Fakes;

public class FakeTcpClient : ITcpClient
{
    private readonly MemoryStream _stream = new MemoryStream();
    public bool IsConnected { get; private set; } = false;
    public IPEndPoint? RemoteEndPoint { get; private set; }

    public Func<IPAddress, int, Task>? ConnectAsyncFunc { get; set; } = null;

    public Task ConnectAsync(IPAddress ip, int port)
    {
        if (ConnectAsyncFunc != null)
            return ConnectAsyncFunc(ip, port);

        RemoteEndPoint = new IPEndPoint(ip, port);
        IsConnected = true;
        return Task.CompletedTask;
    }

    public void Close()
    {
        IsConnected = false;
        _stream.Dispose();
    }

    public Stream GetStream() => _stream;
}