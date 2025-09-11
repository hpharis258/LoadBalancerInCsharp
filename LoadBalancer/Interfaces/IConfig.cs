using System.Net;
using LoadBalancer.Enums;
namespace LoadBalancer.Interfaces;

public interface IConfig
{
    IPEndPoint ListenEnpoint { get; }
    List<IPEndPoint> Backends { get; }
    Algorithm Algorithm { get; }
    TimeSpan HealthInterval { get; }
    TimeSpan ConnectionTimeout { get; }
    TimeSpan IdleTimeout { get; }
    IConfig Parse(string[] args);
}