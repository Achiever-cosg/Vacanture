# Implementation Plan: Production Readiness

## Overview

Convert the feature design into a series of prompts for a code-generation LLM that will implement each step with incremental progress. Each prompt builds on the previous prompts and ends with wiring things together. There is no hanging or orphaned code that isn't integrated into a previous step. Focus is exclusively on tasks that involve writing, modifying, or testing code.

The work is sequenced so the build stays green at every wave: framework upgrade first, then independent leaf files (configuration, exceptions, DTOs, model config) in parallel, then components that depend on them (middleware, mappers, JWT service, migration), then service refactors, then controllers, then `Program.cs` wiring plus deployment artifacts. The full test suite is the trailing phase per the project's test-last preference.

## Tasks

- [x] 1. Upgrade target framework and refresh dependencies
  - [x] 1.1 Update `dotnetapp/dotnetapp.csproj` to net10.0 with refreshed package versions
    - Set `<TargetFramework>net10.0</TargetFramework>`
    - Bump `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.EntityFrameworkCore.Tools`, `Microsoft.EntityFrameworkCore.InMemory`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Swashbuckle.AspNetCore` to versions compatible with net10.0
    - Add `BCrypt.Net-Next`, `Asp.Versioning.Mvc`, `Microsoft.Extensions.Diagnostics.HealthChecks`, `AspNetCore.HealthChecks.SqlServer`
    - Confirm `dotnet build dotnetapp/dotnetapp.csproj -c Release` succeeds with zero errors
    - _Requirements: 6.1, 6.2, 6.4, 6.5, 6.6_

- [x] 2. Add strongly-typed configuration with options validation
  - [x] 2.1 Add `JwtOptions` configuration class
    - Create `dotnetapp/Configuration/JwtOptions.cs` with `Key`, `Issuer`, `Audience`, `ExpiresMinutes` and a `SectionName = "Jwt"` constant
    - _Requirements: 1.4, 1.5, 8.2_
  - [x] 2.2 Add `CorsOptions` configuration class
    - Create `dotnetapp/Configuration/CorsOptions.cs` with `AllowedOrigins` and a `SectionName = "Cors"` constant
    - _Requirements: 5.6, 5.7, 8.2_

- [x] 3. Add password hashing abstraction (BCrypt)
  - [x] 3.1 Add `IPasswordHasher` interface and `BcryptPasswordHasher` implementation
    - Create `dotnetapp/Services/IPasswordHasher.cs` exposing `Hash(string)`, `Verify(string, string)`, `LooksLikeHash(string)`
    - Create `dotnetapp/Services/BcryptPasswordHasher.cs` using `BCrypt.Net-Next`
    - `LooksLikeHash` returns true only for `$2a$` / `$2b$` / `$2y$` prefixed strings of valid length
    - _Requirements: 1.1, 1.2, 1.3_

- [x] 4. Add synchronous `JwtTokenService`
  - [x] 4.1 Implement `JwtTokenService.Issue(User)`
    - Create `dotnetapp/Services/JwtTokenService.cs` taking `IOptions<JwtOptions>`
    - Synchronous signature `string Issue(User user)` — no `async`, no `Task`
    - Emit `NameIdentifier`, `Email`, `Role`, `Name` claims; `expires = DateTime.UtcNow.AddMinutes(_opts.ExpiresMinutes)`
    - _Requirements: 1.7, 1.8_

- [x] 5. Add domain exceptions
  - [x] 5.1 Add `ValidationException`
    - Create `dotnetapp/Exceptions/ValidationException.cs` (sealed, derives from `Exception`)
    - Optional field-name property on the exception for richer middleware mapping
    - _Requirements: 4.6, 5.1_
  - [x] 5.2 Add `ConflictException`
    - Create `dotnetapp/Exceptions/ConflictException.cs` (sealed, derives from `Exception`)
    - _Requirements: 4.5, 5.1_
  - [x] 5.3 Add `NotFoundException`
    - Create `dotnetapp/Exceptions/NotFoundException.cs` (sealed, derives from `Exception`)
    - _Requirements: 5.1_

- [x] 6. Add global exception-handling middleware
  - [x] 6.1 Implement `ExceptionHandlingMiddleware`
    - Create `dotnetapp/Middleware/ExceptionHandlingMiddleware.cs` invoked via `app.UseMiddleware<ExceptionHandlingMiddleware>()`
    - Map `ValidationException` → 422, `ConflictException` and existing `ResortException` → 409, `NotFoundException` → 404, `UnauthorizedAccessException` → 401, fallback → 500
    - Emit RFC 7807 `ProblemDetails` (`application/problem+json`); include a `stack` extension only when IHostEnvironment.IsDevelopment()`
    - Inject `ILogger<ExceptionHandlingMiddleware>` and call `LogError(ex, ...)` on every caught exception with the originating exception as the first argument
    - _Requirements: 4.5, 4.6, 4.7, 5.1, 5.2, 5.3_

