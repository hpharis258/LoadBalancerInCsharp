using System.Net.Sockets;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Core;

public class HealthChecker : IHealthChecker
{
    private readonly IBackendPool _backendPool;
    private readonly TimeSpan _checkInterval;
    private readonly TimeSpan _timeout;
    private CancellationTokenSource _cancellationTokenSource;
    private readonly bool enableConsoleLogging = true;
    private readonly ITcpClientFactory _tcpClientFactory;
    
    public HealthChecker(IBackendPool backendPool, ITcpClientFactory factory , TimeSpan checkInterval, TimeSpan timeout, bool enableConsoleLogging = true)
    {
        _backendPool = backendPool ?? throw new ArgumentNullException(nameof(backendPool));
        _tcpClientFactory = factory;
        _checkInterval = checkInterval;
        _timeout = timeout;
        _cancellationTokenSource = new CancellationTokenSource();
        this.enableConsoleLogging = enableConsoleLogging;
    }
    
    public void StartMonitoring()
    {
        Task.Run(() => LoopAsync(_cancellationTokenSource.Token));  
    }

    public void StopMonitoring()
    {
        _cancellationTokenSource.Cancel();
    }

    private async Task LoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var tasks = _backendPool.AllServers.Select(server => ProbeAsync(server, cancellationToken)).ToList();
            await Task.WhenAll(tasks);
            try
            {
                await Task.Delay(_checkInterval, cancellationToken);
            }
            catch (TaskCanceledException)
            {
                // Exit the loop if the delay was canceled
                break;
            }
        }
    }
    
    private async Task ProbeAsync(IBackendServer server, CancellationToken cancellationToken)
    {
        // ref to https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtokensource.createlinkedtokensource?view=net-8.0
        using var timeoutCancelationTokenSource = new CancellationTokenSource(_timeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCancelationTokenSource.Token);
        try
        {
            using var client = _tcpClientFactory.GetClient();
            linked.Token.Register(() =>
            {
                try
                {
                    client.Close();
                }
                catch (Exception e)
                {
                    if (enableConsoleLogging)
                        Console.WriteLine("Error closing client during health check: " + e.Message);
                }
            });
            await client.ConnectAsync(server.Endpoint.Address, server.Endpoint.Port).ConfigureAwait(false);
            server.IsHealthy = true;
            if (enableConsoleLogging)
                Console.WriteLine("Health check succeeded for " + server.Endpoint);

        }
        catch(Exception e)
        {
            if (enableConsoleLogging)
            {
                Console.WriteLine("Health check failed for " + server.Endpoint + ": " + e.Message);
            }
            server.IsHealthy = false;
        }
        
    }
}