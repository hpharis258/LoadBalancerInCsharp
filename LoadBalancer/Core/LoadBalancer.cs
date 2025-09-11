using System.Buffers;
using System.Net;
using System.Net.Sockets;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Core;

public class LoadBalancer : ILoadBalancer
{
    private readonly TcpListener _TcpListener;
    private readonly IBackendPool _backendPool;
    private readonly TimeSpan _connectionTimeout;
    private readonly TimeSpan _iddleTimeout;
    private readonly CancellationTokenSource _shutdown = new();
    
    public LoadBalancer(IPEndPoint listenEndpoint, IBackendPool backendPool, TimeSpan connectionTimeout, TimeSpan iddleTimeout)
    {
        _TcpListener = new TcpListener(listenEndpoint);
        _backendPool = backendPool ?? throw new ArgumentNullException(nameof(backendPool));
        _connectionTimeout = connectionTimeout;
        _iddleTimeout = iddleTimeout;
    }
    
    public async void Start()
    {
        _TcpListener.Start();
        Console.WriteLine("LoadBalancer started: listening on " + _TcpListener.LocalEndpoint);
        await AcceptLoopAsync();
    }

    public async Task StopAsync()
    {
        _shutdown.Cancel();
        _TcpListener.Stop();
        Console.WriteLine("LoadBalancer stopped.");
        await Task.Delay(200);
    }
    
    private async Task AcceptLoopAsync()
    {
        while (!_shutdown.IsCancellationRequested)
        {
            try
            {
                var client = await _TcpListener.AcceptTcpClientAsync();
                Console.WriteLine("Accepted connection from " + client.Client.RemoteEndPoint);
                await HandleClientAsync(client);
            }
            catch (OperationCanceledException)
            {
                // Listener has been stopped, exit the loop
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error accepting client: " + ex.Message);
            }
        }
    }

    private async Task HandleClientAsync(TcpClient client)
    {
        using (client)
        {
            var clientEp = (IPEndPoint)client.Client.RemoteEndPoint!;
            var backend = _backendPool.PickServer(clientEp);
            if (backend == null)
            {
                Console.WriteLine($"[LB] No healthy backends; rejecting {clientEp}");
                client.Close();
                return;
            }
            
            TcpClient? server = null;
            var cts = new CancellationTokenSource();
            var idleTimer = new Timer(_ => cts.Cancel(), null, _iddleTimeout, Timeout.InfiniteTimeSpan);
            
            try
            {
                using var timeoutCts = new CancellationTokenSource(_connectionTimeout);
                server = new TcpClient();
                var connectTask = server.ConnectAsync(backend.Endpoint.Address, backend.Endpoint.Port);
                using (timeoutCts.Token.Register(() => server.Close())) { }
                await connectTask.ConfigureAwait(false);
                if (!server.Connected) throw new Exception("connect failed");


                backend.IncrementActiveConnections();
                Console.WriteLine($"[PROXY] {clientEp} -> {backend}");


                using var clientStream = client.GetStream();
                using var serverStream = server.GetStream();


                var t1 = PumpAsync(clientStream, serverStream, idleTimer, cts.Token);
                var t2 = PumpAsync(serverStream, clientStream, idleTimer, cts.Token);


                await Task.WhenAny(t1, t2);
                cts.Cancel();
                await Task.WhenAll(Swallow(t1), Swallow(t2));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PROXY] error {clientEp} -> {backend}: {ex.Message}");
                backend.IsHealthy = false;
            }
            finally
            {
                idleTimer.Dispose();
                server?.Close();
                backend?.DecrementActiveConnections();
                client.Close();
            }
        }
    }
    
    private static async Task PumpAsync(NetworkStream src, NetworkStream dst, Timer idleTimer, CancellationToken ct)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(64 * 1024);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                int read;
                try { read = await src.ReadAsync(buffer, 0, buffer.Length, ct); }
                catch (OperationCanceledException) { break; }
                if (read <= 0) break;
                await dst.WriteAsync(buffer, 0, read, ct);
                await dst.FlushAsync(ct);
                idleTimer.Change(TimeSpan.FromMinutes(10), Timeout.InfiniteTimeSpan);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }


    private static async Task Swallow(Task t)
    {
        try { await t; } catch { }
    }
}
