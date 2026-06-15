# Design Document

## Overview

The `dotnetapp` ASP.NET Core Web API is being upgraded from `net6.0` to `net10.0`, hardened against the security and correctness defects called out in the requirements, and reshaped to deploy cleanly to Azure free-tier services. The work is intentionally surgical: domain models, the SQL Server engine, the JWT-with-roles auth scheme, and the MVC controller style stay; what changes is the addition of DTOs, BCrypt password hashing, a global exception handler, strongly-typed configuration with startup validation, health checks, URL-versioned routes (`api/v1/...`), an EF Core migration history, an NUnit test project, a multi-stage `Dockerfile`, and two GitHub Actions workflows that deploy the API to App Service and the Angular SPA to Static Web Apps via OIDC federated credentials. No new business features.

## Architecture

```mermaid
flowchart TB
  subgraph Client
    SPA[Angular SPA<br/>Azure Static Web Apps]
  end

  subgraph API[ASP.NET Core 10 API on Azure App Service F1]
    direction TB
    FH[ForwardedHeaders + HTTPS Redirect]
    CORS[CORS Policy<br/>from Cors:AllowedOrigins]
    AUTH[JWT Bearer Authentication]
    EXM[Global Exception Middleware<br/>→ ProblemDetails]
    CTRL[Controllers<br/>api/v1/*]
    SVC[Services<br/>UserService · BookingService<br/>ResortService · ReviewService<br/>JwtTokenService · IPasswordHasher]
    DBC[ApplicationDbContext]
    HC[Health Checks<br/>/health/live · /health/ready]

    FH --> CORS --> AUTH --> EXM --> CTRL --> SVC --> DBC
    HC -. probes .-> DBC
  end

  subgraph Data[Azure SQL Database — Free Tier]
    SQL[(dotnetappdb)]
  end

  SPA -- HTTPS + Bearer JWT --> FH
  DBC --> SQL
```

The pipeline order matters: forwarded-headers first so HTTPS-redirect and CORS see the real scheme/origin; auth before the exception middleware so 401s skip the global handler; the exception middleware wraps everything that follows. Health-check endpoints are mapped outside the auth pipeline.

## Solution Structure

```
vacanture/
├── dotnetapp/                              # API project (net10.0)
│   ├── Controllers/
│   │   ├── UsersController.cs              # api/v1/users
│   │   ├── ResortsController.cs            # api/v1/resorts
│   │   ├── BookingsController.cs           # api/v1/bookings
│   │   └── ReviewsController.cs            # api/v1/reviews
│   ├── Services/
│   │   ├── UserService.cs
│   │   ├── BookingService.cs
│   │   ├── ResortService.cs
│   │   ├── ReviewService.cs
│   │   ├── JwtTokenService.cs              # NEW
│   │   └── IPasswordHasher.cs / BcryptPasswordHasher.cs   # NEW
│   ├── Models/                             # EF Core entities (existing)
│   ├── Dtos/                               # NEW request/response shapes
│   ├── Mapping/                            # NEW manual mappers
│   ├── Middleware/
│   │   └── ExceptionHandlingMiddleware.cs  # NEW
│   ├── Validation/
│   │   └── JwtOptionsValidator.cs          # NEW IValidateOptions<JwtOptions>
│   │   └── CorsOptionsValidator.cs         # NEW IValidateOptions<CorsOptions>
│   ├── Exceptions/
│   │   ├── ValidationException.cs          # NEW → 422
│   │   ├── ConflictException.cs            # NEW → 409
│   │   ├── NotFoundException.cs            # NEW → 404
│   │   └── ResortException.cs              # existing → 409
│   ├── Configuration/
│   │   ├── JwtOptions.cs                   # NEW
│   │   └── CorsOptions.cs                  # NEW
│   ├── Migrations/                         # NEW (EF Core)
│   ├── Data/ApplicationDbContext.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   ├── appsettings.Production.json         # NEW (placeholders)
│   ├── Program.cs
│   └── dotnetapp.csproj
├── dotnetapp.Tests/                        # NEW NUnit project
│   ├── Services/
│   │   ├── BookingServiceTests.cs
│   │   ├── UserServiceTests.cs
│   │   ├── ReviewServiceTests.cs
│   │   ├── JwtTokenServiceTests.cs
│   │   └── BcryptPasswordHasherTests.cs
│   ├── TestHelpers/
│   │   └── DbContextFactory.cs
│   └── dotnetapp.Tests.csproj
├── angularapp/                             # unchanged structure
│   └── src/environments/environment.prod.ts
├── Dockerfile                              # NEW (multi-stage)
├── .github/workflows/
│   ├── api-deploy.yml                      # NEW
│   └── frontend-deploy.yml                 # NEW
└── .kiro/specs/production-readiness/
```

