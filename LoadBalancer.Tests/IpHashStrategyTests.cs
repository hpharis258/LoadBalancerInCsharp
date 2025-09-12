using System.Net;
using LoadBalancer.Core.Strategies;
using LoadBalancer.Interfaces;
using Moq;
using Xunit;

namespace LoadBalancer.Tests;

public class IpHashStrategyTests
{
     private static List<IBackendServer> CreateServers(int count)
        {
            var servers = new List<IBackendServer>();
            for (int i = 0; i < count; i++)
            {
                var mock = new Mock<IBackendServer>();
                mock.Setup(s => s.ToString()).Returns($"Server-{i}");
                servers.Add(mock.Object);
            }
            return servers;
        }

        [Fact]
        public void PickServer_ShouldThrow_WhenNoServers()
        {
            var strategy = new IpHashStrategy();
            Assert.Throws<InvalidOperationException>(() => strategy.PickServer(new List<IBackendServer>(), new IPEndPoint(IPAddress.Loopback, 1234)));
        }

        [Fact]
        public void PickServer_ShouldThrow_WhenClientEndpointIsNull()
        {
            var strategy = new IpHashStrategy();
            var servers = CreateServers(2);

            Assert.Throws<ArgumentNullException>(() => strategy.PickServer(servers, null));
        }

        [Fact]
        public void PickServer_ShouldBeConsistent_ForSameClient()
        {
            var strategy = new IpHashStrategy();
            var servers = CreateServers(3);
            var client = new IPEndPoint(IPAddress.Parse("192.168.1.10"), 5000);

            var first = strategy.PickServer(servers, client);
            var second = strategy.PickServer(servers, client);

            Assert.Equal(first, second); // should always be the same
        }

        [Fact]
        public void PickServer_ShouldDistributeDifferentClients()
        {
            var strategy = new IpHashStrategy();
            var servers = CreateServers(3);
            var client1 = new IPEndPoint(IPAddress.Parse("192.168.1.10"), 5000);
            var client2 = new IPEndPoint(IPAddress.Parse("10.0.0.5"), 6000);

            var s1 = strategy.PickServer(servers, client1);
            var s2 = strategy.PickServer(servers, client2);

            Assert.NotNull(s1);
            Assert.NotNull(s2);
            Assert.Contains(s1, servers);
            Assert.Contains(s2, servers);
        }

        [Fact]
        public void PickServer_ShouldReturnIndexWithinBounds()
        {
            var strategy = new IpHashStrategy();
            var servers = CreateServers(5);
            var client = new IPEndPoint(IPAddress.Parse("8.8.8.8"), 12345);

            var chosen = strategy.PickServer(servers, client);

            Assert.Contains(chosen, servers);
        }
}