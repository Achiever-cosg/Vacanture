# Requirements Document

## Introduction

The `dotnetapp` ASP.NET Core Web API (resort booking portal) and its Angular SPA frontend (`angularapp`) currently target `net6.0`, contain known security and correctness defects, and have never been deployed beyond local development. This feature, **production-readiness**, hardens the existing API for production use, upgrades the runtime and dependencies to .NET 10, applies modern ASP.NET Core best practices, and prepares the solution for deployment on Azure free-tier services (App Service F1 for the API, Static Web Apps for the Angular client, and Azure SQL Database free tier for persistence).

The work is bundled into a single spec because the goals are tightly coupled: dependency upgrades, security fixes, and API hygiene must all land before deployment. This spec is also intended for portfolio and interview discussion, so requirements emphasize observable, testable behavior and clearly justified design choices. No new business features are introduced — domain models (`User`, `Resort`, `Booking`, `Review`), authentication scheme (custom JWT with `Admin` and `Customer` roles), MVC controller style, and SQL Server engine are preserved.

## Glossary

- **API**: The ASP.NET Core Web API project at `dotnetapp/dotnetapp.csproj`.
- **Frontend**: The Angular single-page application at `angularapp/`.
- **Auth_Service**: The server-side component responsible for user registration, login, and token issuance (currently `UserService` plus `UserController`).
- **Password_Hasher**: The component that produces and verifies one-way password hashes. Implemented with BCrypt.Net-Next or ASP.NET Core `IPasswordHasher<User>`.
- **Booking_Service**: The server-side component that owns booking domain rules (`Services/BookingService.cs`).
- **Resort_Service**: The server-side component that owns resort CRUD (`Services/ResortService.cs`).
- **Review_Service**: The server-side component that owns review CRUD (`Services/ReviewService.cs`).
- **User_Service**: The server-side component that owns user lookup and JWT issuance (`Services/UserService.cs`).
- **Configuration_Provider**: The ASP.NET Core configuration system, layered from `appsettings.json`, `appsettings.{Environment}.json`, environment variables, and (in Azure) App Service application settings.
- **Exception_Handler**: The global error-handling middleware that converts unhandled exceptions to RFC 7807 `ProblemDetails` responses.
- **Health_Endpoint**: The HTTP endpoints `/health/live` (liveness) and `/health/ready` (readiness, including database probe).
- **Test_Suite**: The NUnit test project that exercises service-layer code using the EF Core InMemory provider.
- **CI_Pipeline**: The GitHub Actions workflow files that build, test, publish, and deploy the API and the Frontend.
- **Azure_App_Service**: The Azure App Service (Linux, F1 tier) hosting the API.
- **Azure_SWA**: The Azure Static Web Apps instance hosting the Frontend.
- **Azure_Sql_Db**: The Azure SQL Database (free tier) backing the API.
- **DTO**: Data Transfer Object — request and response shapes that are distinct from EF Core entity classes and never expose `User.Password` or full navigation graphs.
- **ProblemDetails**: Error response body shape defined by RFC 7807 (`type`, `title`, `status`, `detail`, `instance`).
- **Production_Environment**: An ASP.NET Core process where `ASPNETCORE_ENVIRONMENT` equals `Production`.

## Requirements

### Requirement 1: Authentication and Credential Security

**User Story:** As a security-conscious operator, I want passwords and signing secrets to be stored and handled safely, so that a database leak or source-code disclosure does not compromise user accounts.

#### Acceptance Criteria

