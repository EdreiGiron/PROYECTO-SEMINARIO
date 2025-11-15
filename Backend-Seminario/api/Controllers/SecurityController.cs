using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedDiff.Api.Services;

namespace RedDiff.Api.Controllers;

[ApiController]
[Route("api/configs/{configId:int}/baseline-check")]
[Authorize(Roles = "Admin")]
public class SecurityController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IBaselineService _baseline;
    public SecurityController(AppDbContext db, IBaselineService baseline){ _db=db; _baseline=baseline; }

    [HttpGet]
    public async Task<ActionResult> Get(int configId)
    {
        var c = await _db.Configurations.AsNoTracking().FirstOrDefaultAsync(x=>x.ConfigId==configId);
        if (c is null) return NotFound();
        var res = _baseline.Check(c.Contenido).ToList();
        return Ok(new { rulesChecked = res.Count, results = res });
    }
}
