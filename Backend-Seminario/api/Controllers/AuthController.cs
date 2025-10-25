using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedDiff.Api.Models;
using RedDiff.Api.Services;
using BCrypt.Net;

namespace RedDiff.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoginController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IJwtService _jwt;
    public LoginController(AppDbContext db, IJwtService jwt)
    {
        _db = db; _jwt = jwt;
    }

    public record LoginRequest(string Username, string Password);
    public record LoginResponse(string Token);

    [HttpPost]
    public async Task<ActionResult<LoginResponse>> Post([FromBody] LoginRequest req)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Username == req.Username && u.Activo);
        if (user is null) return Unauthorized();
        if (!BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash)) return Unauthorized();
        var token = _jwt.CreateToken(user.Username);
        return Ok(new LoginResponse(token));
    }
}
