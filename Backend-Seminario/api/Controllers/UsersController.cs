using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedDiff.Api;
using RedDiff.Api.Models;

namespace RedDiff.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "AdminOnly")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<UsersController> _logger;

    public UsersController(AppDbContext db, ILogger<UsersController> logger)
    {
        _db = db;
        _logger = logger;
    }

    public record PagedUsers(int total, int page, int pageSize, IEnumerable<object> items);
    public record SetRoleDto(string Role);

    [HttpGet]
    public async Task<ActionResult<PagedUsers>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var baseQuery = _db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            baseQuery = baseQuery.Where(u =>
                u.Username.ToLower().Contains(term) ||
                (u.NombreCompleto != null && u.NombreCompleto.ToLower().Contains(term)));
        }

        var total = await baseQuery.CountAsync();

        var items = await baseQuery
            .OrderBy(u => u.UserId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.UserId,
                u.Username,
                u.NombreCompleto,
                u.Activo,
                Role = u.Role ?? "User"
            })
            .ToListAsync();

        return Ok(new PagedUsers(total, page, pageSize, items));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<object>> GetOne(int id)
    {
        var u = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == id);
        if (u is null) return NotFound();

        return Ok(new
        {
            u.UserId,
            u.Username,
            u.NombreCompleto,
            u.Activo,
            Role = u.Role ?? "User"
        });
    }

    [HttpPut("{id:int}/role")]
    public async Task<ActionResult> SetRole(int id, [FromBody] SetRoleDto dto)
    {
        if (dto is null || string.IsNullOrWhiteSpace(dto.Role))
            return BadRequest(new { title = "Role requerido (Admin o User)" });

        var role = dto.Role.Trim();
        if (role != "Admin" && role != "User")
            return BadRequest(new { title = "Role inválido. Debe ser Admin o User." });

        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id);
        if (user is null) return NotFound();

        if ((user.Role ?? "User") == "Admin" && role == "User")
        {
            var activeAdmins = await _db.Users.CountAsync(u => (u.Role ?? "User") == "Admin" && u.Activo);
            if (activeAdmins <= 1)
                return Conflict(new { title = "No se puede remover el último Admin activo." });
        }

        user.Role = role;
        await _db.SaveChangesAsync();
        return Ok(new { user.UserId, user.Username, user.Role });
    }

    [HttpPost("{id:int}/activate")]
    public async Task<ActionResult> Activate(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id);
        if (user is null) return NotFound();
        user.Activo = true;
        await _db.SaveChangesAsync();
        return Ok(new { user.UserId, user.Activo });
    }

    [HttpPost("{id:int}/deactivate")]
    public async Task<ActionResult> Deactivate(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id);
        if (user is null) return NotFound();

        if ((user.Role ?? "User") == "Admin" && user.Activo)
        {
            var activeAdmins = await _db.Users.CountAsync(u => (u.Role ?? "User") == "Admin" && u.Activo);
            if (activeAdmins <= 1)
                return Conflict(new { title = "No se puede desactivar al último Admin activo." });
        }

        user.Activo = false;
        await _db.SaveChangesAsync();
        return Ok(new { user.UserId, user.Activo });
    }
}
