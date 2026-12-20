# Vote API

Backend for a multi-tenant election platform. Each election gets a voter portal on its own subdomain, and the admin portal runs on a separate subdomain. The API handles authentication, sessions, and profile updates. ASP.NET Core 8 with EF Core on MySQL.

## Stack

- .NET 8, ASP.NET Core Web API
- EF Core 8 with Pomelo MySQL provider
- MediatR and FluentValidation for request handling
- Mapster for DTO mapping
- BCrypt.Net-Next for password hashing
- JWT bearer authentication (HS256) with rotating refresh tokens
- Memory cache for election slug lookup
- AWS SDK S3 client
- Swashbuckle for OpenAPI and Swagger UI

## Project layout

The solution `backend.sln` has four projects. References point inward: `Vote.WebApi` references Application and Infrastructure, Infrastructure references Application, Application references Domain.

| Project | Contents |
| --- | --- |
| `Vote.Domain` | Entities, enums, `BaseEntity`, `SoftDeletableEntity`. No framework dependencies. |
| `Vote.Application` | Use cases (MediatR commands and handlers), repository and service interfaces, validators, DTOs, `AuthSessionService`. |
| `Vote.Infrastructure` | `ApplicationDbContext`, EF configurations, repositories, JWT generation, BCrypt hasher, slug cache, S3 client, DI wiring. |
| `Vote.WebApi` | Controllers, middleware, filters, response envelope, configuration binding, `Program.cs`. |

## Requirements

- .NET SDK 8
- MySQL server. The app calls `ServerVersion.AutoDetect` on startup, so the server must be reachable when the app starts.
- Optional S3-compatible storage. The app registers the client but no endpoint uses it yet.

## Setup

```bash
dotnet restore
dotnet run --project Vote.WebApi
```

The `http` launch profile listens on `http://localhost:5290`. Swagger UI is available at `/swagger` in Development.

Configuration lives in `Vote.WebApi/appsettings.json`. The file holds placeholder values (`REPLACE_ME`) for the connection string and JWT key. Put real local values in `appsettings.Development.json`, which is ignored by git, or override with environment variables:

```bash
export ConnectionStrings__DefaultConnection="Server=127.0.0.1;Port=3306;Database=vote_db;User ID=vote_user;Password=..."
export JwtSettings__SecretKey="..."
export BootstrapSuperAdmin__Password="..."
```

On startup the app runs `EnsureCreated()` against the database and then bootstraps a super admin when `BootstrapSuperAdmin:Password` is set and no `SuperAdmin` row exists yet. The bootstrap creates username `superadmin` and skips itself once any super admin exists.

## Configuration

| Key | Purpose |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | MySQL connection string. Required. |
| `JwtSettings:SecretKey` | HMAC key used to sign and validate access tokens. |
| `JwtSettings:Issuer`, `JwtSettings:Audience` | Validated on every bearer token. |
| `JwtSettings:AccessTokenExpirationMinutes` | Access token lifetime, default 15. |
| `JwtSettings:RefreshTokenExpirationDays` | Defined in config but not read by the code. See Notes. |
| `S3Settings:Region` | AWS region, default `ap-southeast-1`. |
| `S3Settings:ServiceUrl` | Set for S3-compatible storage. Switches the client to path-style URLs. |
| `S3Settings:AccessKey`, `S3Settings:SecretKey` | Explicit credentials. When empty, the AWS SDK default chain applies. |
| `AppSettings:Domain:Base` | Base domain for subdomain resolution. Required. |
| `AppSettings:Domain:Admin` | Subdomain label for the admin portal. Required. |
| `AppSettings:BypassPortalValidation` | Skips portal and tenant checks. Use for local testing only. |
| `AppSettings:AllowedOrigins` | Extra origins allowed by CORS. |
| `BootstrapSuperAdmin:Password` | Password for the initial `superadmin` account. Remove after the first boot. |

## API

All routes start with `/api`. JSON uses camelCase and omits null fields.

Success envelope:

```json
{
  "status": "success",
  "statusCode": 200,
  "data": {}
}
```

Error envelope:

```json
{
  "status": "error",
  "statusCode": 400,
  "message": "Validation failed.",
  "errors": { "Username": ["..."] }
}
```