1. WHEN a user is registered, THE Auth_Service SHALL persist the password as a salted one-way hash produced by the Password_Hasher and SHALL NOT persist the original plaintext password.
2. WHEN a login attempt is processed, THE Auth_Service SHALL verify the supplied password against the stored hash via the Password_Hasher and SHALL reject the attempt if verification fails.
3. IF a stored user record contains a password value that is not in the Password_Hasher hash format, THEN THE Auth_Service SHALL reject any login attempt for that user and log a credential-format error.
4. THE Configuration_Provider SHALL supply the JWT signing key from environment configuration under the key `Jwt:Key` and SHALL NOT contain the literal value `ThisisMySecretKeyForMyApplication` in any committed configuration file.
5. WHEN the API starts, IF the configured JWT signing key is missing or shorter than 32 bytes when UTF-8 encoded, THEN THE API SHALL fail startup with a fatal log entry naming the missing or weak setting.
6. THE Configuration_Provider SHALL supply the SQL Server connection string from environment configuration under the key `ConnectionStrings:DefaultConnection` and SHALL NOT contain the literal placeholder `<Connection - string>` in any committed configuration file.
7. THE User_Service SHALL expose JWT issuance as a synchronous method OR as an asynchronous method whose body awaits at least one asynchronous operation, so that no method in the codebase is declared `async` while never awaiting.
8. WHEN the API issues a JWT for a user, THEN validating that JWT with the same configured signing key, issuer, and audience SHALL yield claims whose `NameIdentifier`, `Email`, `Role`, and `Name` values equal the corresponding fields of the source user (round-trip property).

### Requirement 2: API Correctness Defect Removal

**User Story:** As a developer maintaining the API, I want the existing route collisions, type mismatches, missing awaits, and dead code removed, so that endpoints behave predictably and the codebase contains no obvious red flags during code review.

#### Acceptance Criteria

1. THE Review_Service SHALL await every call it makes to `DbContext.SaveChangesAsync` so that review writes are durable before the calling method returns.
2. THE Review_Service SHALL NOT contain any method that throws `NotImplementedException`.
3. WHERE the API exposes a user lookup endpoint, THE API SHALL expose it at the route template `api/users/{userId:long}` and SHALL NOT expose any route whose template is `api/{userId}`.
4. THE API SHALL expose user-scoped booking lookup at the route template `api/users/{userId:long}/bookings`.
5. THE API SHALL declare every `userId` route parameter as `long` and THE `User.UserId` entity property SHALL be declared as `long` so that route binding and entity persistence agree on the type.
6. WHEN the API is started, THE ASP.NET Core routing system SHALL detect zero ambiguous-route conflicts among controllers under `dotnetapp/Controllers`.
7. THE API SHALL expose booking endpoints under the route prefix `api/bookings`, resort endpoints under `api/resorts`, review endpoints under `api/reviews`, and user endpoints under `api/users`, using consistent plural-noun pluralization.

### Requirement 3: Booking Domain Rules

**User Story:** As a customer booking a resort, I want date, capacity, and pricing rules to be enforced server-side, so that I cannot create impossible or under-priced bookings and so that resort capacity remains accurate over time.

#### Acceptance Criteria

1. WHEN a booking creation request is received, IF `FromDate` is greater than or equal to `ToDate`, THEN THE Booking_Service SHALL reject the request with a validation error and SHALL NOT persist the booking.
2. WHEN a booking creation request is received, IF `NoOfPersons` is less than 1 OR greater than the target resort's current available `Capacity`, THEN THE Booking_Service SHALL reject the request with a capacity error and SHALL NOT persist the booking.
3. WHEN a booking creation request is received, IF the date range `[FromDate, ToDate)` overlaps any existing non-cancelled booking on the same `ResortId`, THEN THE Booking_Service SHALL reject the request with an overlap error and SHALL NOT persist the booking.
4. WHEN a booking is created successfully, THE Booking_Service SHALL compute `TotalPrice` server-side as `Resort.Price × NoOfPersons × number_of_nights` where `number_of_nights = (ToDate.Date - FromDate.Date).TotalDays`, and SHALL ignore any `TotalPrice` value supplied in the request body.
5. WHEN a booking is created successfully, THE Booking_Service SHALL decrement the target resort's `Capacity` by `NoOfPersons` within the same database transaction as the booking insert.
6. WHEN a booking is deleted, IF the booking's `Status` is not already `Cancelled`, THEN THE Booking_Service SHALL increment the resort's `Capacity` by the booking's `NoOfPersons` within the same database transaction as the booking removal.
7. WHEN a booking's `Status` is updated to `Cancelled` from any other status, THE Booking_Service SHALL increment the resort's `Capacity` by the booking's `NoOfPersons` within the same database transaction as the status change.
8. THE Booking_Service SHALL ensure that for any resort R at any point in time, R.Capacity is greater than or equal to zero.
9. WHEN a booking's `Status` transitions from `Cancelled` back to an active status, IF the resort's current `Capacity` is less than the booking's `NoOfPersons`, THEN THE Booking_Service SHALL reject the transition with a capacity error.