## Components and Interfaces

### Password Hashing — `BCrypt.Net-Next`

`BCrypt.Net-Next` is chosen over ASP.NET Core's `IPasswordHasher<T>` for two reasons: it produces self-describing hashes (cost + salt + hash baked into one string, prefix `$2a$` / `$2b$`), so format-detection per Requirement 1.3 is trivial; and the API surface (`HashPassword` / `Verify`) is cleaner to discuss in an interview than the v2/v3 format-revision logic in the framework hasher.

```csharp
// dotnetapp/Services/IPasswordHasher.cs
public interface IPasswordHasher
{
    string Hash(string plaintext);
    bool Verify(string plaintext, string hash);
    bool LooksLikeHash(string value); // true iff value matches BCrypt prefix
}
```

Wired in `Program.cs` as `services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();` and consumed by `UserService.RegisterAsync` (hashes before insert) and the new login path (verifies, otherwise throws `ValidationException`).

**Migration path for existing plaintext rows.** Because there is no production deployment yet, no real users exist. For any pre-existing seed/test rows whose `Password` does not match BCrypt format, `UserService.LoginAsync` rejects with `ValidationException("Account requires password reset")` and logs at `Error`. Admin-driven password reset is **out of scope** for this spec — see § Out of Scope.

### JWT Issuer

```csharp
// dotnetapp/Services/JwtTokenService.cs
public sealed class JwtTokenService
{
    private readonly JwtOptions _opts;
    public JwtTokenService(IOptions<JwtOptions> opts) => _opts = opts.Value;

    public string Issue(User user)   // SYNCHRONOUS — no await, no Task<T>
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Email, user.Email!),
            new Claim(ClaimTypes.Role, user.UserRole!),
            new Claim(ClaimTypes.Name, user.UserName!),
        };
        var token = new JwtSecurityToken(
            issuer: _opts.Issuer, audience: _opts.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_opts.ExpiresMinutes),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

The legacy `Task<string> GenerateJwtTokenAsync` is removed (Requirement 1.7). No `await`, no `Task`.

### Configuration Model

```csharp
// dotnetapp/Configuration/JwtOptions.cs
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Key { get; init; } = "";
    public string Issuer { get; init; } = "";
    public string Audience { get; init; } = "";
    public int ExpiresMinutes { get; init; } = 60;
}

// dotnetapp/Configuration/CorsOptions.cs
public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public string[] AllowedOrigins { get; init; } = Array.Empty<string>();
}
```

Bound and validated at startup:

```csharp
builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(o => Encoding.UTF8.GetByteCount(o.Key) >= 32,
              "Jwt:Key must be at least 32 bytes when UTF-8 encoded")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer),   "Jwt:Issuer is required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Audience), "Jwt:Audience is required")
    .Validate(o => o.ExpiresMinutes is > 0 and <= 1440,    "Jwt:ExpiresMinutes must be 1..1440")
    .ValidateOnStart();

builder.Services
    .AddOptions<CorsOptions>()
    .Bind(builder.Configuration.GetSection(CorsOptions.SectionName))
    .Validate(o => o.AllowedOrigins.Length > 0 &&
                   o.AllowedOrigins.All(x => x != "*"),
              "Cors:AllowedOrigins must be non-empty and must not contain '*' in Production")
    .ValidateOnStart();
