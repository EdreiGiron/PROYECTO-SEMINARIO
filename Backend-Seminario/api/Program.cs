using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RedDiff.Api;
using RedDiff.Api.Models;
using RedDiff.Api.Services;
using System.Text;
using System.Threading;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// PostgreSQL
var conn = Environment.GetEnvironmentVariable("POSTGRES_CONNECTION")
           ?? builder.Configuration.GetConnectionString("Postgres");

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(conn, o =>
        o.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(2),
            errorCodesToAdd: null)));

// JWT
var key = Environment.GetEnvironmentVariable("JWT__KEY") ?? builder.Configuration["Jwt:Key"] ?? "change_me";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
        };
    });

builder.Services.AddAuthorization();

// CORS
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

builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddSingleton<ICryptoService, AesCryptoService>();
builder.Services.AddScoped<ITelnetClient, FakeTelnetClient>();
builder.Services.AddScoped<IDiffService, DiffService>();
builder.Services.AddScoped<IBaselineService, BaselineService>();
builder.Services.AddScoped<ISshClientService, SshClientService>();


builder.Services.AddControllers();

var app = builder.Build();

// TOMAR ERRORES
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}
app.Map("/error", (HttpContext http) =>
{
    return Results.Problem(title: "Server error", statusCode: 500);
});

//VALIDAR QUE LA BASE DE DATOS ESTE LISTA
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    var attempts = 10;
    while (true)
    {
        try { db.Database.EnsureCreated(); break; }
        catch (Exception ex)
        {
            attempts--;
            if (attempts <= 0) throw;
            Console.WriteLine($"[DB] Aún no lista ({ex.Message}). Reintento en 2s... ({attempts} restantes)");
            Thread.Sleep(2000);
        }
    }

    //AGREGAR USUARIO ADMIN SI NO EXISTE EN LA BASE DE DATOS
    if (!db.Users.Any())
    {
        db.Users.Add(new User
        {
            Username = "admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
            Activo = true,
            NombreCompleto = "Administrador RedDiff"
        });
        db.SaveChanges();
    }
}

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