### Requirement 4: API Surface Hygiene

**User Story:** As a consumer of the API (the Angular frontend or any future client), I want predictable HTTP semantics, validated inputs, and response shapes that exclude secrets, so that integration is safe and Swagger documentation accurately describes the contract.

#### Acceptance Criteria

1. THE API SHALL accept and return DTO types for every request body and response body and SHALL NOT serialize the `User.Password` field in any response.
2. THE API SHALL NOT serialize EF Core navigation properties beyond what is declared on the response DTO for each endpoint.
3. WHEN a `POST` request successfully creates a resource, THE API SHALL respond with HTTP `201 Created` and a `Location` header pointing to the canonical `GET` URL of the new resource.
3a. WHEN a `POST` request fails validation, THE API SHALL respond with the appropriate error status defined in Acceptance Criteria 4.6 or 4.7 and SHALL NOT respond with `201 Created`.
4. WHEN a resource update or deletion succeeds with no response body, THE API SHALL respond with HTTP `204 No Content`.
5. WHEN a request would create a duplicate of an existing unique resource (such as a resort with a duplicate name or a user with a duplicate email), THE API SHALL respond with HTTP `409 Conflict` and a `ProblemDetails` body.
6. WHEN a request body fails semantic validation (such as `FromDate >= ToDate` or `NoOfPersons` out of range), THE API SHALL respond with HTTP `422 Unprocessable Entity` and a `ProblemDetails` body listing each invalid field.
7. WHEN a request body fails model-level validation (such as missing required fields or type errors), THE API SHALL respond with HTTP `400 Bad Request` and a `ProblemDetails` body listing each invalid field.
8. THE API SHALL annotate every controller action with `[ProducesResponseType]` attributes covering each documented status code so that the Swagger document lists the response shape for each outcome.
9. THE API SHALL produce an XML documentation file at build time and THE Swagger UI SHALL render the XML comments on each documented controller action.

### Requirement 5: Cross-Cutting Concerns

**User Story:** As an operator running the API in production, I want centralized error handling, structured logging, health probes, and a tightly scoped CORS policy, so that incidents are diagnosable and the attack surface is minimized.

#### Acceptance Criteria

1. THE Exception_Handler SHALL intercept every unhandled exception thrown from a controller action and SHALL produce an HTTP response whose body conforms to RFC 7807 `ProblemDetails`.
2. WHILE the API runs in the Production_Environment, THE Exception_Handler SHALL omit exception stack traces and inner exception messages from response bodies.
3. THE API SHALL inject `ILogger<T>` into every service and controller that handles a caught exception and SHALL log each caught exception at log level `Error` with the originating exception object passed as the first argument to `LogError`.
4. THE Health_Endpoint SHALL expose `GET /health/live` returning HTTP `200 OK` whenever the API process is running.
5. THE Health_Endpoint SHALL expose `GET /health/ready` returning HTTP `200 OK` when an EF Core SQL Server connectivity probe succeeds and HTTP `503 Service Unavailable` when the probe fails.
6. THE Configuration_Provider SHALL supply the allowed CORS origin list under the key `Cors:AllowedOrigins` and THE API SHALL reject cross-origin requests whose `Origin` header is not in that list.
7. THE API SHALL NOT register a CORS policy that calls `AllowAnyOrigin`, `AllowAnyMethod`, or `AllowAnyHeader` without a configured origin restriction.
8. THE API SHALL expose all controllers under a versioned URL segment of the form `api/v1/...` so that future versions can coexist.

### Requirement 6: .NET 10 Upgrade and Dependency Refresh

**User Story:** As a developer demonstrating modern .NET practice, I want the project to target .NET 10 with current dependencies, so that the codebase reflects the latest LTS-aligned framework and removes EOL packages.

#### Acceptance Criteria