```

`ValidateOnStart` causes a fast, fatal failure with the named setting in the message (Requirement 1.5).

### DTOs and Mapping

Manual mapping is chosen over AutoMapper. Reason: zero hidden behavior, trivial to explain in an interview, no dependency, and the mapping surface here is small (4 entities × 2-3 shapes each).

| DTO                         | Direction | Notes                                                     |
| --------------------------- | --------- | --------------------------------------------------------- |
| `UserRegisterRequest`       | in        | Email, Password, UserName, MobileNumber, UserRole         |
| `LoginRequest`              | in        | Email, Password                                           |
| `LoginResponse`             | out       | Token, ExpiresAtUtc                                       |
| `UserResponse`              | out       | UserId, Email, UserName, MobileNumber, UserRole — **no `Password`** |
| `ResortCreateRequest`       | in        | ResortName, ResortImageUrl, ResortLocation, ResortAvailableStatus, Price, Capacity, Description |
| `ResortUpdateRequest`       | in        | same fields as create                                     |
| `ResortResponse`            | out       | adds ResortId; **no Bookings collection**                 |
| `BookingCreateRequest`      | in        | NoOfPersons, FromDate, ToDate, Address, ResortId — **no TotalPrice, no Status** |
| `BookingUpdateStatusRequest`| in        | Status only                                               |
| `BookingResponse`           | out       | BookingId, NoOfPersons, FromDate, ToDate, Status, TotalPrice, Address, UserId, ResortId, ResortName |
| `ReviewCreateRequest`       | in        | Subject, Body, Rating, UserId                             |
| `ReviewResponse`            | out       | ReviewId, Subject, Body, Rating, DateCreated, UserId, UserName |

`Mapping/Mappers.cs` exposes static extension methods such as `User.ToResponse()`, `BookingCreateRequest.ToEntity(long userId)`, `Booking.ToResponse()`. Controllers never return entity types directly.

### Validation

Two layers, by error type:

1. **Syntactic** (data annotations on DTOs: `[Required]`, `[EmailAddress]`, `[Range]`, `[StringLength]`). `[ApiController]` auto-rejects with HTTP 400 + a `ValidationProblemDetails` body listing each invalid field.
2. **Semantic** (rules that depend on other rows or computed values: date ordering, capacity, overlap, duplicate-name). Service-layer guard clauses throw typed exceptions. The global handler maps them to 422 / 409 / 404.

### Domain Exceptions

```csharp
// dotnetapp/Exceptions/*
public sealed class ValidationException : Exception { /* message + optional field name */ }
public sealed class ConflictException   : Exception { /* unique-constraint or state conflict */ }
public sealed class NotFoundException   : Exception { /* missing aggregate root */ }
public sealed class ResortException     : Exception { /* existing — kept for backward compat */ }
```

### Global Exception Middleware (Error Handling)

```csharp
// dotnetapp/Middleware/ExceptionHandlingMiddleware.cs
public async Task InvokeAsync(HttpContext ctx, RequestDelegate next)
{
    try { await next(ctx); }
    catch (Exception ex)
    {
        var (status, title) = ex switch
        {
            ValidationException => (StatusCodes.Status422UnprocessableEntity, "Validation failed"),
            ConflictException   => (StatusCodes.Status409Conflict,            "Conflict"),
            ResortException     => (StatusCodes.Status409Conflict,            "Conflict"),
            NotFoundException   => (StatusCodes.Status404NotFound,            "Resource not found"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            _                   => (StatusCodes.Status500InternalServerError, "Unexpected error"),
        };

        _logger.LogError(ex, "Request {Method} {Path} failed: {Status}",
                         ctx.Request.Method, ctx.Request.Path, status);

        var problem = new ProblemDetails
        {
            Status = status,
            Title  = title,
            Detail = status == 500 ? "An unexpected error occurred." : ex.Message,
            Instance = ctx.Request.Path,
        };
        if (_env.IsDevelopment())
            problem.Extensions["stack"] = ex.ToString();

        ctx.Response.StatusCode  = status;
        ctx.Response.ContentType = "application/problem+json";
        await ctx.Response.WriteAsJsonAsync(problem);
    }
}
```

In Production the `stack` extension is omitted (Requirement 5.2).

### Booking Service Rules

The service moves from "save then patch" (current code) to a single transaction over a `Serializable` snapshot, which is the simplest correct approach and avoids the extra moving parts of `RowVersion` concurrency tokens.

```csharp
// pseudocode for AddBookingAsync(BookingCreateRequest req, long userId)
public async Task<Booking> AddBookingAsync(BookingCreateRequest req, long userId)
{
    if (req.FromDate >= req.ToDate)
        throw new ValidationException("FromDate must be before ToDate");          // 3.1
    if (req.NoOfPersons < 1)
        throw new ValidationException("NoOfPersons must be >= 1");                // 3.2

    await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

    var resort = await _db.Resorts.FindAsync(req.ResortId)
                 ?? throw new NotFoundException("Resort not found");
    if (req.NoOfPersons > resort.Capacity)
        throw new ValidationException("NoOfPersons exceeds resort capacity");     // 3.2

    bool overlap = await _db.Bookings.AnyAsync(b =>
        b.ResortId == req.ResortId &&
        b.Status   != "Cancelled" &&
        b.FromDate <  req.ToDate  &&
        req.FromDate <  b.ToDate);                                                // [a,b)∩[c,d)≠∅
    if (overlap) throw new ConflictException("Booking dates overlap an existing booking"); // 3.3

    var nights      = (req.ToDate.Date - req.FromDate.Date).Days;
    var totalPrice  = (double)resort.Price! * req.NoOfPersons * nights;           // 3.4 (server-side)

    var booking = new Booking { /* fields from req */, UserId = userId,
                                Status = "Confirmed", TotalPrice = totalPrice };
    _db.Bookings.Add(booking);
    resort.Capacity -= req.NoOfPersons;                                           // 3.5
    await _db.SaveChangesAsync();
    await tx.CommitAsync();
    return booking;
}
```

`DeleteBookingAsync` and `UpdateBookingStatusAsync` use the same transactional shape: load booking + resort, mutate `Capacity` only when status transitions cross the active/cancelled boundary, save, commit. Capacity restoration on cancel/delete is the inverse of the decrement above (Requirements 3.6, 3.7). Reactivation when capacity is insufficient throws `ConflictException` (Requirement 3.9). The transaction guarantees `Capacity >= 0` at every committed state (Requirement 3.8).

### Routing & Versioning

Use the `Asp.Versioning.Mvc` package (the modern replacement for the deprecated `Microsoft.AspNetCore.Mvc.Versioning`). URL-segment style only — no header, no query-string versioning.

```csharp
builder.Services.AddApiVersioning(o =>
{
    o.DefaultApiVersion = new ApiVersion(1, 0);
    o.AssumeDefaultVersionWhenUnspecified = true;
    o.ReportApiVersions = true;
}).AddMvc();
```

Each controller gets `[Route("api/v{version:apiVersion}/[controller]")]` and `[ApiVersion("1.0")]`. The `[controller]` token resolves to the plural noun via class names: `UsersController`, `ResortsController`, `BookingsController`, `ReviewsController`.

### Health Checks

```csharp
builder.Services.AddHealthChecks()
    .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")!,
                  name: "sqlserver", tags: new[] { "ready" });

