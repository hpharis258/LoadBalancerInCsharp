Layer 4 TCP Load Balancer in C#
Sample usage:
dotnet run -- --listen 0.0.0.0:8080 --backends 127.0.0.1:5001,127.0.0.1:5002,127.0.0.1:5003 --algorithm roundrobin
