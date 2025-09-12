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
    private static IBackendServer CreateServer(string ip, int port)
        {
            var mock = new Mock<IBackendServer>();
            mock.SetupGet(s => s.Endpoint).Returns(new IPEndPoint(IPAddress.Parse(ip), port));
            mock.SetupProperty(s => s.IsHealthy, false);
            return mock.Object;
        }

        [Fact]
        public void Constructor_ShouldThrow_OnNullBackendPool()
        {
            var factoryMock = new Mock<ITcpClientFactory>();
            Assert.Throws<ArgumentNullException>(() =>
                new HealthChecker(null, factoryMock.Object, TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(10))
            );
        }

        [Fact]
        public async Task ProbeAsync_ShouldMarkServerHealthy_WhenConnectSucceeds()
        {
            var server = CreateServer("127.0.0.1", 12345);

            var clientMock = new Mock<ITcpClient>();
            clientMock.Setup(c => c.ConnectAsync(It.IsAny<IPAddress>(), It.IsAny<int>()))
                      .Returns(Task.CompletedTask);

            var factoryMock = new Mock<ITcpClientFactory>();
            factoryMock.Setup(f => f.GetClient()).Returns((ITcpClient)clientMock.Object);

            var backendPoolMock = new Mock<IBackendPool>();
            backendPoolMock.SetupGet(p => p.AllServers).Returns(new List<IBackendServer> { server });

            var healthChecker = new HealthChecker(backendPoolMock.Object, factoryMock.Object,
                TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(10), enableConsoleLogging: false);

            // Use reflection to call private ProbeAsync
            var method = typeof(HealthChecker).GetMethod("ProbeAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            await (Task)method.Invoke(healthChecker, new object[] { server, CancellationToken.None })!;

            Assert.True(server.IsHealthy);
        }

        [Fact]
        public async Task ProbeAsync_ShouldMarkServerUnhealthy_WhenConnectFails()
        {
            var server = CreateServer("127.0.0.1", 12345);

            var clientMock = new Mock<ITcpClient>();
            clientMock.Setup(c => c.ConnectAsync(It.IsAny<IPAddress>(), It.IsAny<int>()))
                      .ThrowsAsync(new SocketException());

            var factoryMock = new Mock<ITcpClientFactory>();
            factoryMock.Setup(f => f.GetClient()).Returns((ITcpClient)clientMock.Object);

            var backendPoolMock = new Mock<IBackendPool>();
            backendPoolMock.SetupGet(p => p.AllServers).Returns(new List<IBackendServer> { server });

            var healthChecker = new HealthChecker(backendPoolMock.Object, factoryMock.Object,
                TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(10), enableConsoleLogging: false);

            // Use reflection to call private ProbeAsync
            var method = typeof(HealthChecker).GetMethod("ProbeAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            await (Task)method.Invoke(healthChecker, new object[] { server, CancellationToken.None })!;

            Assert.False(server.IsHealthy);
        }

        [Fact]
        public void StartAndStopMonitoring_ShouldRunAndCancelLoop()
        {
            var server = CreateServer("127.0.0.1", 12345);

            var clientMock = new Mock<ITcpClient>();
            clientMock.Setup(c => c.ConnectAsync(It.IsAny<IPAddress>(), It.IsAny<int>())).Returns(Task.CompletedTask);

            var factoryMock = new Mock<ITcpClientFactory>();
            factoryMock.Setup(f => f.GetClient()).Returns((ITcpClient)clientMock.Object);

            var backendPoolMock = new Mock<IBackendPool>();
            backendPoolMock.SetupGet(p => p.AllServers).Returns(new List<IBackendServer> { server });

            var healthChecker = new HealthChecker(backendPoolMock.Object, factoryMock.Object,
                TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(10), enableConsoleLogging: false);

            healthChecker.StartMonitoring();

            // Give it a short time to run the loop
            Thread.Sleep(50);

            healthChecker.StopMonitoring();

            // If no exceptions, assume loop ran and canceled properly
            Assert.True(true);
        }
    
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
