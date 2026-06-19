using System.Text;
using System.Text.Json.Serialization;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using dotnetapp.Configuration;
using dotnetapp.Data;
using dotnetapp.Middleware;
using dotnetapp.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Connection string ──────────────────────────────────────────────────────
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

// ── Options & validation ───────────────────────────────────────────────────
builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(o =>
    {
        if (string.IsNullOrWhiteSpace(o.Key))   return false;
        if (string.IsNullOrWhiteSpace(o.Issuer))   return false;
        if (string.IsNullOrWhiteSpace(o.Audience)) return false;
        return Encoding.UTF8.GetByteCount(o.Key) >= 32;
    }, "Jwt:Key must be at least 32 UTF-8 bytes.")
    .ValidateOnStart();

builder.Services
    .AddOptions<CorsOptions>()
    .Bind(builder.Configuration.GetSection(CorsOptions.SectionName))
    .Validate(o =>
    {
        // In development, AllowAllOrigins bypasses the origin list requirement
        if (o.AllowAllOrigins) return true;

        if (o.AllowedOrigins == null || o.AllowedOrigins.Length == 0)
            return false;
        if (Array.Exists(o.AllowedOrigins, x => x == "*"))
            return false;
        return true;
    }, "Cors:AllowedOrigins must be non-empty and must not contain \"*\" (use AllowAllOrigins:true in Development instead).")
    .ValidateOnStart();

// ── Database ───────────────────────────────────────────────────────────────
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// ── DI registrations ───────────────────────────────────────────────────────
builder.Services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
builder.Services.AddSingleton<JwtTokenService>();

builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<ResortService>();

// ── CORS ───────────────────────────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("Spa", policy =>
    {
        var corsOpts = builder.Configuration
            .GetSection(CorsOptions.SectionName)
            .Get<CorsOptions>() ?? new CorsOptions();

        if (corsOpts.AllowAllOrigins)
        {
            // Development convenience — allow any origin
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
        else
        {
            policy.WithOrigins(corsOpts.AllowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        }
    });
});

// ── JWT Bearer authentication ──────────────────────────────────────────────
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var jwtOpts    = jwtSection.Get<JwtOptions>() ?? new JwtOptions();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = jwtOpts.Issuer,
            ValidAudience            = jwtOpts.Audience,
            IssuerSigningKey         = new SymmetricSecurityKey(
                                           Encoding.UTF8.GetBytes(jwtOpts.Key)),
        };
    });

// ── API versioning ─────────────────────────────────────────────────────────
builder.Services
    .AddApiVersioning(o =>
    {
        o.DefaultApiVersion              = new ApiVersion(1, 0);
        o.AssumeDefaultVersionWhenUnspecified = true;
        o.ReportApiVersions              = true;
    })
    .AddMvc();

// ── Health checks ──────────────────────────────────────────────────────────
builder.Services
    .AddHealthChecks()
    .AddSqlServer(connectionString, name: "sqlserver", tags: new[] { "ready" });

// ── Controllers ────────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler   = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
    });

// ── Swagger ────────────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Vacanture API", Version = "v1" });

    // XML doc comments
    var xmlPath = Path.Combine(AppContext.BaseDirectory, "dotnetapp.xml");
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);

    // Bearer security definition
    var securityScheme = new OpenApiSecurityScheme
    {
        Name        = "Authorization",
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
        Type        = SecuritySchemeType.Http,
        Scheme      = "bearer",
        BearerFormat = "JWT",
        In          = ParameterLocation.Header,
        Reference   = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id   = "Bearer",
        },
    };

    c.AddSecurityDefinition("Bearer", securityScheme);

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id   = "Bearer",
                },
            },
            Array.Empty<string>()
        },
    });
});

// ═══════════════════════════════════════════════════════════════════════════
var app = builder.Build();
var env = app.Environment;

// ── Production auto-migration ──────────────────────────────────────────────
if (env.IsProduction())
{
    using var scope = app.Services.CreateScope();
    var db     = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<ApplicationDbContext>>();
    try
    {
        await db.Database.MigrateAsync();
    }
    catch (Exception ex)
    {
        logger.LogCritical(ex, "Database migration failed on startup.");
        throw;
    }
}

// ── Pipeline (exact order) ─────────────────────────────────────────────────

// 1. Forwarded headers (must be first so HTTPS detection works)
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
});

// 2. HTTPS redirection (production only)
if (env.IsProduction())
    app.UseHttpsRedirection();

// 3. Swagger (development only)
if (env.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 4. CORS
app.UseCors("Spa");

// 5. Authentication
app.UseAuthentication();

// 6. Exception handling middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

// 7. Authorization
app.UseAuthorization();

// 8. Controllers
app.MapControllers();

// 9. Health checks
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = r => r.Tags.Contains("ready"),
});

app.Run();
