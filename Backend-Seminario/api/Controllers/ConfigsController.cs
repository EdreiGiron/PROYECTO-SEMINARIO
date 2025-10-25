using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedDiff.Api.Models;
using RedDiff.Api.Services;
using System.Security.Cryptography;
using System.Text;

namespace RedDiff.Api.Controllers;

[ApiController]
[Route("api/devices/{deviceId:int}/[controller]")]
[Authorize]
public class ConfigsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITelnetClient _telnet;
    private readonly ISshClientService _ssh;
    private readonly ICryptoService _crypto;

    public ConfigsController(AppDbContext db, ITelnetClient telnet, ISshClientService ssh, ICryptoService crypto)
    { _db=db; _telnet=telnet; _ssh=ssh; _crypto=crypto; }

    [HttpPost]
    public async Task<ActionResult> Capture(int deviceId, CancellationToken ct)
    {
        var dev = await _db.Devices.FirstOrDefaultAsync(d=>d.DeviceId==deviceId && d.Activo, ct);
        if (dev is null) return NotFound("Dispositivo no encontrado o inactivo");

        string? pass = null, enab = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(dev.PasswordDevEnc))
                pass = _crypto.Decrypt(dev.PasswordDevEnc);
            if (!string.IsNullOrWhiteSpace(dev.EnablePasswordEnc))
                enab = _crypto.Decrypt(dev.EnablePasswordEnc);
        }
        catch (CryptographicException ex)
        {
            return BadRequest($"Credenciales cifradas no válidas: {ex.Message}");
        }

        string cfg = dev.Protocolo?.Equals("SSH", StringComparison.OrdinalIgnoreCase) == true
            ? await _ssh.GetRunningConfigAsync(dev.IpAddress, dev.Puerto, dev.UsernameDev, pass, enab, ct)
            : await _telnet.GetRunningConfigAsync(dev.IpAddress, dev.Puerto, dev.UsernameDev, pass, enab, ct);

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cfg ?? "")));

        var entity = new Configuration{
            DeviceId = dev.DeviceId,
            FechaCaptura = DateTime.UtcNow,
            Contenido = cfg,
            HashSha256 = hash
        };
        _db.Configurations.Add(entity);
        await _db.SaveChangesAsync();
        return Ok(new { entity.ConfigId, entity.FechaCaptura, entity.HashSha256 });
    }

    public class ImportConfigDto { public string Contenido { get; set; } = ""; }

    [HttpPost("import")]
    public async Task<ActionResult> Import(int deviceId, [FromBody] ImportConfigDto dto)
    {
        var dev = await _db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.DeviceId == deviceId && d.Activo);
        if (dev is null) return NotFound("Dispositivo no encontrado o inactivo");

        var text = dto.Contenido ?? "";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

        var entity = new Configuration{
            DeviceId = dev.DeviceId,
            FechaCaptura = DateTime.UtcNow,
            Contenido = text,
            HashSha256 = hash
        };
        _db.Configurations.Add(entity);
        await _db.SaveChangesAsync();
        return Ok(new { entity.ConfigId, entity.FechaCaptura, entity.HashSha256 });
    }

    [HttpGet]
    public async Task<ActionResult> List(int deviceId, [FromQuery]int page=1, [FromQuery]int pageSize=20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var q = _db.Configurations.AsNoTracking().Where(c=>c.DeviceId==deviceId);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(c=>c.FechaCaptura)
            .Skip((page-1)*pageSize)
            .Take(pageSize)
            .Select(c=> new { c.ConfigId, c.FechaCaptura, c.HashSha256 })
            .ToListAsync();

        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("{configId:int}")]
    public async Task<ActionResult> GetOne(int deviceId, int configId)
    {
        var c = await _db.Configurations.AsNoTracking().FirstOrDefaultAsync(x=>x.ConfigId==configId && x.DeviceId==deviceId);
        if (c is null) return NotFound();
        return Ok(new { c.ConfigId, c.FechaCaptura, c.Contenido });
    }
}
