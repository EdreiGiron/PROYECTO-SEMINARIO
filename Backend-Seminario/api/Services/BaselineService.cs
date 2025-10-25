using System.Text.RegularExpressions;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace RedDiff.Api.Services;

public class BaselineRule
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Description { get; set; } = "";
    public string Check { get; set; } = ""; // texto literal o regex
    public bool Regex { get; set; } = false;
}

public record BaselineCheckResult(string Id, string Description, bool Cumple, string? Detalle);

public interface IBaselineService
{
    (IEnumerable<BaselineRule> Rules, string Path) LoadRules();
    IEnumerable<BaselineCheckResult> Check(string configText);
}

public class BaselineService : IBaselineService
{
    private readonly IConfiguration _cfg;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<BaselineService> _log;

    public BaselineService(IConfiguration cfg, IWebHostEnvironment env, ILogger<BaselineService> log)
    {
        _cfg = cfg; _env = env; _log = log;
    }

    public (IEnumerable<BaselineRule> Rules, string Path) LoadRules()
    {
        // 1) Variables de entorno / appsettings
        var envPath = Environment.GetEnvironmentVariable("BASELINE__PATH");
        var cfgPath = _cfg["Baseline:Path"];

        // 2) Candidatos por defecto (relativos al ContentRoot y al directorio base del proceso)
        var candidates = new List<string?>
        {
            envPath,
            cfgPath,
            Path.Combine(_env.ContentRootPath, "baseline", "baseline_cisco.yaml"),
            Path.Combine(AppContext.BaseDirectory, "baseline", "baseline_cisco.yaml"),
            "/etc/reddiff/baseline/baseline_cisco.yaml" // opción de montaje por volumen
        };

        // Normaliza y busca el primero que exista
        foreach (var cand in candidates.Where(c => !string.IsNullOrWhiteSpace(c)))
        {
            var full = MakeAbsolute(cand!);
            if (File.Exists(full))
            {
                try
                {
                    var yaml = File.ReadAllText(full);
                    var des = new DeserializerBuilder()
                        .WithNamingConvention(CamelCaseNamingConvention.Instance) // mapea id->Id, etc.
                        .Build();

                    var rules = des.Deserialize<List<BaselineRule>>(yaml) ?? new List<BaselineRule>();
                    _log.LogInformation("[Baseline] Cargado desde: {Path} ({Count} reglas)", full, rules.Count);
                    return (rules, full);
                }
                catch (Exception ex)
                {
                    _log.LogError(ex, "[Baseline] Error leyendo YAML en {Path}", full);
                    return (Enumerable.Empty<BaselineRule>(), full);
                }
            }
        }

        _log.LogWarning("[Baseline] Archivo no encontrado. Probados: {Paths}", string.Join(" | ", candidates));
        return (Enumerable.Empty<BaselineRule>(), "");
    }

    public IEnumerable<BaselineCheckResult> Check(string configText)
    {
        var (rules, _) = LoadRules();
        var text = configText ?? string.Empty;

        foreach (var r in rules)
        {
            bool ok;
            string detalle;
            if (r.Regex)
            {
                ok = Regex.IsMatch(text, r.Check, RegexOptions.Multiline);
                detalle = ok ? "Coincidencia por regex" : "No coincide regex";
            }
            else
            {
                ok = text.Contains(r.Check, StringComparison.OrdinalIgnoreCase);
                detalle = ok ? "Texto encontrado" : "Texto no encontrado";
            }
            yield return new BaselineCheckResult(r.Id, r.Description, ok, detalle);
        }
    }

    private string MakeAbsolute(string path)
    {
        if (Path.IsPathRooted(path)) return path;
        // Relativo al ContentRoot de la app (en Docker suele ser /app)
        return Path.GetFullPath(Path.Combine(_env.ContentRootPath, path));
    }
}
