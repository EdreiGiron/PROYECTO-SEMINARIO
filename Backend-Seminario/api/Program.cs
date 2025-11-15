using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RedDiff.Api;
using RedDiff.Api.Models;
using RedDiff.Api.Services;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// ---------- DB ----------
var conn =
    Environment.GetEnvironmentVariable("POSTGRES_CONNECTION")
    ?? builder.Configuration.GetConnectionString("Postgres")
    ?? builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("No se encontró cadena de conexión para Postgres.");

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(conn, o =>
        o.EnableRetryOnFailure(5, TimeSpan.FromSeconds(2), null)));

// ---------- Auth (JWT) ----------
var key = Environment.GetEnvironmentVariable("JWT__KEY")
          ?? builder.Configuration["Jwt:Key"]
          ?? "change_me";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
  .AddJwtBearer(o =>
  {
      o.TokenValidationParameters = new TokenValidationParameters
      {
          ValidateIssuer = false,
          ValidateAudience = false,
          ValidateIssuerSigningKey = true,
          IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
          // MUY IMPORTANTE: mapea el claim de rol
          RoleClaimType = ClaimTypes.Role,
          NameClaimType = ClaimTypes.NameIdentifier
      };

      // Respuestas JSON amigables para 401/403
      o.Events = new JwtBearerEvents
      {
          OnChallenge = context =>
          {
              // Evita el body por defecto
              context.HandleResponse();
              context.Response.StatusCode = 401;
              context.Response.ContentType = "application/json";
              return context.Response.WriteAsJsonAsync(new
              {
                  title = "No autenticado",
                  status = 401,
                  detail = "Tu sesión expiró o no enviaste credenciales."
              });
          },
          OnForbidden = context =>
          {
              context.Response.StatusCode = 403;
              context.Response.ContentType = "application/json";
              return context.Response.WriteAsJsonAsync(new
              {
                  title = "Acceso denegado",
                  status = 403,
                  detail = "No tienes permisos suficientes para esta operación."
              });
          }
      };
  });

// ---------- Autorización (políticas) ----------
builder.Services.AddAuthorization(opt =>
{
    opt.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
});


// ---------- CORS ----------
var origins = (Environment.GetEnvironmentVariable("CORS__ORIGINS") ?? "")
    .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(opt =>
{
    opt.AddPolicy("cors-default", p =>
    {
        if (origins.Length > 0)
            p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
        else
            p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

// ---------- Rate Limiter ----------
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 50,
                Window = TimeSpan.FromMinutes(1)
            }));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ---------- DI ----------
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddSingleton<ICryptoService, AesCryptoService>();
builder.Services.AddScoped<ITelnetClient, FakeTelnetClient>();
builder.Services.AddScoped<IDiffService, DiffService>();
builder.Services.AddScoped<IBaselineService, BaselineService>();
builder.Services.AddScoped<ISshClientService, SshClientService>();

builder.Services.AddControllers();

var app = builder.Build();

// ---------- Error handler ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}
app.Map("/error", (HttpContext _) => Results.Problem(title: "Server error", statusCode: 500));

// ---------- MIGRACIONES + SEED ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = app.Logger;

    var attempts = 10;
    while (true)
    {
        try
        {
            await db.Database.MigrateAsync();
            logger.LogInformation("Migraciones aplicadas correctamente.");
            break;
        }
        catch (Exception ex)
        {
            attempts--;
            logger.LogWarning(ex, "[DB] No lista. Reintento en 2s... ({Attempts} restantes)", attempts);
            if (attempts <= 0) throw;
            await Task.Delay(2000);
        }
    }

    // Asegura rol por defecto a registros antiguos sin rol
    var toFix = db.Users.Where(u => u.Role == null || u.Role == "");
    if (await toFix.AnyAsync())
    {
        await toFix.ExecuteUpdateAsync(s => s.SetProperty(u => u.Role, "User"));
    }

    if (!await db.Users.AnyAsync())
    {
        db.Users.Add(new User
        {
            Username = "admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
            NombreCompleto = "Administrador RedDiff",
            Activo = true,
            Role = "Admin"
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Usuario admin sembrado.");
    }
}

// ---------- pipeline ----------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("cors-default");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
