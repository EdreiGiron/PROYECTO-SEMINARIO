using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedDiff.Api.Services;

namespace RedDiff.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class CompareController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IDiffService _diff;
    public CompareController(AppDbContext db, IDiffService diff){ _db=db; _diff=diff; }

    public record CompareRequest(int Config1Id, int Config2Id);

    [HttpPost]
    public async Task<ActionResult> Post([FromBody] CompareRequest req)
    {
        var c1 = await _db.Configurations.AsNoTracking().FirstOrDefaultAsync(c=>c.ConfigId==req.Config1Id);
        var c2 = await _db.Configurations.AsNoTracking().FirstOrDefaultAsync(c=>c.ConfigId==req.Config2Id);
        if (c1 == null || c2 == null) return NotFound("Alguna configuración no existe");
        if (c1.DeviceId != c2.DeviceId) return BadRequest("Ambas configuraciones deben ser del mismo dispositivo");
        var data = _diff.Compare(c1.Contenido, c2.Contenido);
        return Ok(data);
    }
}