1. THE API SHALL set `<TargetFramework>` to `net10.0` in `dotnetapp/dotnetapp.csproj`.
2. THE API SHALL reference `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.EntityFrameworkCore.Tools`, `Microsoft.EntityFrameworkCore.InMemory`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, and `Swashbuckle.AspNetCore` at versions compatible with `net10.0`.
3. THE Test_Suite SHALL reference `NUnit` and `NUnit3TestAdapter` at versions compatible with `net10.0`.
4. WHEN `dotnet build dotnetapp/dotnetapp.csproj -c Release` runs, THE build SHALL succeed with zero errors.
5. WHEN `dotnet list dotnetapp/dotnetapp.csproj package --vulnerable --include-transitive` runs successfully, THE output SHALL list zero packages with a known vulnerability advisory. IF the command fails to execute (for example because of a network outage on a CI runner), THEN THE build SHALL be permitted to proceed and the failure SHALL be logged.
6. WHEN `dotnet list dotnetapp/dotnetapp.csproj package --deprecated` runs, THE output SHALL list zero deprecated direct package references.

### Requirement 7: Testability and Service-Layer Coverage

**User Story:** As a developer demonstrating testability, I want a unit test project that exercises the service layer against an in-memory database, so that domain rules are guarded by automated tests and can be discussed during interview review.

#### Acceptance Criteria

1. THE solution SHALL include an NUnit test project that references `dotnetapp` and `Microsoft.EntityFrameworkCore.InMemory`.
2. THE Test_Suite SHALL include tests covering password hashing and verification round-trip behavior for the Password_Hasher.
3. THE Test_Suite SHALL include tests covering capacity decrement on booking creation, capacity restoration on booking deletion, and capacity restoration on cancellation.
4. THE Test_Suite SHALL include tests covering rejection of bookings with `FromDate >= ToDate`, rejection of overlapping bookings on the same resort, and rejection of bookings exceeding resort capacity.
5. THE Test_Suite SHALL include a test covering server-side `TotalPrice` computation that asserts the client-supplied `TotalPrice` is ignored.
6. THE Test_Suite SHALL include a test covering JWT issuance and validation that asserts the round-trip property defined in Requirement 1.8.
7. WHEN `dotnet test` runs against the Test_Suite, THE result SHALL report zero failed tests.

### Requirement 8: Azure Free-Tier Deployment Readiness

**User Story:** As an interviewer reviewing this portfolio project, I want the API and Frontend to be deployable to Azure free-tier services with reproducible automation, so that the running application can be demonstrated end-to-end.

#### Acceptance Criteria

1. THE API SHALL include an `appsettings.Production.json` file whose values for `ConnectionStrings:DefaultConnection`, `Jwt:Key`, and `Cors:AllowedOrigins` are placeholders that are overridden at runtime by Configuration_Provider entries.
2. THE Configuration_Provider SHALL accept overrides via environment variables using the double-underscore convention, including `ConnectionStrings__DefaultConnection`, `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`, and `Cors__AllowedOrigins__0`.
3. THE API SHALL include an EF Core initial migration committed to source control that creates the `Users`, `Resorts`, `Bookings`, and `Reviews` tables compatible with Azure_Sql_Db.
4. WHEN the API starts in the Production_Environment, THE API SHALL apply pending EF Core migrations against the configured database before accepting HTTP traffic, OR THE repository SHALL contain documented one-time `dotnet ef database update` instructions for first deployment.
5. WHILE the API runs behind Azure_App_Service's reverse proxy, THE API SHALL honor the `X-Forwarded-Proto` and `X-Forwarded-For` headers when determining the request scheme and client IP.
6. THE API SHALL enforce HTTPS for all incoming requests when running in the Production_Environment.
7. WHEN deployed, THE API's CORS allowed origin list SHALL contain the deployed Azure_SWA URL and SHALL NOT contain `*`.
8. THE repository SHALL include a GitHub Actions workflow file that, on push to the main branch, restores, builds, runs the Test_Suite, publishes the API, and deploys the published output to Azure_App_Service.
9. THE repository SHALL include a GitHub Actions workflow file that, on push to the main branch, builds the Frontend and deploys the output to Azure_SWA.
10. THE Frontend SHALL define `environment.prod.ts` such that `apiUrl` resolves to the deployed Azure_App_Service base URL, and SHALL use `environment.apiUrl` (rather than a hardcoded URL) in every Angular service that calls the API.
11. THE repository SHALL include a multi-stage `Dockerfile` for the API that produces a runnable container image based on the official `mcr.microsoft.com/dotnet/aspnet:10.0` runtime image.
