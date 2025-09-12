using System.Net;
using LoadBalancer.Core.Strategies;
using LoadBalancer.Interfaces;
using Moq;
using Xunit;

namespace LoadBalancer.Tests;

public class RoundRobinStrategyTests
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
            var strategy = new RoundRobinStrategy();
            Assert.Throws<InvalidOperationException>(() =>
                strategy.PickServer(new List<IBackendServer>(), null));
        }

        [Fact]
        public void PickServer_ShouldCycleThroughServers()
        {
            var strategy = new RoundRobinStrategy();
            var servers = CreateServers(3);

            var client = new IPEndPoint(IPAddress.Loopback, 5000);

            var s1 = strategy.PickServer(servers, client);
            var s2 = strategy.PickServer(servers, client);
            var s3 = strategy.PickServer(servers, client);
            var s4 = strategy.PickServer(servers, client);

            Assert.Equal("Server-0", s1.ToString());
            Assert.Equal("Server-1", s2.ToString());
            Assert.Equal("Server-2", s3.ToString());
            Assert.Equal("Server-0", s4.ToString()); // wraparound
        }

        [Fact]
        public void PickServer_ShouldIgnoreClientEndpoint()
        {
            var strategy = new RoundRobinStrategy();
            var servers = CreateServers(2);

            var chosen1 = strategy.PickServer(servers, null);
            var chosen2 = strategy.PickServer(servers, new IPEndPoint(IPAddress.Parse("192.168.1.100"), 12345));

            Assert.Contains(chosen1, servers);
            Assert.Contains(chosen2, servers);
        }

        [Fact]
        public void PickServer_ShouldResetCounterOnOverflow()
        {
            var strategy = new RoundRobinStrategy();
            var servers = CreateServers(2);

            // Force set private counter near int.MaxValue using reflection
            // Nonpublic -> to look for private
            // Instance -> to look for instance (not static)
            var field = typeof(RoundRobinStrategy).GetField("_runningCounter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field!.SetValue(strategy, int.MaxValue);
            
            var chosen1 = strategy.PickServer(servers, null);
            // Next call increments counter → try simulate overflow
            var chosen2 = strategy.PickServer(servers, null);

            Assert.Contains(chosen1, servers);
            Assert.Contains(chosen2, servers);
        }
}