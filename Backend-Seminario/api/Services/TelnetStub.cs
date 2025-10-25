namespace RedDiff.Api.Services;
public interface ITelnetClient
{
    Task<string> GetRunningConfigAsync(string host, int port, string? username, string? password, string? enablePassword, CancellationToken ct=default);
}
public class FakeTelnetClient : ITelnetClient
{
    public Task<string> GetRunningConfigAsync(string host, int port, string? username, string? password, string? enablePassword, CancellationToken ct=default)
    {
        // Simula una config "show running-config"
        var sample = string.Join("\n", new[]{
            "version 15.1",
            "service password-encryption",
            "hostname Router_Central",
            "enable secret 5 $1$12345678$abcdefghijklmnopqrstuv",
            "line vty 0 4",
            " transport input telnet",
            " banner login ^CAviso: acceso solo autorizado^C",
        });
        return Task.FromResult(sample);
    }
}