| Method | Route | Auth | Body | Notes |
| --- | --- | --- | --- | --- |
| `POST` | `/api/auth/login` | anonymous | `{ "username", "password" }` | Admin login when the request comes from the admin subdomain, voter login otherwise. |
| `POST` | `/api/auth/refresh` | anonymous | `{ "refreshToken" }` | Rotates the refresh token and issues a new access token. Returns 401 for invalid, expired, or revoked tokens. |
| `GET` | `/api/profile` | bearer | | Returns `id`, `identifier`, `fullName`, `groupLabel`, `role`. Fields that do not apply to the account type are omitted. |
| `PUT` | `/api/profile` | bearer | Admin: `{ "username" }`; voter: `{ "fullName" }` | Rejects the other field. Returns 409 when the username is taken. |

`POST /api/auth/login` and `POST /api/auth/refresh` return an `AuthResponse`: `id`, `identifier`, optional `fullName`, `groupLabel`, `role` (admin only), and `token: { key, refresh, expiresIn }`. `key` is the JWT access token, `refresh` is the refresh token, and `expiresIn` is the refresh token expiry in Unix milliseconds. Send the access token as `Authorization: Bearer <key>`.

Error mapping comes from `ExceptionMiddleware`: FluentValidation failures return 400 with a field map, `UnauthorizedAccessException` returns 401, `KeyNotFoundException` returns 404, `ArgumentException` returns 400, and `ProfileConflictException` returns 409. Unhandled exceptions return 500; in Development the response carries the exception message, outside Development it reads "An internal server error occurred."

## Portals and subdomains

`HttpRequestContext` reads the subdomain from the `Origin` header, falls back to `Referer`, then falls back to `Request.Host`. It matches the subdomain against `AppSettings:Domain`.

A subdomain equal to `domain:admin` marks the request as the admin portal. Any other single-label subdomain under `domain:base` becomes the election slug. `TenantResolutionMiddleware` looks up that slug through `MemoryElectionSlugCache` and stores the election id in `HttpContext.Items`. The cache keeps hits for 5 minutes and misses for 30 seconds.

CORS allows origins listed in `AppSettings:AllowedOrigins` plus single-label subdomains of the base domain. Outside Development it accepts `https` only.

## Auth model

- The app stores passwords as BCrypt hashes.
- Access tokens are HS256 JWTs with `ClaimTypes.Sid` holding the account id. Admin tokens also carry `ClaimTypes.Role`.
- Refresh tokens are 64 random bytes. The client receives `<tokenId>.<secret>`, while the database stores the token id and a SHA-256 hash of the secret. Refreshing revokes the current row and inserts a replacement; `RevokedAtUtc` is a concurrency token so two concurrent refreshes cannot both succeed.

## Data model

Entities: `Admin`, `Voter`, `Election`, `Candidate`, `Vote`, `ElectionAdmin`, `ElectionVoter`, `RefreshToken`. Tables use snake_case names configured in `Vote.Infrastructure/Persistence/Configuration`.

Entities derived from `SoftDeletableEntity` get a global query filter on `is_deleted = 0`. `SoftDeleteInterceptor` turns deletes into flag updates. Unique indexes on soft-deletable tables include a computed `ActiveFlag` column so deleted rows do not block reuse of values like election slugs.

`ApplicationDbContext` also implements `IUnitOfWork`. Scrutor registers Infrastructure classes whose names end in `Repository`, `Service`, `Generator`, or `Hasher` against their implemented interfaces with scoped lifetime. `Vote.Application` registers `AuthSessionService`.

## Notes and limits

- The repo has no EF migrations folder. `EnsureCreated()` creates the schema from the current model when the database is empty and leaves an existing database untouched. Add migrations before the schema needs to evolve.
- The code binds `JwtSettings:RefreshTokenExpirationDays` but never reads it. `AuthSessionService` hardcodes a 5-day refresh lifetime, and a rotated token keeps the original expiry.
- The app registers `IAmazonS3` in DI, but no endpoint or service uses it yet.
- `RequirePortalAttribute` enforces admin or voter portal access on an action, but no controller applies it yet.
- No automated tests exist in the repo.