app.MapHealthChecks("/health/live",  new() { Predicate = _ => false });   // process-alive only
app.MapHealthChecks("/health/ready", new() { Predicate = r => r.Tags.Contains("ready") });
```

Packages: `Microsoft.Extensions.Diagnostics.HealthChecks` and `AspNetCore.HealthChecks.SqlServer`.

### CORS

```csharp
const string CorsPolicy = "Spa";
builder.Services.AddCors(o => o.AddPolicy(CorsPolicy, p =>
{
    var origins = builder.Configuration.GetSection(CorsOptions.SectionName)
                                       .Get<CorsOptions>()!.AllowedOrigins;
    p.WithOrigins(origins)
     .WithMethods("GET", "POST", "PUT", "DELETE")
     .AllowAnyHeader();
}));
// in pipeline:
app.UseCors(CorsPolicy);
```

The `CorsOptionsValidator` already rejects empty lists and `"*"` at startup, so a misconfigured Production never boots.

### Logging

Default `Microsoft.Extensions.Logging` only — App Service writes stdout/stderr to the log stream. No Serilog, no third-party sink. Every service and controller takes `ILogger<T>` via DI. Caught exceptions are logged with `_logger.LogError(ex, "Message {Param}", value)` — templated parameters, never string concatenation.

## Data Models

### Keys, Indexes, Required Fields

The primary-key strategy stays `long` with `[Key]` attributes. New constraints are declared in `OnModelCreating` rather than via attributes so they live in one place:

```csharp
protected override void OnModelCreating(ModelBuilder b)
{
    b.Entity<User>(e =>
    {
        e.Property(u => u.Email).IsRequired().HasMaxLength(256);
        e.HasIndex(u => u.Email).IsUnique();
        e.Property(u => u.Password).IsRequired();
        e.Property(u => u.UserName).IsRequired().HasMaxLength(128);
        e.Property(u => u.UserRole).IsRequired().HasMaxLength(32);
    });

    b.Entity<Resort>(e =>
    {
        e.Property(r => r.ResortName).IsRequired().HasMaxLength(256);
        e.HasIndex(r => r.ResortName).IsUnique();
        e.Property(r => r.Price).IsRequired();
        e.Property(r => r.Capacity).IsRequired();
    });

    b.Entity<Booking>(e =>
    {
        e.Property(x => x.FromDate).IsRequired();
        e.Property(x => x.ToDate).IsRequired();
        e.Property(x => x.NoOfPersons).IsRequired();
        e.Property(x => x.Status).IsRequired().HasMaxLength(32);
        e.HasIndex(x => new { x.ResortId, x.FromDate, x.ToDate });
    });

    b.Entity<Review>(e =>
    {
        e.Property(r => r.Subject).HasMaxLength(256);
        e.Property(r => r.Rating).IsRequired();
    });
}
```

### Migrations

A single committed initial migration `0001_Initial` produced via `dotnet ef migrations add Initial -p dotnetapp`. Production startup runs `db.Database.Migrate()` inside a `try/catch` that logs `Critical` on failure and exits before listening on the port (Requirement 8.4).

### Booking Concurrency

Approach: **explicit `Database.BeginTransactionAsync(IsolationLevel.Serializable)` around the read-then-write sequence** in every booking mutation. No `[Timestamp] RowVersion`. Rationale: serializable in SQL Server gives correct overlap detection and capacity arithmetic with one tool, and is easy to explain in an interview ("the Add path takes a snapshot of the resort's bookings, which is enough"). Throughput at F1 / free SQL tier is dominated by cold-start latency, not lock contention.

## Error Handling

Error handling has two surfaces: model-level (handled automatically by `[ApiController]`) and exception-based (handled by the global middleware described under Components and Interfaces).

| Failure type                          | Where it originates                              | HTTP status | Response body                  |
| ------------------------------------- | ------------------------------------------------ | ----------- | ------------------------------ |
| Missing/typed-wrong field on DTO      | `[ApiController]` model binding + DataAnnotations| 400         | `ValidationProblemDetails`     |
| Missing or invalid bearer token       | JWT middleware                                   | 401         | empty                          |
| Authenticated but wrong role          | `[Authorize(Roles=...)]`                         | 403         | empty                          |
| `NotFoundException`                   | service guard clause                             | 404         | `ProblemDetails`               |
| `ConflictException` / `ResortException` | service (duplicate, overlap, state conflict)   | 409         | `ProblemDetails`               |
| `ValidationException`                 | service guard clause (date order, capacity)      | 422         | `ProblemDetails`               |
| Any other unhandled exception         | global middleware fallback                       | 500         | `ProblemDetails` (no detail in Production) |

Production responses never include stack traces or inner-exception messages; Development responses include a `stack` extension on the `ProblemDetails` envelope. Every caught exception is logged at `Error` with the original exception passed as the first argument to `ILogger.LogError` (Requirement 5.3).

## API Contract Changes

| Old route                          | Old method | New route                                    | New method | Success status |
| ---------------------------------- | ---------- | -------------------------------------------- | ---------- | -------------- |
| `POST /api/register`               | POST       | `POST /api/v1/users/register`                | POST       | 201 Created    |
| `POST /api/login`                  | POST       | `POST /api/v1/users/login`                   | POST       | 200 OK         |
| `GET  /api/{userId}`               | GET        | `GET  /api/v1/users/{userId:long}`           | GET        | 200 OK         |
| `GET  /api/Resort`                 | GET        | `GET  /api/v1/resorts`                       | GET        | 200 OK         |
| `GET  /api/Resort/{id}`            | GET        | `GET  /api/v1/resorts/{id:long}`             | GET        | 200 OK         |
| `POST /api/Resort`                 | POST       | `POST /api/v1/resorts`                       | POST       | 201 Created    |
| `PUT  /api/Resort/{id}`            | PUT        | `PUT  /api/v1/resorts/{id:long}`             | PUT        | 204 No Content |
| `DELETE /api/Resort/{id}`          | DELETE     | `DELETE /api/v1/resorts/{id:long}`           | DELETE     | 204 No Content |
| `GET  /api/booking`                | GET        | `GET  /api/v1/bookings`                      | GET        | 200 OK         |
| `GET  /api/booking/{bookingId}`    | GET        | `GET  /api/v1/bookings/{bookingId:long}`     | GET        | 200 OK         |
| `GET  /api/user/{UserId}` (bookings) | GET      | `GET  /api/v1/users/{userId:long}/bookings`  | GET        | 200 OK         |
| `POST /api/booking`                | POST       | `POST /api/v1/bookings`                      | POST       | 201 Created    |
| `PUT  /api/booking/{bookingId}`    | PUT        | `PUT  /api/v1/bookings/{bookingId:long}/status` | PUT     | 204 No Content |
| `DELETE /api/booking/{bookingId}`  | DELETE     | `DELETE /api/v1/bookings/{bookingId:long}`   | DELETE     | 204 No Content |
| `GET  /api/Review`                 | GET        | `GET  /api/v1/reviews`                       | GET        | 200 OK         |
| `POST /api/Review`                 | POST       | `POST /api/v1/reviews`                       | POST       | 201 Created    |
| `GET  /api/Review/user/{userId}`   | GET        | `GET  /api/v1/users/{userId:long}/reviews`   | GET        | 200 OK         |

| Outcome                              | Status |
| ------------------------------------ | ------ |
| Resource created                     | 201    |
| Successful query                     | 200    |
| Successful update / delete           | 204    |
| Model-level validation failure       | 400    |
| Missing / invalid token              | 401    |
| Authenticated but wrong role         | 403    |
| Resource not found                   | 404    |
| Duplicate unique resource / conflict | 409    |
| Semantic validation failure          | 422    |
| Unhandled error                      | 500    |

## Configuration

### `appsettings.json` (committed)

```json
{
  "Logging": {
    "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": { "DefaultConnection": "" },
  "Jwt": {
    "Key": "",
    "Issuer": "vacanture-api",
    "Audience": "vacanture-spa",
    "ExpiresMinutes": 60
  },
  "Cors": { "AllowedOrigins": [] }
}
```

The repository contains **no real signing key and no real connection string**. `appsettings.Development.json` may carry a developer-local connection string and a long random `Jwt:Key` for local runs; both files are never committed with secrets that touch production.

### `appsettings.Production.json` (committed, all placeholders)

```json
{
  "ConnectionStrings": { "DefaultConnection": "OVERRIDE_VIA_ENV" },
  "Jwt": {
    "Key": "OVERRIDE_VIA_ENV",
    "Issuer": "vacanture-api",
    "Audience": "vacanture-spa",
    "ExpiresMinutes": 60
  },
  "Cors": { "AllowedOrigins": [ "OVERRIDE_VIA_ENV" ] }
}
```

### App Service application-settings → config-key mapping

| Environment variable (App Service)        | Configuration key                          |
| ----------------------------------------- | ------------------------------------------ |
| `ConnectionStrings__DefaultConnection`    | `ConnectionStrings:DefaultConnection`      |
| `Jwt__Key`                                | `Jwt:Key`                                  |
| `Jwt__Issuer`                             | `Jwt:Issuer`                               |
| `Jwt__Audience`                           | `Jwt:Audience`                             |
| `Jwt__ExpiresMinutes`                     | `Jwt:ExpiresMinutes`                       |
| `Cors__AllowedOrigins__0`                 | `Cors:AllowedOrigins[0]`                   |
| `ASPNETCORE_ENVIRONMENT`                  | environment selector → `Production`        |

## Security Model

- **JWT lifetime:** reduced from 7 days (current code: `expires: DateTime.Now.AddDays(7)`) to **60 minutes** by default, controlled by `Jwt:ExpiresMinutes`. Refresh tokens are out of scope, so the SPA simply prompts re-login on 401.
- **Signing key length:** validated `>= 32 bytes` at startup; the literal `"ThisisMySecretKeyForMyApplication"` is removed from every committed file.
- **HTTPS:** `app.UseHttpsRedirection()` is conditionalized on `app.Environment.IsProduction()` so the SDK runner and Kestrel-on-localhost don't try to bounce dev traffic to https.
- **Forwarded headers:** `app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, KnownNetworks = { }, KnownProxies = { } });` is the **first** middleware in the pipeline so the rest of the app sees the real scheme and client IP behind App Service's reverse proxy.
- **Authorization:** existing role checks (`[Authorize(Roles = "Admin")]`, etc.) are preserved verbatim on the new controller methods.
- **Password storage:** BCrypt only (work factor default = 11). Plaintext rows are rejected at login.

## Testing Strategy

Property-based testing is appropriate here for the slice of behavior that is pure logic with universal rules: hash round-trip, JWT round-trip, the booking domain rules. The rest of the requirements (HTTP status mapping, CORS, health endpoints, Swagger metadata, deployment, dependency hygiene) are integration or smoke concerns and are covered with example-based tests.

**Library:** `FsCheck.NUnit` — works inside the existing NUnit test project, idiomatic in .NET, no extra runner.

**Test class layout** (one file per fixture):

| Fixture                          | Coverage                                                               |
| -------------------------------- | ---------------------------------------------------------------------- |
| `BcryptPasswordHasherTests`      | Property: hash round-trip, mismatch rejection, format detection        |
| `JwtTokenServiceTests`           | Property: claims round-trip; example: short-key validation throws      |
| `BookingServiceTests`            | Properties P4–P8; examples for 3.9 reactivation                        |
| `UserServiceTests`               | Examples: register persists hash, login rejects plaintext-format rows  |
| `ResortServiceTests`             | Examples: duplicate-name 409, update success, delete cascade           |
| `ReviewServiceTests`             | Examples: AddReviewAsync persists (no missing await regression)        |

**Named test methods covering Requirement 7 acceptance criteria:**

| Requirement | Test method                                                               |
| ----------- | ------------------------------------------------------------------------- |
| 7.2         | `BcryptPasswordHasherTests.Hash_then_Verify_round_trips_for_any_password` |
| 7.3 (decrement)  | `BookingServiceTests.AddBooking_decrements_capacity_by_NoOfPersons`  |
| 7.3 (delete)     | `BookingServiceTests.DeleteBooking_restores_capacity_when_active`    |
| 7.3 (cancel)     | `BookingServiceTests.CancelBooking_restores_capacity`                |
| 7.4 (date order) | `BookingServiceTests.AddBooking_rejects_FromDate_ge_ToDate`          |
| 7.4 (overlap)    | `BookingServiceTests.AddBooking_rejects_overlapping_range`           |
| 7.4 (capacity)   | `BookingServiceTests.AddBooking_rejects_NoOfPersons_above_capacity`  |
| 7.5         | `BookingServiceTests.AddBooking_ignores_client_supplied_TotalPrice`       |
| 7.6         | `JwtTokenServiceTests.Issue_then_Validate_round_trips_user_claims`        |

**Configuration:** every property test runs at minimum 100 iterations (`[Property(MaxTest = 100)]`). Each property test carries a comment of the form `// Feature: production-readiness, Property N: <text>` linking back to the property below.

