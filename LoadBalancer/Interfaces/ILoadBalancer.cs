namespace LoadBalancer.Interfaces;

public interface ILoadBalancer
{
    void Start();
    Task StopAsync();
}