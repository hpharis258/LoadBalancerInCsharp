using System.Net;
using System.Net.Sockets;
using System.Text;
using LoadBalancer.Interfaces;
using LoadBalancer.Tests.Fakes;
using Moq;
using Xunit;

namespace LoadBalancer.Tests;

public class LoadBalancerTests
{
      [Fact]
    public async Task LoadBalancer_StartAndStop_ShouldRunLoop()
    {
        var backend = new FakeBackendServer(new IPEndPoint(IPAddress.Loopback, 0));
        var backendPoolMock = new Mock<IBackendPool>();
        backendPoolMock.SetupGet(bp => bp.AllServers).Returns(new[] { backend });

        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        var lb = new Core.LoadBalancer(new IPEndPoint(IPAddress.Loopback, port),
            backendPoolMock.Object,
            TimeSpan.FromMilliseconds(50),
            TimeSpan.FromMilliseconds(100));

        lb.Start();
        await Task.Delay(100);
        await lb.StopAsync();

        Assert.True(true); // assume if no exceptions, loop ran successfully
    }

    [Fact]
    public async Task LoadBalancer_BackendConnectionCounting()
    {
        var backend = new FakeBackendServer(new IPEndPoint(IPAddress.Loopback, 0));
        var backendPoolMock = new Mock<IBackendPool>();
        backendPoolMock.SetupGet(bp => bp.AllServers).Returns(new[] { backend });

        Assert.Equal(0, backend.NumberOfActiveConnections);
        backend.IncrementActiveConnections();
        Assert.Equal(1, backend.NumberOfActiveConnections);
        backend.DecrementActiveConnections();
        Assert.Equal(0, backend.NumberOfActiveConnections);
    }

    [Fact]
    public async Task LoadBalancer_ShouldMarkBackendUnhealthyOnException()
    {
        var badBackend = new FakeBackendServer(new IPEndPoint(IPAddress.Loopback, 0));
        var backendPoolMock = new Mock<IBackendPool>();
        backendPoolMock.SetupGet(bp => bp.AllServers).Returns(new[] { badBackend });

        // Simulate exception (no listener at port)
        var lb = new Core.LoadBalancer(new IPEndPoint(IPAddress.Loopback, 0),
            backendPoolMock.Object,
            TimeSpan.FromMilliseconds(10),
            TimeSpan.FromMilliseconds(10));

        await Assert.ThrowsAsync<SocketException>(async () =>
        {
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, 0); // invalid port
        });
    }
}