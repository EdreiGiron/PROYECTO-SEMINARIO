using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedDiff.Api.Models;
using RedDiff.Api.Services;
using System.ComponentModel.DataAnnotations;

namespace RedDiff.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class DevicesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICryptoService _crypto;
    public DevicesController(AppDbContext db, ICryptoService crypto) { _db = db; _crypto = crypto; }

    [HttpGet]
    public async Task<ActionResult<object>> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? q = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var baseQuery = _db.Devices.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            baseQuery = baseQuery.Where(d => d.Nombre.Contains(term) || d.IpAddress.Contains(term) || (d.Tipo != null && d.Tipo.Contains(term)));
        }

        var total = await baseQuery.CountAsync();
        var items = await baseQuery
            .OrderBy(d => d.DeviceId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new
            {
                d.DeviceId,
                d.Nombre,
                d.IpAddress,
                d.Tipo,
                d.Protocolo,
                d.Puerto,
                d.Activo,
                d.FechaRegistro,
                HasCred = d.UsernameDev != null
            }).ToListAsync();

        return Ok(new { total, page, pageSize, items });
    }

    public class DeviceDto
    {
        [Required, MinLength(2)]
        public string Nombre { get; set; } = string.Empty;

        [Required, RegularExpression(@"^\d{1,3}(\.\d{1,3}){3}$", ErrorMessage = "IP inválida (usa IPv4 simple)")]
        public string IpAddress { get; set; } = string.Empty;

        public string? Tipo { get; set; }

        [Required, RegularExpression(@"^(Telnet|SSH)$", ErrorMessage = "Protocolo debe ser Telnet o SSH")]
        public string Protocolo { get; set; } = "Telnet";

        [Range(1, 65535)]
        public int Puerto { get; set; } = 23;

        public string? UsernameDev { get; set; }
        public string? PasswordDev { get; set; }
        public string? EnablePassword { get; set; }
    }

    [HttpPost]
    public async Task<ActionResult> Post([FromBody] DeviceDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        if (await _db.Devices.AnyAsync(d => d.IpAddress == dto.IpAddress && d.Activo, ct))
            return Conflict("Ya existe un dispositivo activo con esa IP");

        var dev = new Device
        {
            Nombre = dto.Nombre.Trim(),
            IpAddress = dto.IpAddress.Trim(),
            Tipo = dto.Tipo?.Trim(),
            Protocolo = dto.Protocolo,
            Puerto = dto.Puerto,
            UsernameDev = dto.UsernameDev,
            PasswordDevEnc = dto.PasswordDev is null ? null : _crypto.Encrypt(dto.PasswordDev),
            EnablePasswordEnc = dto.EnablePassword is null ? null : _crypto.Encrypt(dto.EnablePassword),
            Activo = true,
            FechaRegistro = DateTime.UtcNow
        };

        _db.Devices.Add(dev);
        var rows = await _db.SaveChangesAsync(ct); 

        if (rows <= 0 || dev.DeviceId <= 0)
            return Problem(statusCode: 500,
                title: "No se pudo crear el dispositivo",
                detail: "SaveChanges no afectó filas o no se obtuvo el ID generado.");
        return CreatedAtAction(nameof(GetById), new { id = dev.DeviceId }, new { dev.DeviceId });
    }


    [HttpPatch("{id:int}/disable")]
    public async Task<ActionResult> Disable(int id)
    {
        var dev = await _db.Devices.FindAsync(id);
        if (dev is null) return NotFound();
        dev.Activo = false;
        await _db.SaveChangesAsync();
        return Ok(new { dev.DeviceId, dev.Activo });
    }

    [HttpPatch("{id:int}/enable")]
    public async Task<ActionResult> Enable(int id)
    {
        var dev = await _db.Devices.FindAsync(id);
        if (dev is null) return NotFound();
        dev.Activo = true;
        await _db.SaveChangesAsync();
        return Ok(new { dev.DeviceId, dev.Activo });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] DeviceUpdateRequest dto)
    {
        var dev = await _db.Devices.FirstOrDefaultAsync(d => d.DeviceId == id && d.Activo);
        if (dev == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(dto.Protocolo))
        {
            var proto = dto.Protocolo.ToUpperInvariant();
            if (proto != "SSH" && proto != "TELNET")
                return BadRequest("Protocolo debe ser SSH o Telnet.");
            dev.Protocolo = proto;
        }

        if (dto.Puerto.HasValue)
        {
            if (dto.Puerto.Value < 1 || dto.Puerto.Value > 65535) return BadRequest("Puerto inválido.");
            dev.Puerto = dto.Puerto.Value;
        }

        if (!string.IsNullOrWhiteSpace(dto.Nombre)) dev.Nombre = dto.Nombre.Trim();
        if (!string.IsNullOrWhiteSpace(dto.IpAddress)) dev.IpAddress = dto.IpAddress.Trim();
        if (!string.IsNullOrWhiteSpace(dto.Tipo)) dev.Tipo = dto.Tipo.Trim();
        if (!string.IsNullOrWhiteSpace(dto.Username)) dev.UsernameDev = dto.Username.Trim();
        if (dto.Activo.HasValue) dev.Activo = dto.Activo.Value;

        if (!string.IsNullOrWhiteSpace(dto.Password))
            dev.PasswordDevEnc = _crypto.Encrypt(dto.Password);

        if (!string.IsNullOrWhiteSpace(dto.Enable))
            dev.EnablePasswordEnc = _crypto.Encrypt(dto.Enable);

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<object>> GetById(int id)
    {
        var d = await _db.Devices
            .AsNoTracking()
            .Where(x => x.DeviceId == id)
            .Select(x => new
            {
                x.DeviceId,
                x.Nombre,
                x.IpAddress,
                x.Tipo,
                x.Protocolo,
                x.Puerto,
                x.Activo,
                x.FechaRegistro,
                HasCred = x.UsernameDev != null
            })
            .FirstOrDefaultAsync();

        if (d is null) return NotFound();
        return Ok(d);
    }
}
