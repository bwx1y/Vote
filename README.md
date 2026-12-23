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
- Optional S3-compatible storage (used by `POST /api/storage/presigned-image` for `.webp` image uploads).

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
| `AppSettings:Domain:Admin` | Subdomain label for the admin portal. Optional; when empty, the bare `Base` domain acts as the admin portal. |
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

Paginated responses also include `meta`: `{ "page": 1, "pageSize": 20, "totalCount": 42, "totalPages": 3 }`.

Error envelope:

```json
{
  "status": "error",
  "statusCode": 400,
  "message": "Validation failed.",
  "errors": { "Username": ["..."] }
}
```

### Routing table

Portal column values:
- **Admin**: requires `[RequirePortal(PortalType.Admin)]` (`<Admin>.<Base>`, or `<Base>` when `AppSettings:Domain:Admin` is empty)
- **Voter**: requires `[RequirePortal(PortalType.Voter)]` (`<election-slug>.<Base>`)
- **Any**: works across Admin, Voter, and bare base domain

| Group | Method | Route | Portal | Auth / Role | Notes |
| --- | --- | --- | --- | --- | --- |
| **Auth** | `POST` | `/api/auth/login` | Any | Anonymous | Admin login on Admin portal, voter login on election subdomain (`<slug>.<Base>`). |
| | `POST` | `/api/auth/refresh` | Any | Anonymous | Rotates refresh token; binds voter sessions to resolved election when present. |
| | `POST` | `/api/auth/logout` | Any | Bearer | Revokes the supplied refresh token for the current account. |
| **Portal** | `GET` | `/api/portal/config` | Any | Anonymous | Returns `"Admin"` or `"Election"` portal config resolved from subdomain slug. |
| **Profile** | `GET` | `/api/profile` | Any | Bearer | Returns current admin or voter profile. |
| | `PUT` | `/api/profile` | Any | Bearer | Updates `username` (Admin/SuperAdmin) or `fullName` (Voter). |
| | `PUT` | `/api/profile/password` | Any | Bearer | Changes password and revokes active refresh sessions. |
| **Users** | `GET` | `/api/users` | Admin | `SuperAdmin` | Paginated admin accounts (`?page&limit&search&role`). |
| | `GET` | `/api/users/{id:guid}` | Admin | `SuperAdmin` | Get admin account by ID. |
| | `POST` | `/api/users` | Admin | `SuperAdmin` | Create `Admin` or `SuperAdmin` account. |
| | `PUT` | `/api/users/{id:guid}` | Admin | `SuperAdmin` | Update admin account. |
| | `DELETE` | `/api/users/{id:guid}` | Admin | `SuperAdmin` | Soft-delete admin account. |
| **Elections** | `GET` | `/api/elections` | Any | Anonymous | Paginated elections (`?page&pageSize&limit&status&search`). |
| | `GET` | `/api/elections/{id:guid}` | Any | Anonymous | Get election details and `portalSettings`. |
| | `POST` | `/api/elections` | Admin | `SuperAdmin` | Create election. |
| | `PUT` | `/api/elections/{id:guid}` | Admin | `SuperAdmin` | Update election details and optional `portalSettings`. |
| | `PUT` | `/api/elections/{id:guid}/portal-settings` | Admin | `Admin`, `SuperAdmin` | Update `portalSettings` only (`Admin` must be assigned). |
| | `DELETE` | `/api/elections/{id:guid}` | Admin | `SuperAdmin` | Soft-delete election. |
| | `GET` | `/api/elections/{electionId:guid}/results` | Any | Bearer | Election vote results (scoped by role/election). |
| | `GET` | `/api/admin/elections` | Admin | `Admin`, `SuperAdmin` | Lists elections assigned to current admin (all for `SuperAdmin`). |
| **Election Admins** | `GET` | `/api/elections/{electionId:guid}/admins` | Admin | `SuperAdmin` | List admins assigned to election. |
| | `POST` | `/api/elections/{electionId:guid}/admins` | Admin | `SuperAdmin` | Assign admin to election. |
| | `DELETE` | `/api/elections/{electionId:guid}/admins/{adminId:guid}` | Admin | `SuperAdmin` | Remove admin assignment. |
| **Candidates** | `GET` | `/api/elections/{electionId:guid}/candidates` | Any | Anonymous | Paginated candidates (`?page&pageSize&limit&search`). |
| | `GET` | `/api/elections/{electionId:guid}/candidates/{id:guid}` | Any | Anonymous | Get candidate by ID. |
| | `POST` | `/api/elections/{electionId:guid}/candidates` | Admin | `Admin`, `SuperAdmin` | Create candidate (`Admin` must be assigned). |
| | `PUT` | `/api/elections/{electionId:guid}/candidates/{id:guid}` | Admin | `Admin`, `SuperAdmin` | Update candidate (`Admin` must be assigned). |
| | `DELETE` | `/api/elections/{electionId:guid}/candidates/{id:guid}` | Admin | `Admin`, `SuperAdmin` | Soft-delete candidate (`Admin` must be assigned). |
| **Voters (Master)** | `GET` | `/api/voters` | Admin | `Admin`, `SuperAdmin` | Paginated master voters (`?page&pageSize&search&groupLabel&excludeElectionId`). |
| | `GET` | `/api/voters/groups` | Admin | `Admin`, `SuperAdmin` | Voter group labels and counts. |
| | `GET` | `/api/voters/{id:guid}` | Admin | `SuperAdmin` | Voter details. |
| | `POST` | `/api/voters` | Admin | `SuperAdmin` | Create voter. |
| | `PUT` | `/api/voters/{id:guid}` | Admin | `SuperAdmin` | Update voter. |
| | `PATCH` | `/api/voters/{id:guid}/reset-password` | Admin | `SuperAdmin` | Reset voter password and revoke refresh tokens. |
| | `DELETE` | `/api/voters/{id:guid}` | Admin | `SuperAdmin` | Soft-delete voter. |
| | `POST` | `/api/voters/import` | Admin | `SuperAdmin` | Bulk import voters via CSV (`multipart/form-data`). |
| **Election Voters (DPT)** | `GET` | `/api/elections/{electionId:guid}/voters` | Admin | `Admin`, `SuperAdmin` | List DPT for election (`Admin` must be assigned). |
| | `POST` | `/api/elections/{electionId:guid}/voters` | Admin | `Admin`, `SuperAdmin` | Assign voter IDs to election (`Admin` must be assigned). |
| | `POST` | `/api/elections/{electionId:guid}/voters/assign-group` | Admin | `Admin`, `SuperAdmin` | Assign all voters in a `groupLabel` (`Admin` must be assigned). |
| | `POST` | `/api/elections/{electionId:guid}/voters/import` | Admin | `Admin`, `SuperAdmin` | Import voters via CSV into election DPT (`Admin` must be assigned). |
| | `DELETE` | `/api/elections/{electionId:guid}/voters/{voterId:guid}` | Admin | `Admin`, `SuperAdmin` | Remove voter from election DPT (`Admin` must be assigned). |
| **Votes** | `GET` | `/api/votes/status` | Voter | Bearer (Voter) | Returns voter voting status for the subdomain election. |
| | `POST` | `/api/votes` | Voter | Bearer (Voter) | Casts anonymous vote for the subdomain election. |
| **Overview & Sessions** | `GET` | `/api/admin/overview` | Admin | `Admin`, `SuperAdmin` | Admin dashboard metrics (`?electionId` optional, scoped to assigned elections). |
| | `GET` | `/api/superadmin/overview` | Admin | `SuperAdmin` | Global platform metrics (`?status&search`). |
| | `GET` | `/api/superadmin/sessions` | Admin | `SuperAdmin` | Paginated refresh sessions (`?page&pageSize&ownerType&activeOnly`). |
| | `DELETE` | `/api/superadmin/sessions/{id:guid}` | Admin | `SuperAdmin` | Revoke a refresh session. |
| **Storage** | `POST` | `/api/storage/presigned-image` | Admin | `Admin`, `SuperAdmin` | Generates short-lived S3 PUT presigned URL for `.webp` (`image/webp`). |