- [x] 7. Add request/response DTOs
  - [x] 7.1 Add User DTOs
    - Create `dotnetapp/Dtos/UserRegisterRequest.cs`, `LoginRequest.cs`, `LoginResponse.cs`, `UserResponse.cs`
    - Apply DataAnnotations: `[Required]`, `[EmailAddress]`, `[StringLength]` as appropriate
    - `UserResponse` MUST NOT contain `Password`
    - _Requirements: 4.1, 4.2_
  - [x] 7.2 Add Resort DTOs
    - Create `dotnetapp/Dtos/ResortCreateRequest.cs`, `ResortUpdateRequest.cs`, `ResortResponse.cs`
    - `ResortResponse` MUST NOT contain a `Bookings` navigation collection
    - _Requirements: 4.1, 4.2_
  - [x] 7.3 Add Booking DTOs
    - Create `dotnetapp/Dtos/BookingCreateRequest.cs`, `BookingUpdateStatusRequest.cs`, `BookingResponse.cs`
    - `BookingCreateRequest` MUST NOT include `TotalPrice` or `Status` fields
    - `BookingResponse` exposes `BookingId, NoOfPersons, FromDate, ToDate, Status, TotalPrice, Address, UserId, ResortId, ResortName`
    - _Requirements: 3.4, 4.1, 4.2_
  - [x] 7.4 Add Review DTOs
    - Create `dotnetapp/Dtos/ReviewCreateRequest.cs`, `ReviewResponse.cs`
    - _Requirements: 4.1, 4.2_

- [x] 8. Add manual mapping helpers
  - [x] 8.1 Implement `Mapping/Mappers.cs`
    - Static extension methods: `User.ToResponse()`, `UserRegisterRequest.ToEntity()`, `Resort.ToResponse()`, `ResortCreateRequest.ToEntity()`, `ResortUpdateRequest.ApplyTo(Resort)`, `Booking.ToResponse()`, `BookingCreateRequest.ToEntity(long userId)`, `Review.ToResponse()`, `ReviewCreateRequest.ToEntity()`
    - No third-party mapper library — manual mapping only
    - _Requirements: 4.1, 4.2_

- [x] 9. Refactor `UserService`
  - [x] 9.1 Hash on register, verify on login, reject plaintext-format rows, issue JWT synchronously
    - Inject `IPasswordHasher`, `JwtTokenService`, and `ILogger<UserService>`
    - `RegisterAsync`: hash via `IPasswordHasher.Hash` before insert; throw `ConflictException` on duplicate email
    - `LoginAsync`: if `LooksLikeHash(stored)` is false, throw `ValidationException("Account requires password reset")` and `LogError`; otherwise verify and on success call `JwtTokenService.Issue(user)` (synchronous)
    - Remove the legacy `Task<string> GenerateJwtTokenAsync` method entirely
    - _Requirements: 1.1, 1.2, 1.3, 1.7, 4.5_

- [x] 10. Refactor `BookingService`
  - [x] 10.1 Transactional capacity, date/overlap rules, server-side `TotalPrice`, restoration on delete and cancel
    - Wrap every mutation in `Database.BeginTransactionAsync(IsolationLevel.Serializable)` then `Commit`
    - `AddBookingAsync(BookingCreateRequest, long userId)`: validate `FromDate < ToDate` and `1 <= NoOfPersons <= Resort.Capacity`; reject overlap on same `ResortId` against any non-`Cancelled` booking using `b.FromDate < req.ToDate && req.FromDate < b.ToDate`
    - Compute `TotalPrice = Resort.Price × NoOfPersons × (ToDate.Date - FromDate.Date).Days` server-side; ignore any client-supplied value
    - Decrement `Resort.Capacity` on add; restore on `DeleteBookingAsync` (when the booking is not already Cancelled) and on `UpdateBookingStatusAsync` when status transitions to `Cancelled`
    - On reactivation (Cancelled → active) throw `ConflictException` if current capacity is insufficient
    - Throw `NotFoundException` for missing booking or resort
    - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 3.7, 3.8, 3.9_

