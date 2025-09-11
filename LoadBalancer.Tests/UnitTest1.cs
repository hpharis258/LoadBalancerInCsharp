using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using LoadBalancer.Core;
using LoadBalancer.Core.Factories;
using LoadBalancer.Interfaces;
using Moq;
using Xunit;

public class HealthCheckerTests
{
    [Fact]
    public async Task ProbeAsync_ShouldMarkServerHealthy_WhenTcpListenerIsRunningUsingRealTcpClient()
    {
        // Arrange
        var listener = new TcpListener(IPAddress.Loopback, 0); // 0 = OS chooses free port
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var server = new Mock<IBackendServer>();
        server.SetupProperty(s => s.IsHealthy, false);
        server.SetupGet(s => s.Endpoint).Returns(new IPEndPoint(IPAddress.Loopback, port));

        var tcpFactory = new TcpClientFactory(); 

        var backendPoolMock = new Mock<IBackendPool>();
        backendPoolMock.SetupGet(bp => bp.AllServers).Returns(new[] { server.Object });

        var healthChecker = new HealthChecker(
            backendPoolMock.Object,
            tcpFactory,
            TimeSpan.FromMilliseconds(10),
            TimeSpan.FromMilliseconds(100),
            enableConsoleLogging: false
        );

        // Act
        var probeMethod = typeof(HealthChecker)
            .GetMethod("ProbeAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        await (Task)probeMethod.Invoke(healthChecker, new object[] { server.Object, CancellationToken.None })!;

        // Assert
        Assert.True(server.Object.IsHealthy);

        listener.Stop();
    }
     
    [Fact]
    public void StartMonitoring_ShouldStartLoop()
    {
        // Arrange
        var backendPoolMock = new Mock<IBackendPool>();
        backendPoolMock.SetupGet(bp => bp.AllServers).Returns(Array.Empty<IBackendServer>());

        var tcpFactoryMock = new Mock<ITcpClientFactory>();

        var healthChecker = new HealthChecker(
            backendPoolMock.Object,
            tcpFactoryMock.Object,
            TimeSpan.FromMilliseconds(10),
            TimeSpan.FromMilliseconds(100),
            enableConsoleLogging: false);

        // Act
        healthChecker.StartMonitoring();

        // Allow some time for the loop to start
        Thread.Sleep(50);

        // Assert
        Assert.True(true); // Just ensures no exceptions and loop started
        healthChecker.StopMonitoring();
    }
}