## Correctness Properties

*A property is a characteristic or behavior that should hold true across all valid executions of a system — essentially, a formal statement about what the system should do. Properties serve as the bridge between human-readable specifications and machine-verifiable correctness guarantees.*

### Property 1: Password hash round-trip

*For any* non-empty plaintext password `p`, `Verify(p, Hash(p))` returns `true` and for any distinct password `p' ≠ p`, `Verify(p', Hash(p))` returns `false`.

**Validates: Requirements 1.1, 1.2**

### Property 2: JWT signing key length validation

*For any* string whose UTF-8 byte length is less than 32, binding it to `JwtOptions.Key` and starting the validated options pipeline causes startup to fail with an error message naming `Jwt:Key`.

**Validates: Requirements 1.5**

### Property 3: JWT claims round-trip

*For any* valid `User` with non-null `UserId`, `Email`, `UserRole`, and `UserName`, the token produced by `JwtTokenService.Issue(user)` validates against the same `Jwt:Key`, `Jwt:Issuer`, and `Jwt:Audience`, and the resulting `ClaimsPrincipal` carries `NameIdentifier`, `Email`, `Role`, and `Name` claims whose values equal the corresponding fields of `user`.

**Validates: Requirements 1.8**

### Property 4: Invalid date range rejected

*For any* `BookingCreateRequest` whose `FromDate >= ToDate`, `BookingService.AddBookingAsync` throws `ValidationException` and the row count of `Bookings` is unchanged.