- [x] 11. Fix `ReviewService`
  - [x] 11.1 Await every `SaveChangesAsync`; remove every `NotImplementedException`
    - Audit every method in `Services/ReviewService.cs` and ensure each call to `_db.SaveChangesAsync()` is awaited
    - Remove or replace any method body that throws `NotImplementedException`
    - Throw `NotFoundException` when a referenced user or review is missing
    - _Requirements: 2.1, 2.2_

- [x] 12. Refresh `ResortService` for the new exception/DTO contract
  - [x] 12.1 Use `NotFoundException`/`ConflictException` and accept DTO inputs
    - Throw `NotFoundException` on missing resort lookup; throw `ConflictException` on duplicate `ResortName`
    - Accept `ResortCreateRequest` / `ResortUpdateRequest` where applicable; preserve cascade-delete behavior on resort delete
    - Inject and use `ILogger<ResortService>`
    - _Requirements: 4.5, 5.1_

- [x] 13. Update `ApplicationDbContext` model configuration
  - [x] 13.1 Required fields, unique indexes, indexed columns; declare `User.UserId` as `long`
    - Change `User.UserId` to `long` and update every related `UserId` foreign-key property to `long` so route binding and entity persistence agree
    - In `OnModelCreating`: `User.Email` required, max 256, unique index; `User.UserName` required, max 128; `User.UserRole` required, max 32; `User.Password` required
    - `Resort.ResortName` required, max 256, unique index; `Resort.Price` and `Resort.Capacity` required
    - `Booking.FromDate`, `ToDate`, `NoOfPersons`, `Status` (max 32) required; index `(ResortId, FromDate, ToDate)`
    - `Review.Rating` required; `Review.Subject` max 256
    - _Requirements: 2.5, 4.5_

- [x] 14. Generate initial EF Core migration
  - [x] 14.1 Create `0001_Initial` migration capturing the configured schema
    - Run `dotnet ef migrations add Initial -p dotnetapp` and commit the resulting `dotnetapp/Migrations/` folder
    - Verify the generated migration creates `Users`, `Resorts`, `Bookings`, `Reviews` tables with the constraints from task 13.1
    - _Requirements: 8.3_

- [x] 15. Replace controllers with versioned routes and DTO contracts
  - [x] 15.1 `UsersController` under `api/v1/users`
    - `[ApiVersion("1.0")]` + `[Route("api/v{version:apiVersion}/[controller]")]`
    - `POST register` → 201, `POST login` → 200, `GET {userId:long}` → 200, `GET {userId:long}/bookings` → 200, `GET {userId:long}/reviews` → 200
    - Accept and return DTOs only; never serialize `User.Password`
    - Add `[ProducesResponseType]` for every documented status (200, 201, 400, 401, 403, 404, 409, 422, 500)
    - _Requirements: 2.3, 2.4, 2.5, 2.6, 2.7, 4.1, 4.3, 4.4, 4.8, 5.8_
  - [x] 15.2 `ResortsController` under `api/v1/resorts`
    - `GET` list → 200, `GET {id:long}` → 200, `POST` → 201 with `Location` header to canonical GET, `PUT {id:long}` → 204, `DELETE {id:long}` → 204
    - Apply `[Authorize(Roles = "Admin")]` on write actions to preserve existing role gates
    - Add `[ProducesResponseType]` coverage including 409 (duplicate name) and 422 (semantic validation)
    - _Requirements: 2.6, 2.7, 4.1, 4.3, 4.4, 4.5, 4.8, 5.8_
  - [x] 15.3 `BookingsController` under `api/v1/bookings`
    - `GET` list → 200, `GET {bookingId:long}` → 200, `POST` → 201 with `Location` header, `PUT {bookingId:long}/status` → 204, `DELETE {bookingId:long}` → 204
    - User-scoped `GET .../bookings` lives on `UsersController`; this controller is the canonical resource
    - Add `[ProducesResponseType]` coverage including 409 (overlap) and 422 (date order, capacity)
    - _Requirements: 2.4, 2.6, 2.7, 4.1, 4.3, 4.4, 4.6, 4.8, 5.8_
  - [x] 15.4 `ReviewsController` under `api/v1/reviews`
    - `GET` list → 200, `POST` → 201 with `Location` header
    - User-scoped `GET .../reviews` lives on `UsersController`; this controller is the canonical resource
    - Add `[ProducesResponseType]` coverage including 404 and 422
    - _Requirements: 2.6, 2.7, 4.1, 4.3, 4.8, 5.8_

