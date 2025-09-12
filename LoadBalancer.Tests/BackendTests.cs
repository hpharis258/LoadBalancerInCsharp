using System.Net;
using LoadBalancer.Core;
using LoadBalancer.Interfaces;
using Moq;
using Xunit;

namespace LoadBalancer.Tests;

public class BackendTests
{
      private static IPEndPoint Ep(string ip, int port) =>
            new IPEndPoint(IPAddress.Parse(ip), port);

        [Fact]
        public void Constructor_ShouldThrow_WhenNoEndpoints()
        {
            var strategyMock = new Mock<IBackendSelectionStrategy>();

            Assert.Throws<ArgumentException>(() =>
                new BackendPool(Enumerable.Empty<IPEndPoint>(), strategyMock.Object));
        }

        [Fact]
        public void Constructor_ShouldCreateServers_FromEndpoints()
        {
            var endpoints = new[] { Ep("127.0.0.1", 8080), Ep("127.0.0.1", 8081) };
            var strategyMock = new Mock<IBackendSelectionStrategy>();

            var pool = new BackendPool(endpoints, strategyMock.Object);

            Assert.Equal(2, pool.AllServers.Count);
            Assert.Contains(pool.AllServers, s => s.Endpoint.Equals(endpoints[0]));
            Assert.Contains(pool.AllServers, s => s.Endpoint.Equals(endpoints[1]));
        }

        [Fact]
        public void PickServer_ShouldThrow_WhenNoHealthyServers()
        {
            var endpoints = new[] { Ep("127.0.0.1", 8080) };
            var strategyMock = new Mock<IBackendSelectionStrategy>();
            var pool = new BackendPool(endpoints, strategyMock.Object);

            // Mark all servers unhealthy
            foreach (var s in pool.AllServers)
            {
                s.IsHealthy = false;
            }

            Assert.Throws<ArgumentException>(() =>
                pool.PickServer(Ep("127.0.0.1", 5000)));
        }

        [Fact]
        public void PickServer_ShouldUseStrategy_WithHealthyServers()
        {
            var endpoints = new[] { Ep("127.0.0.1", 8080), Ep("127.0.0.1", 8081) };
            var strategyMock = new Mock<IBackendSelectionStrategy>();
            var pool = new BackendPool(endpoints, strategyMock.Object);

            // Only mark the second server healthy
            pool.AllServers[0].IsHealthy = false;
            pool.AllServers[1].IsHealthy = true;

            var expected = pool.AllServers[1];
            strategyMock.Setup(s => s.PickServer(It.IsAny<List<IBackendServer>>(), It.IsAny<IPEndPoint>()))
                        .Returns(expected);

            var chosen = pool.PickServer(Ep("127.0.0.1", 5000));

            Assert.Equal(expected, chosen);
            strategyMock.Verify(s => s.PickServer(
                It.Is<List<IBackendServer>>(list => list.SequenceEqual(new[] { expected })),
                It.IsAny<IPEndPoint>()),
                Times.Once);
        }
}