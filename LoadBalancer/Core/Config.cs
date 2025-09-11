using System.Net;
using LoadBalancer.Enums;
using LoadBalancer.Interfaces;

namespace LoadBalancer.Core;

public class Config : IConfig
{
    public IPEndPoint ListenEnpoint { get; private set; } = new IPEndPoint(IPAddress.Any, 8080);
    public List<IPEndPoint> Backends { get; private set; } = new List<IPEndPoint>();
    public Algorithm Algorithm { get; private set; } = Algorithm.RoundRobin;
    public TimeSpan HealthInterval { get; private set; } = TimeSpan.FromSeconds(2); 
    public TimeSpan ConnectionTimeout { get; private set; } = TimeSpan.FromSeconds(3);
    public TimeSpan IdleTimeout { get; private set; } = TimeSpan.FromMinutes(10);
    public IConfig Parse(string[] args)
    {
        var cfg = new Config();

        for (int i = 0; i < args.Length; i++)
        {
            var a = args[i];
            switch (a)
            {
                case "--listen":
                    cfg.ListenEnpoint = ParseEndpoint(Next(args, ref i));
                    break;
                case "--backends":
                    cfg.Backends = Next(args, ref i).Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(ParseEndpoint).ToList();
                    break;
                case "--algorithm":
                    var alg = Next(args, ref i).ToLowerInvariant();
                    cfg.Algorithm = alg switch
                    {
                        "roundrobin" => Algorithm.RoundRobin,
                        "leastconn" => Algorithm.LeastConnections,
                        "iphash" => Algorithm.IpHashSameClientServer,
                        _ => Algorithm.RoundRobin,
                    };
                    break;
                case "--health-interval-ms":
                    cfg.HealthInterval = TimeSpan.FromMilliseconds(int.Parse(Next(args, ref i)));
                    break;
                case "--connect-timeout-ms":
                    cfg.ConnectionTimeout = TimeSpan.FromMilliseconds(int.Parse(Next(args, ref i)));
                    break;
                case "--idle-timeout-ms":
                    cfg.IdleTimeout = TimeSpan.FromMilliseconds(int.Parse(Next(args, ref i)));
                    break;
                case "--help":
                case "-h":
                    Console.WriteLine(@"Usage:
                    L4LB --listen <ip:port> --backends <ip1:port1,ip2:port2,...> [options]
                    Options:
                      --listen <ip:port>            Listener endpoint (default 0.0.0.0:8080)
                      --backends <list>             Comma-separated backend endpoints
                      --algorithm <name>            roundrobin | leastconn | iphash (default roundrobin)
                      --health-interval-ms <ms>     Probe interval (default 2000)
                      --connect-timeout-ms <ms>     Backend connect timeout (default 3000)
                      --idle-timeout-ms <ms>        Idle connection timeout (default 600000 - 10 minutes)
                      --help, -h                    Show this help");
                    Environment.Exit(0);
                    break;
                default:
                    throw new ArgumentException($"Unknown arg: {a}");
            }
        }

        if (cfg.Backends.Count == 0)
            throw new ArgumentException("--backends is required");

        return cfg;
    }
    
    private static IPEndPoint ParseEndpoint(string s)
    {
        string host;
        int port;

        var lastColon = s.LastIndexOf(':');
        if (lastColon < 0) throw new FormatException($"Invalid endpoint: {s}");

        host = s.Substring(0, lastColon);
        var portStr = s.Substring(lastColon + 1);
        if (!int.TryParse(portStr, out port)) throw new FormatException($"Invalid port: {s}");

        if (string.IsNullOrWhiteSpace(host)) host = "0.0.0.0";

        if (!System.Net.IPAddress.TryParse(host, out var ip))
        {
            var addresses = System.Net.Dns.GetHostAddresses(host);
            ip = addresses[0]; // take the first resolved address
        }

        return new IPEndPoint(ip, port);
    }
    
    private static string Next(string[] args, ref int i)
    {
        if (i + 1 >= args.Length) throw new ArgumentException($"Missing value for {args[i]}");
        return args[++i];
    }
}