- [x] 16. Wire `Program.cs` end-to-end
  - [x] 16.1 Compose pipeline and DI registrations in `dotnetapp/Program.cs`
    - DI: `AddSingleton<IPasswordHasher, BcryptPasswordHasher>`, `AddSingleton<JwtTokenService>`, register every refactored service
    - Bind `JwtOptions` and `CorsOptions` with `.Validate(...)` and `.ValidateOnStart()`; key length validator must check UTF-8 byte count `>= 32`; CORS validator must reject empty list and `"*"`
    - Pipeline order: `UseForwardedHeaders` first → `if (env.IsProduction()) UseHttpsRedirection()` → `UseCors("Spa")` → `UseAuthentication` → `UseMiddleware<ExceptionHandlingMiddleware>` → `UseAuthorization` → `MapControllers`
    - JWT bearer configured from `JwtOptions`; `AddApiVersioning(...).AddMvc()` with default version 1.0 URL-segment style
    - `AddHealthChecks().AddSqlServer(connectionString, name: "sqlserver", tags: new[] { "ready" })`; `MapHealthChecks("/health/live", new() { Predicate = _ => false })` and `MapHealthChecks("/health/ready", new() { Predicate = r => r.Tags.Contains("ready") })`
    - In `Production`: scope-resolve `ApplicationDbContext` and call `Database.Migrate()` inside `try/catch` that `LogCritical`s and rethrows on failure
    - Configure `SwaggerGen` to read the XML doc file generated in task 18.1
    - _Requirements: 1.5, 2.6, 5.4, 5.5, 5.6, 5.7, 5.8, 8.2, 8.4, 8.5, 8.6, 8.7_

- [x] 17. Add `appsettings.Production.json` with placeholders
  - [x] 17.1 Commit `dotnetapp/appsettings.Production.json` with `OVERRIDE_VIA_ENV` placeholders
    - Placeholders for `ConnectionStrings:DefaultConnection`, `Jwt:Key`, `Cors:AllowedOrigins[0]`
    - Concrete values for `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiresMinutes`
    - Audit `appsettings.json` and `appsettings.Development.json` to confirm the literal `"ThisisMySecretKeyForMyApplication"` is removed and `<Connection - string>` is removed
    - _Requirements: 1.4, 1.6, 8.1, 8.2, 8.7_

- [x] 18. Enable XML documentation generation
  - [x] 18.1 Turn on XML doc generation in `dotnetapp.csproj`
    - Add `<GenerateDocumentationFile>true</GenerateDocumentationFile>` and `<NoWarn>$(NoWarn);1591</NoWarn>` to the project file
    - The Swagger wire-up in task 16.1 will call `IncludeXmlComments` against the produced `dotnetapp.xml`
    - _Requirements: 4.9_

- [x] 19. Add multi-stage Dockerfile
  - [x] 19.1 Add `Dockerfile` at repository root
    - Stage 1 (`mcr.microsoft.com/dotnet/sdk:10.0`): copy `dotnetapp.csproj`, `dotnet restore`, copy source, `dotnet publish -c Release -o /publish`
    - Stage 2 (`mcr.microsoft.com/dotnet/aspnet:10.0`): copy `/publish`, expose 8080, `ENTRYPOINT ["dotnet", "dotnetapp.dll"]`
    - _Requirements: 8.11_

- [x] 20. Add API deploy GitHub Actions workflow
  - [x] 20.1 Add `.github/workflows/api-deploy.yml`
    - Trigger: `push` to `main` with paths filter on `dotnetapp/**`, `dotnetapp.Tests/**`, `.github/workflows/api-deploy.yml`
    - `permissions: { id-token: write, contents: read }` for OIDC federated credentials
    - Steps: `actions/checkout@v4` → `actions/setup-dotnet@v4` (10.0.x) → restore → build (Release, --no-restore) → test (--no-build) → publish → `azure/login@v2` with `AZURE_CLIENT_ID`/`AZURE_TENANT_ID`/`AZURE_SUBSCRIPTION_ID` → `azure/webapps-deploy@v3`
    - _Requirements: 8.8_

