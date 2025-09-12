using System.Net;
using LoadBalancer.Core;
using LoadBalancer.Enums;
using LoadBalancer.Interfaces;
using Xunit;

namespace LoadBalancer.Tests;

public class ConfigTests
{
    [Fact]
        public void Parse_ShouldRequireBackends()
        {
            IConfig cfg = new Config();
            var args = new[] { "--listen", "127.0.0.1:9090" };

            Assert.Throws<ArgumentException>(() => cfg.Parse(args));
        }

        [Fact]
        public void Parse_ShouldParseListenEndpoint()
        {
            IConfig cfg = new Config();
            var args = new[]
            {
                "--listen", "127.0.0.1:9090",
                "--backends", "127.0.0.1:8081"
            };

            var result = cfg.Parse(args);

            Assert.Equal(IPAddress.Loopback, result.ListenEnpoint.Address);
            Assert.Equal(9090, result.ListenEnpoint.Port);
        }

        [Fact]
        public void Parse_ShouldParseMultipleBackends()
        {
            IConfig cfg = new Config();
            var args = new[]
            {
                "--backends", "127.0.0.1:8001,127.0.0.1:8002"
            };

            var result = cfg.Parse(args);

            Assert.Equal(2, result.Backends.Count);
            Assert.Contains(result.Backends, ep => ep.Port == 8001);
            Assert.Contains(result.Backends, ep => ep.Port == 8002);
        }

        [Theory]
        [InlineData("roundrobin", Algorithm.RoundRobin)]
        [InlineData("leastconn", Algorithm.LeastConnections)]
        [InlineData("iphash", Algorithm.IpHashSameClientServer)]
        [InlineData("invalid", Algorithm.RoundRobin)] // Should default to RoundRobin
        public void Parse_ShouldParseAlgorithm(string arg, Algorithm expected)
        {
            IConfig cfg = new Config();
            var args = new[]
            {
                "--backends", "127.0.0.1:8001",
                "--algorithm", arg
            };

            var result = cfg.Parse(args);

            Assert.Equal(expected, result.Algorithm);
        }

        [Fact]
        public void Parse_ShouldParseTimeouts()
        {
            IConfig cfg = new Config();
            var args = new[]
            {
                "--backends", "127.0.0.1:8001",
                "--health-interval-ms", "500",
                "--connect-timeout-ms", "1000",
                "--idle-timeout-ms", "2000"
            };

            var result = cfg.Parse(args);

            Assert.Equal(TimeSpan.FromMilliseconds(500), result.HealthInterval);
            Assert.Equal(TimeSpan.FromMilliseconds(1000), result.ConnectionTimeout);
            Assert.Equal(TimeSpan.FromMilliseconds(2000), result.IdleTimeout);
        }

        [Fact]
        public void Parse_ShouldThrowForUnknownArg()
        {
            IConfig cfg = new Config();
            var args = new[]
            {
                "--backends", "127.0.0.1:8001",
                "--bogus"
            };

            Assert.Throws<ArgumentException>(() => cfg.Parse(args));
        }

        [Fact]
        public void Parse_ShouldThrowForInvalidEndpoint()
        {
            IConfig cfg = new Config();
            var args = new[]
            {
                "--backends", "notanip"
            };

            Assert.Throws<FormatException>(() => cfg.Parse(args));
        }

        [Fact]
        public void Defaults_ShouldBeCorrect()
        {
            IConfig cfg = new Config();
            Assert.Equal(new IPEndPoint(IPAddress.Any, 8080), cfg.ListenEnpoint);
            Assert.Equal(Algorithm.RoundRobin, cfg.Algorithm);
            Assert.Equal(TimeSpan.FromSeconds(2), cfg.HealthInterval);
            Assert.Equal(TimeSpan.FromSeconds(3), cfg.ConnectionTimeout);
            Assert.Equal(TimeSpan.FromMinutes(10), cfg.IdleTimeout);
        }
}