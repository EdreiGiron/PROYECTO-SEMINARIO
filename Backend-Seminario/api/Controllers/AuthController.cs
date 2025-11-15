using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using RedDiff.Api;
using RedDiff.Api.Models;
using RedDiff.Api.Services;
using System.Security.Claims;

namespace RedDiff.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _cfg;
    private readonly IJwtService _jwt;

    public AuthController(AppDbContext db, IConfiguration cfg, IJwtService jwt)
    { _db = db; _cfg = cfg; _jwt = jwt; }

    public record GoogleLoginDto(string IdToken);

    [AllowAnonymous]
    [HttpPost("google")]
    public async Task<ActionResult<object>> GoogleLogin([FromBody] GoogleLoginDto dto, CancellationToken ct)
    {
        var clientId = _cfg["Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
            return Problem(statusCode: 500, title: "Falta Google:ClientId en configuración");

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(dto.IdToken, new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { clientId }
            });
        }
        catch (Exception ex)
        {
            return Unauthorized(new { title = "ID token inválido", detail = ex.Message });
        }

        var email = payload.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
            return Unauthorized(new { title = "Email no presente en el token de Google" });

        var allowed = (Environment.GetEnvironmentVariable("ADMIN_EMAILS") ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == email, ct);

        if (user is null)
        {
            user = new User
            {
                Username = email,
                PasswordHash = string.Empty,
                NombreCompleto = payload.Name ?? email,
                Activo = true,
                Role = allowed.Contains(email, StringComparer.OrdinalIgnoreCase) ? "Admin" : "User"
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);
        }
        else
        {
            if (!user.Activo) return Unauthorized(new { title = "Usuario deshabilitado" });

            var shouldBeAdmin = allowed.Contains(email, StringComparer.OrdinalIgnoreCase);
            var targetRole = shouldBeAdmin ? "Admin" : (user.Role ?? "User");
            if (user.Role != targetRole)
            {
                user.Role = targetRole;
                await _db.SaveChangesAsync(ct);
            }
        }

        var token = _jwt.CreateToken(user.Username, user.Role ?? "User", user.NombreCompleto);

        return Ok(new
        {
            token,
            user = new { user.UserId, user.Username, user.NombreCompleto, role = user.Role }
        });
    }


    [Authorize]
    [HttpGet("me")]
    public ActionResult<object> Me()
    {
        var username = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
        var nombre = User.FindFirst(ClaimTypes.Name)?.Value ?? username;
        var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
        return Ok(new { username, nombre, role });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<object>> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var user = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == req.Username && u.Activo, ct);

        if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { title = "Credenciales inválidas" });

        var token = _jwt.CreateToken(user.Username, user.Role);
        return Ok(new { token, user = new { user.UserId, user.Username, user.NombreCompleto, user.Role } });
    }

    public record LoginRequest(string Username, string Password);
}

