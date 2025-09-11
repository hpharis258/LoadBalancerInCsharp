using System.Net;
using LoadBalancer.Core;
using LoadBalancer.Core.Strategies;
using LoadBalancer.Interfaces;

namespace LoadBalancer;

public static class Program
{
    public static async Task Main(string[] args)
    {
        IConfig config = new Config().Parse(args);
        var listen = config.ListenEnpoint;
        var backends = config.Backends;
        ITcpClientFactory tcpClientFactory = new Core.Factories.TcpClientFactory();

        IBackendSelectionStrategy strategy = config.Algorithm switch
        {
            Enums.Algorithm.RoundRobin => new RoundRobinStrategy(),
            Enums.Algorithm.LeastConnections => new LeastConnectionStrategy(),
            Enums.Algorithm.IpHashSameClientServer => new IpHashStrategy(),
            _ => throw new NotSupportedException($"Algorithm {config.Algorithm} is not supported.")
        };
        IBackendPool pool = new BackendPool(backends, strategy);
        IHealthChecker health = new HealthChecker(pool, tcpClientFactory, config.HealthInterval, config.ConnectionTimeout, true);
        ILoadBalancer lb = new Core.LoadBalancer(listen, pool, config.ConnectionTimeout, config.IdleTimeout);
        
        health.StartMonitoring();
        lb.Start();


        Console.CancelKeyPress += async (s, e) =>
        {
            e.Cancel = true;
            Console.WriteLine("\nShutting down...");
            health.StopMonitoring();
            await lb.StopAsync();
        };


        await Task.Delay(Timeout.InfiniteTimeSpan);
    }
}