**Validates: Requirements 3.1**

### Property 5: Out-of-range person count rejected

*For any* resort with capacity `C >= 1` and any integer `N` with `N < 1` or `N > C`, a `BookingCreateRequest` with `NoOfPersons = N` against that resort causes `BookingService.AddBookingAsync` to throw and leaves both `Bookings` row count and `Resort.Capacity` unchanged.

**Validates: Requirements 3.2**

### Property 6: Overlapping bookings rejected

*For any* resort `R` with an existing non-cancelled booking covering `[a, b)`, and *for any* candidate range `[c, d)` such that `[a, b) ∩ [c, d) ≠ ∅`, a second `AddBookingAsync` on `R` with range `[c, d)` throws `ConflictException` and leaves the database unchanged.

**Validates: Requirements 3.3**

### Property 7: Server-side `TotalPrice` formula

*For any* successful booking with resort price `P`, persons `N`, and date range `[from, to)`, the persisted `Booking.TotalPrice` equals `P × N × (to.Date - from.Date).Days` regardless of any `TotalPrice` value supplied in the request body.

**Validates: Requirements 3.4**

### Property 8: Capacity conservation across booking lifecycle

*For any* resort `R` with starting capacity `C0`, *for any* sequence of valid booking operations (add, delete, cancel, reactivate) applied to bookings on `R`, after each committed operation:
1. `R.Capacity >= 0`, and
2. `R.Capacity = C0 - Σ NoOfPersons` over all currently active (non-cancelled, non-deleted) bookings on `R`.