- [x] 21. Add Frontend deploy GitHub Actions workflow
  - [x] 21.1 Add `.github/workflows/frontend-deploy.yml`
    - Trigger: `push` to `main` with paths filter on `angularapp/**`, `.github/workflows/frontend-deploy.yml`
    - Steps: `actions/checkout@v4` → `actions/setup-node@v4` (node 20) → `npm ci --prefix angularapp` → `npm run build --prefix angularapp -- --configuration production` → `Azure/static-web-apps-deploy@v1` with `SWA_DEPLOYMENT_TOKEN`
    - _Requirements: 8.9_

- [x] 22. Update Angular `environment.prod.ts` and consumer services
  - [x] 22.1 Wire `environment.apiUrl` and refactor every API consumer
    - Set `environment.prod.ts` `apiUrl` to the deployed App Service base URL placeholder (e.g. `https://vacanture-api.azurewebsites.net`)
    - Update every Angular service under `angularapp/src/app/services/**` to import `environment` and prefix every API call with `environment.apiUrl`
    - Remove every hardcoded API base URL from Angular code
    - _Requirements: 8.10_

- [ ] 23. Create `dotnetapp.Tests` NUnit project
  - [ ] 23.1 Scaffold the test project with shared helpers
    - Create `dotnetapp.Tests/dotnetapp.Tests.csproj` targeting `net10.0`
    - References: `dotnetapp` (project ref), `NUnit`, `NUnit3TestAdapter`, `Microsoft.NET.Test.Sdk`, `Microsoft.EntityFrameworkCore.InMemory`, `FsCheck.NUnit`
    - Create `dotnetapp.Tests/TestHelpers/DbContextFactory.cs` returning a fresh `ApplicationDbContext` on the InMemory provider per call (unique database name per invocation)
    - Confirm `dotnet test dotnetapp.Tests/dotnetapp.Tests.csproj` discovers zero tests and exits 0
    - _Requirements: 6.3, 7.1_

- [ ] 24. Add `BcryptPasswordHasherTests`
  - [ ] 24.1 Property tests for hash round-trip and format detection
    - **Property 1: Password hash round-trip** — `Verify(p, Hash(p))` is true, and `Verify(p', Hash(p))` is false for any `p' != p`. _(Validates Requirements 1.1, 1.2)_
    - Example: `LooksLikeHash` returns true for `$2a$` / `$2b$` / `$2y$` prefixed strings of valid length and false for plaintext, empty, and short strings
    - Run property at `[Property(MaxTest = 100)]` minimum
    - _Requirements: 7.2_

- [ ] 25. Add `JwtTokenServiceTests`
  - [ ] 25.1 Property test for claims round-trip plus example for short-key validation
    - **Property 3: JWT claims round-trip** — for any valid `User`, the token from `JwtTokenService.Issue(user)` validates against the same key/issuer/audience and yields `NameIdentifier`/`Email`/`Role`/`Name` claims equal to `user`'s fields. _(Validates Requirements 1.8)_
    - **Property 2: JWT signing key length validation** — example test: `JwtOptions.Key` shorter than 32 UTF-8 bytes causes `OptionsValidationException` at startup with a message naming `Jwt:Key`. _(Validates Requirements 1.5)_
    - _Requirements: 7.6_

- [ ] 26. Add `BookingServiceTests`
  - [ ] 26.1 Properties P4–P8 plus 3.9 reactivation example
    - **Property 4: Invalid date range rejected** — `AddBookingAsync` throws `ValidationException` when `FromDate >= ToDate`; `Bookings` row count unchanged. _(Validates Requirements 3.1)_
    - **Property 5: Out-of-range person count rejected** — `AddBookingAsync` rejects `NoOfPersons < 1` and `NoOfPersons > Capacity`; `Bookings` count and `Resort.Capacity` unchanged. _(Validates Requirements 3.2)_
    - **Property 6: Overlapping bookings rejected** — `AddBookingAsync` throws `ConflictException` when `[c, d) ∩ [a, b) != ∅` against an existing non-cancelled booking; database unchanged. _(Validates Requirements 3.3)_
    - **Property 7: Server-side `TotalPrice` formula** — persisted `TotalPrice = Price × NoOfPersons × nights` regardless of any client-supplied value. _(Validates Requirements 3.4)_
    - **Property 8: Capacity conservation across booking lifecycle** — for any sequence of valid add/delete/cancel/reactivate operations, after each committed step `R.Capacity >= 0` and `R.Capacity = C0 - Σ NoOfPersons` over currently active bookings. _(Validates Requirements 3.5, 3.6, 3.7, 3.8)_
    - Example: reactivating a `Cancelled` booking when current capacity is insufficient throws `ConflictException`. _(Validates Requirements 3.9)_
    - Run every property at `[Property(MaxTest = 100)]` minimum
    - _Requirements: 7.3, 7.4, 7.5_

