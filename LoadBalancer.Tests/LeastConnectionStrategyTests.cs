using System.Net;
using LoadBalancer.Core.Strategies;
using LoadBalancer.Interfaces;
using Moq;
using Xunit;

namespace LoadBalancer.Tests;

public class LeastConnectionStrategyTests
{
      private static IBackendServer CreateServer(int activeConnections, string name)
        {
            var mock = new Mock<IBackendServer>();
            mock.SetupGet(s => s.NumberOfActiveConnections).Returns(activeConnections);
            mock.Setup(s => s.ToString()).Returns(name);
            return mock.Object;
        }

        [Fact]
        public void PickServer_ShouldThrow_WhenNoServers()
        {
            var strategy = new LeastConnectionStrategy();
            Assert.Throws<InvalidOperationException>(() => 
                strategy.PickServer(new List<IBackendServer>(), new IPEndPoint(IPAddress.Loopback, 1234))
            );
        }

        [Fact]
        public void PickServer_ShouldPickServerWithFewestConnections()
        {
            var strategy = new LeastConnectionStrategy();
            var servers = new List<IBackendServer>
            {
                CreateServer(10, "Server-10"),
                CreateServer(5, "Server-5"),
                CreateServer(8, "Server-8"),
            };

            var chosen = strategy.PickServer(servers, new IPEndPoint(IPAddress.Loopback, 5000));

            Assert.Equal("Server-5", chosen.ToString());
        }

        [Fact]
        public void PickServer_ShouldReturnFirstWithSameConnectionCount()
        {
            var strategy = new LeastConnectionStrategy();
            var servers = new List<IBackendServer>
            {
                CreateServer(3, "Server-A"),
                CreateServer(3, "Server-B"),
                CreateServer(5, "Server-C"),
            };

            var chosen = strategy.PickServer(servers, new IPEndPoint(IPAddress.Parse("192.168.0.1"), 6000));

            // Tie: both A and B have 3 connections → should return the first
            Assert.Equal("Server-A", chosen.ToString());
        }

        [Fact]
        public void PickServer_ShouldIgnoreClientEndpoint()
        {
            var strategy = new LeastConnectionStrategy();
            var servers = new List<IBackendServer>
            {
                CreateServer(1, "Server-1"),
                CreateServer(2, "Server-2"),
            };

            // Passing null client endpoint should not matter
            var chosen = strategy.PickServer(servers, null);

            Assert.Equal("Server-1", chosen.ToString());
        }
}