`POST /api/auth/login` and `POST /api/auth/refresh` return an `AuthResponse`: `id`, `identifier`, optional `fullName`, `groupLabel`, `role` (admin only), and `token: { key, refresh, expiresIn }`. `key` is the JWT access token, `refresh` is the refresh token, and `expiresIn` is the refresh token expiry in Unix milliseconds. Send the access token as `Authorization: Bearer <key>`.

Error mapping comes from `ExceptionMiddleware`: FluentValidation failures return 400 with a field map, `ArgumentException` returns 400, `UnauthorizedAccessException` returns 401, `ForbiddenAccessException` returns 403, `KeyNotFoundException` returns 404, and conflict exceptions (`ProfileConflictException`, `UserConflictException`, `VoterConflictException`, `ElectionVotingConflictException`, `ElectionAdminConflictException`, `CandidateConflictException`, `ElectionConflictException`) return 409. Unhandled exceptions return 500; in Development the response carries the exception message, outside Development it reads "An internal server error occurred."

## Portals and subdomains

`HttpRequestContext` resolves the active host from `Origin`, falls back to `Referer`, then falls back to `Request.Host`, and extracts the single-label subdomain against `AppSettings:Domain:Base`:

- When `AppSettings:Domain:Admin` is set, `<Admin>.<Base>` resolves as the **Admin** portal (`PortalType.Admin`).
- When `AppSettings:Domain:Admin` is empty, the bare `<Base>` domain itself resolves as the **Admin** portal.
- Any other single-label subdomain `<slug>.<Base>` becomes the election slug (`CurrentSlug`). `TenantResolutionMiddleware` looks up `<slug>` on `/api/*` requests (excluding `OPTIONS` and when `BypassPortalValidation=true`) via `MemoryElectionSlugCache` (5-minute hit TTL, 30-second miss TTL) and stores the election ID in `HttpContext.Items`, marking the request as the **Voter** portal (`PortalType.Voter`).
- `[RequirePortal(PortalType.Admin)]` and `[RequirePortal(PortalType.Voter)]` enforce portal isolation unless `AppSettings:BypassPortalValidation=true`.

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
- No automated tests exist in the repo.