- [ ] 27. Add `UserServiceTests`
  - [ ] 27.1 Register persists hash; login rejects plaintext-format rows
    - Example: `RegisterAsync` stores a `LooksLikeHash`-positive value in `User.Password` (never plaintext)
    - Example: `LoginAsync` against a stored row whose `Password` does not match the BCrypt prefix throws `ValidationException` and produces an `Error`-level log entry
    - Example: `LoginAsync` with a wrong password against a hashed row returns failure and does not throw a generic `Exception`
    - _Requirements: 7.2_

- [ ] 28. Add `ResortServiceTests`
  - [ ] 28.1 Duplicate-name conflict, update success, delete cascade
    - Example: creating a resort whose `ResortName` already exists throws `ConflictException`
    - Example: `UpdateResortAsync` persists the change and a subsequent read returns the updated entity
    - Example: `DeleteResortAsync` removes the resort and any dependent `Booking` rows
    - _Requirements: 7.1_

- [ ] 29. Add `ReviewServiceTests`
  - [ ] 29.1 `AddReviewAsync` persists (no missing-await regression)
    - Example: `AddReviewAsync` increments the `Reviews` row count after the awaited call returns
    - Example: no method on `ReviewService` throws `NotImplementedException`
    - Example: looking up reviews for a missing user surfaces `NotFoundException` (or empty collection per the service contract)
    - _Requirements: 7.1_

- [ ] 30. Run full test suite
  - [ ] 30.1 Execute `dotnet test` and confirm zero failures
    - `dotnet test dotnetapp.Tests/dotnetapp.Tests.csproj -c Release`
    - Verify every property test executes at least 100 iterations
    - _Requirements: 7.7_

## Notes

- Every leaf task references the granular acceptance criteria it implements via `_Requirements: X.Y_` for traceability.
- All testing is intentionally trailing — tasks 23.1 through 30.1 form a clearly separated test phase that runs after every implementation task is complete.
- No tasks are marked optional. The Dockerfile (task 19) is kept as required for interview-discussion value.
- Service refactors and controller refactors are split per file so independent work can be dispatched in parallel waves without write conflicts.
- `Program.cs` (task 16.1) and `dotnetapp.csproj` (tasks 1.1, 18.1) are single-writer files; they are scheduled in different waves to avoid concurrent edits.
- `0001_Initial` migration generation (task 14.1) follows immediately after `OnModelCreating` is finalized so the captured schema is correct.
- Frontend env wiring (task 22.1) and CI workflows (tasks 20.1, 21.1) are scheduled late so they reflect the final API base URL and final build shape.

## Task Dependency Graph

```json
{
  "waves": [
    { "id": 0, "tasks": ["1.1"] },
    { "id": 1, "tasks": ["2.1", "2.2", "3.1", "5.1", "5.2", "5.3", "7.1", "7.2", "7.3", "7.4", "13.1", "17.1", "18.1"] },
    { "id": 2, "tasks": ["4.1", "6.1", "8.1", "14.1"] },
    { "id": 3, "tasks": ["9.1", "10.1", "11.1", "12.1"] },
    { "id": 4, "tasks": ["15.1", "15.2", "15.3", "15.4"] },
    { "id": 5, "tasks": ["16.1", "19.1", "20.1", "21.1", "22.1"] },
    { "id": 6, "tasks": ["23.1"] },
    { "id": 7, "tasks": ["24.1", "25.1", "26.1", "27.1", "28.1", "29.1"] },
    { "id": 8, "tasks": ["30.1"] }
  ]
}
```