**Validates: Requirements 3.5, 3.6, 3.7, 3.8**

## Deployment Design

### Azure resource topology

| Resource                | Purpose                              | SKU / tier                        |
| ----------------------- | ------------------------------------ | --------------------------------- |
| Resource Group          | Container for everything             | (logical only)                    |
| App Service Plan        | API compute                          | F1 (Free, Linux)                  |
| App Service             | API host                             | runs `mcr.microsoft.com/dotnet/aspnet:10.0` |
| Static Web App          | Angular SPA host + global CDN        | Free                              |
| Logical SQL Server      | Container for the database           | (no SKU, billed per database)     |
| Azure SQL Database      | Persistence                          | Free tier (serverless, auto-pause)|

One resource group, one region (e.g. `eastus`), no Application Insights, no Key Vault — secrets live in App Service application settings.

### GitHub Actions — workflow shape

`.github/workflows/api-deploy.yml` (pseudocode):

```yaml
name: api-deploy
on: { push: { branches: [main], paths: ['dotnetapp/**', 'dotnetapp.Tests/**', '.github/workflows/api-deploy.yml'] } }
permissions: { id-token: write, contents: read }
jobs:
  build-test-deploy:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: '10.0.x' }
      - run: dotnet restore dotnetapp/dotnetapp.csproj
      - run: dotnet build   dotnetapp/dotnetapp.csproj -c Release --no-restore
      - run: dotnet test    dotnetapp.Tests/dotnetapp.Tests.csproj -c Release --no-build
      - run: dotnet publish dotnetapp/dotnetapp.csproj -c Release -o publish
      - uses: azure/login@v2
        with:
          client-id:       ${{ secrets.AZURE_CLIENT_ID }}
          tenant-id:       ${{ secrets.AZURE_TENANT_ID }}
          subscription-id: ${{ secrets.AZURE_SUBSCRIPTION_ID }}
      - uses: azure/webapps-deploy@v3
        with:
          app-name: vacanture-api
          package:  publish
```

