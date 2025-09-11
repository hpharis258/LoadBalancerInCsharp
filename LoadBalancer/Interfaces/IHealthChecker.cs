namespace LoadBalancer.Interfaces;

public interface IHealthChecker
{
    void StartMonitoring();
    void StopMonitoring();
}