using Renci.SshNet;
using Renci.SshNet.Common;
using System.Text;
using System.Text.RegularExpressions;

namespace RedDiff.Api.Services
{
    public interface ISshClientService
    {
        Task<string> GetRunningConfigAsync(
            string host, int port, string? username, string? password, string? enablePassword,
            CancellationToken ct = default);
    }

    public class SshClientService : ISshClientService
    {
        // Prompt: línea que termina en '>' (modo user) o '#' (modo privilegiado)
        private static readonly Regex PromptAny = new(@"(?m)[^\r\n]*[>#]\s?$", RegexOptions.Compiled);

        // "Password:" o "password:" (acepta espacios y variantes)
        private static readonly Regex PromptEnablePwd = new(@"(?mi)^\s*(password|contraseña)\s*[:>]\s*$", RegexOptions.Compiled);

        // Paginación (por si el equipo insiste)
        private static readonly Regex MorePattern = new(@"--More--|<---\s*More\s*--->", RegexOptions.Compiled);

        private static readonly TimeSpan THandshake = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan TShort = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan TMed = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan TLong = TimeSpan.FromSeconds(30);

        public async Task<string> GetRunningConfigAsync(
            string host, int port, string? user, string? pass, string? enable, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
                throw new InvalidOperationException("Usuario/contraseña SSH requeridos.");

            // Renci soporta cifrados/algoritmos legacy que IOS viejos exponen (CBC, dh-group14-sh1, etc.)
            using var client = new SshClient(host, port <= 0 ? 22 : port, user!, pass!);
            client.ConnectionInfo.Timeout = THandshake;
            client.KeepAliveInterval = TimeSpan.FromSeconds(30);
            client.Connect();

            try
            {
                using var shell = client.CreateShellStream("vt100", 160, 48, 800, 600, 1 << 16);

                // 1) Prompt inicial
                var initial = Expect(shell, PromptAny, TMed, ct);

                // ¿Ya estamos privilegiados?
                var havePriv = initial.Contains("#");

                // 2) Subir a privilegio SOLO si hace falta y tenemos enable
                if (!havePriv && !string.IsNullOrWhiteSpace(enable))
                {
                    WriteLine(shell, "enable");
                    // Algunos IOS piden password, otros no (si ya estás en AAA que te da priv 15)
                    var maybePwd = ExpectOrNull(shell, PromptEnablePwd, TShort, ct);
                    if (maybePwd != null)
                    {
                        WriteLine(shell, enable!);
                        // Tras enviar enable, espera prompt '#'
                        Expect(shell, PromptAny, TMed, ct);
                    }
                    else
                    {
                        // No pidió password: valida que ya estemos en '#'
                        Expect(shell, PromptAny, TMed, ct);
                    }
                }

                // 3) Desactivar paginación / ajustar ancho (intenta varios, se ignoran si no aplican)
                SendCommandSafe(shell, "terminal length 0", ct);
                SendCommandSafe(shell, "terminal width 511", ct);
                SendCommandSafe(shell, "terminal pager 0", ct); // ASA/NX-OS; si no aplica, queda igual

                // 4) Ejecutar show run
                var raw = RunCommandWithMore(shell, "show running-config", TLong, ct);

                // 5) Limpieza de eco y prompt
                var result = StripEchoAndPrompt(raw, "show running-config");

                return result.Trim();
            }
            finally
            {
                if (client.IsConnected) client.Disconnect();
            }
        }

        // === Helpers =====================================================================

        private static void WriteLine(ShellStream shell, string cmd)
        {
            shell.WriteLine(cmd);
        }

        /// <summary>
        /// Envía un comando y espera un prompt. Ignora errores de comando (si el equipo no lo soporta).
        /// </summary>
        private static void SendCommandSafe(ShellStream shell, string cmd, CancellationToken ct)
        {
            try
            {
                WriteLine(shell, cmd);
                _ = ExpectOrNull(shell, PromptAny, TimeSpan.FromSeconds(3), ct);
            }
            catch { /* ignora */ }
        }

        /// <summary>
        /// Ejecuta un comando y lee hasta prompt, resolviendo posibles "--More--".
        /// </summary>
        private static string RunCommandWithMore(ShellStream shell, string cmd, TimeSpan timeout, CancellationToken ct)
        {
            var sb = new StringBuilder();
            WriteLine(shell, cmd);

            var end = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < end)
            {
                ct.ThrowIfCancellationRequested();

                if (shell.DataAvailable)
                {
                    var chunk = shell.Read();
                    sb.Append(chunk);

                    // ¿Paginación?
                    if (MorePattern.IsMatch(sb.ToString()))
                    {
                        // Limpia el marcador visual y sigue
                        // En IOS comúnmente Space avanza
                        shell.Write(" ");
                        // Opcional: borra el patrón para que no contamine la salida
                        sb = new StringBuilder(MorePattern.Replace(sb.ToString(), string.Empty));
                        continue;
                    }

                    // ¿Vimos prompt?
                    if (PromptAny.IsMatch(sb.ToString()))
                    {
                        return sb.ToString();
                    }
                }
                Thread.Sleep(40);
            }
            throw new SshOperationTimeoutException($"Timeout esperando el prompt tras '{cmd}'.");
        }

        /// <summary>
        /// Espera hasta encontrar pattern o lanza timeout.
        /// </summary>
        private static string Expect(ShellStream shell, Regex pattern, TimeSpan timeout, CancellationToken ct)
        {
            var sb = new StringBuilder();
            var end = DateTime.UtcNow + timeout;

            while (DateTime.UtcNow < end)
            {
                ct.ThrowIfCancellationRequested();

                if (shell.DataAvailable)
                {
                    var chunk = shell.Read();
                    sb.Append(chunk);
                    if (pattern.IsMatch(sb.ToString()))
                        return sb.ToString();
                }
                Thread.Sleep(40);
            }
            throw new SshOperationTimeoutException($"Timeout esperando patrón '{pattern}'.");
        }

        /// <summary>
        /// Igual que Expect pero devuelve null si no aparece el patrón a tiempo.
        /// </summary>
        private static string? ExpectOrNull(ShellStream shell, Regex pattern, TimeSpan timeout, CancellationToken ct)
        {
            var sb = new StringBuilder();
            var end = DateTime.UtcNow + timeout;

            while (DateTime.UtcNow < end)
            {
                ct.ThrowIfCancellationRequested();

                if (shell.DataAvailable)
                {
                    var chunk = shell.Read();
                    sb.Append(chunk);
                    if (pattern.IsMatch(sb.ToString()))
                        return sb.ToString();
                }
                Thread.Sleep(40);
            }
            return null;
        }

        /// <summary>
        /// Quita eco del comando y prompt final. Conserva el cuerpo de la configuración.
        /// </summary>
        private static string StripEchoAndPrompt(string text, string command)
        {
            // Normaliza saltos
            var lines = text.Replace("\r", "").Split('\n').ToList();

            // Quita vacías al inicio
            while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[0])) lines.RemoveAt(0);

            // Quita la línea del eco del comando (si aparece)
            if (lines.Count > 0 && lines[0].Contains(command, StringComparison.OrdinalIgnoreCase))
                lines.RemoveAt(0);

            // Quita prompt final si está al final
            if (lines.Count > 0 && PromptAny.IsMatch(lines[^1])) lines.RemoveAt(lines.Count - 1);

            // A veces IOS pone una línea tipo "Building configuration..." arriba: la dejamos (es parte del contexto)
            return string.Join('\n', lines);
        }
    }
}