`.github/workflows/frontend-deploy.yml` (pseudocode):

```yaml
name: frontend-deploy
on: { push: { branches: [main], paths: ['angularapp/**', '.github/workflows/frontend-deploy.yml'] } }
permissions: { id-token: write, contents: read }
jobs:
  build-deploy:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-node@v4
        with: { node-version: '20' }
      - run: npm ci          --prefix angularapp
      - run: npm run build   --prefix angularapp -- --configuration production
      - uses: Azure/static-web-apps-deploy@v1
        with:
          azure_static_web_apps_api_token: ${{ secrets.SWA_DEPLOYMENT_TOKEN }}
          app_location: 'angularapp/dist/angularapp'
          skip_app_build: true
```

**Auth model.** The API workflow uses **OIDC federated credentials** so the repo holds no long-lived service-principal secret. One-time manual setup steps (documented in the repo `README.md`):
1. Create an Azure AD app registration.
2. Add a federated credential bound to `repo:owner/vacanture:ref:refs/heads/main`.
3. Assign the Contributor role on the API's resource group.
4. Save `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` as GitHub secrets.

The Static Web Apps workflow uses the SWA deployment token (a single repo secret) because OIDC for SWA is more involved than the value adds at this scale.

### Migration application at startup

```csharp
if (app.Environment.IsProduction())
{
    using var scope = app.Services.CreateScope();
    var db  = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try { db.Database.Migrate(); }
    catch (Exception ex)
    {
        log.LogCritical(ex, "Database migration failed; aborting startup");
        throw;
    }
}
```

`throw` re-raises so App Service marks the slot unhealthy and the bad build is visible in the deployment center.

## Risks and Trade-offs

- **Plaintext password migration.** No production users exist today, so the spec rejects plaintext-format rows at login and logs `Error`. An admin-driven password reset flow is deferred — acceptable because the project is interview-only.
- **F1 cold start.** The Free App Service plan idles after 20 minutes; the first request after idle pays a multi-second JIT + EF Core startup cost. Documented and accepted; an interviewer pinging the URL twice will see normal latency on the second request.
- **Azure SQL free tier auto-pause.** The serverless free SKU auto-pauses after inactivity and resumes on first connection (~30 seconds). Documented and accepted. The readiness probe surfaces this as 503 until the database is up.
- **Single JWT signing key.** No rotation strategy. Adding a rollover would require key-id (`kid`) handling and a small key store. Out of scope.
- **No Redis / no distributed cache.** In-memory health-check state and DI scope are fine at one-instance F1 scale.
- **Serializable isolation under contention.** At demo scale this is invisible. If traffic ever exceeded a few requests per second on overlapping resorts, the design would benefit from a `RowVersion` token on `Resort.Capacity` and optimistic concurrency. Documented but not implemented.

## Out of Scope

The following are explicitly **not** addressed by this spec:

- Refresh tokens / sliding sessions
- Password reset / forgot-password flow
- Email verification on registration
- Rate limiting / IP throttling
- Distributed tracing / OpenTelemetry / Application Insights
- Custom domain names + managed TLS certificates
- Payment integration
- Multi-tenancy / per-tenant data isolation
- Background jobs / scheduled tasks
- Soft-delete or audit history
