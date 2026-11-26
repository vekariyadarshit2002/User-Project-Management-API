# User & Project Management REST API

A .NET 8 / ASP.NET Core REST API assignment using SQL Server, EF Core, JWT, role-based policies and four-layer Clean Architecture. Bonus: Swagger with JWT support. No desktop UI is required; Swagger is the API testing interface.

> **Runtime note:** .NET 8 is retained because it is the newest of the assignment's permitted versions. Its support ended on November 10, 2026. Use a currently supported .NET release for new production deployments. The solution pins the final 8.0.34 Microsoft package patch. Source is supplied for local verification; no live build or SQL Server execution was possible in the authoring environment.

## 1. Prerequisites

- Windows, Visual Studio 2022 (17.8 or newer with ASP.NET and web development workload) or .NET 8 SDK (8.0.428 recommended).
- SQL Server Express LocalDB (default) or SQL Server with permission to create/migrate a development database.
- Internet access for NuGet restore; SQL Server Management Studio is optional.

## 2. Quick start (Visual Studio)

1. Extract the zip and open `ProjectManagement.sln`.
2. Open a PowerShell terminal in the extracted root. Run `powershell -ExecutionPolicy Bypass -File .\setup-local.ps1`. The script generates a random JWT key and a local seed administrator password in ASP.NET Core User Secrets, trusts the development HTTPS certificate, and restores packages. Save the displayed password privately. The script preserves existing secrets on reruns.
3. If not using LocalDB, right-click `ProjectManagement.Api` > **Manage User Secrets**, and add `ConnectionStrings:DefaultConnection` using your own SQL Server instance (see examples below).
4. Set `ProjectManagement.Api` as startup project and select the `https` profile. Press F5 or Ctrl+F5.
5. Development startup applies the included initial EF Core migration, creates `UserProjectManagementDb`, and seeds an admin only when no active admin exists. The default seed email is `admin@example.com`. Changing the seed password after the account exists does not reset its password.
6. Open `https://localhost:7167/swagger/index.html`. POST `/api/auth/login` with the email and your generated password. Copy `accessToken`, click **Authorize**, paste just the token (not the `Bearer` prefix), and execute protected operations.

### CLI alternative

```powershell
dotnet restore
dotnet build
# Configure local secrets first (setup-local.ps1 above), then:
dotnet run --project src/ProjectManagement.Api --launch-profile https
```

For manual setup without the script, use a cryptographically random secret of at least 32 bytes and a unique admin password of at least 12 characters:

```powershell
dotnet user-secrets set 'Jwt:Key' 'REPLACE_WITH_YOUR_RANDOM_SECRET' --project src/ProjectManagement.Api
dotnet user-secrets set 'SeedAdmin:Password' 'REPLACE_WITH_YOUR_STRONG_PASSWORD' --project src/ProjectManagement.Api
dotnet dev-certs https --trust
```

The placeholder strings are not real credentials. Never commit passwords, connection credentials, or signing keys. To use SQL Server with Windows authentication rather than LocalDB:

```powershell
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'Server=localhost;Database=UserProjectManagementDb;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;' --project src/ProjectManagement.Api
```

SQL Server authentication example (replace server, username and password; do not use `sa` for the application):

```text
Server=localhost;Database=UserProjectManagementDb;User ID=appuser;Password=YOUR_PASSWORD;Encrypt=True;TrustServerCertificate=True;
```

`TrustServerCertificate=True` is a local-development convenience; production should use a valid server certificate with trust verification enabled. Configure production through environment variables (`Jwt__Key`, `ConnectionStrings__DefaultConnection`, `AllowedHosts`, etc.). Development automatically migrates/seeds; production does not. Provision the initial admin through a controlled deployment process using the same password hasher. For EF CLI, the included design-time factory uses LocalDB or `ConnectionStrings__DefaultConnection` from the environment (not User Secrets), so set it explicitly when targeting another database.

```powershell
dotnet tool install --global dotnet-ef --version 8.0.34
dotnet ef database update --project src/ProjectManagement.Infrastructure --startup-project src/ProjectManagement.Api
# After changing the data model:
dotnet ef migrations add YourMigration --project src/ProjectManagement.Infrastructure --startup-project src/ProjectManagement.Api
```

## 3. API endpoints and permissions

Design assumption: Admin can manage all users and projects. User can read only their assigned projects. The brief does not specify project permissions, so least privilege is used. No public registration endpoint. `OnHold` is the JSON/DB representation of On-Hold. Enum values are strings in JSON.

| Method | Endpoint | Access | Success |
|---|---|---|---|
| POST | `/api/auth/login` | Anonymous | 200 |
| GET | `/api/users?page=1&pageSize=20&search=demo&role=User` | Admin | 200 |
| GET | `/api/users/{id}` | Admin | 200 |
| POST | `/api/users` | Admin | 201 |
| PUT | `/api/users/{id}` | Admin | 200 |
| DELETE | `/api/users/{id}` | Admin | 204 |
| GET | `/api/projects?page=1&pageSize=20&status=Active&search=ERP` | Admin / User (scoped) | 200 |
| GET | `/api/projects/{id}` | Admin / User (scoped) | 200 |
| POST | `/api/projects` | Admin | 201 |
| PUT | `/api/projects/{id}` | Admin | 200 |
| PUT | `/api/projects/{id}/users/{userId}` | Admin | 204 |

Other responses: 400 validation, 401 invalid/missing/expired token or credentials, 403 insufficient role, 404 missing or out-of-scope resource, 409 duplicate email or update conflict, 429 rate limit, 500 unexpected error. Errors use ProblemDetails; 401/403/404 without bodies are handled by status code pages. Lists return `items`, `page`, `pageSize`, `totalCount`, `totalPages`. Max page size 100. PUT assignment is idempotent for sequential requests; a simultaneous duplicate can return 409 and may be safely retried. No project deletion/unassignment because neither is required. Soft-deleted user emails remain reserved to preserve uniqueness and audit history. Self-deletion and self-demotion are rejected.

## 4. Example requests

Login:

```json
{"email":"admin@example.com","password":"YOUR_LOCAL_SEED_PASSWORD"}
```

Create user:

```json
{"name":"Demo Developer","email":"demo@example.com","password":"ExampleOnly!1234","role":"User"}
```

Update user uses name, email and role; password is optional (omit to keep existing). Create/update project:

```json
{"name":"ERP Inventory","description":"Stock reporting","status":"Active"}
```

Assign: `PUT /api/projects/1/users/2` (no request body; replace IDs with actual returned IDs). All protected calls require `Authorization: Bearer <accessToken>`.

## 5. Architecture

```text
ProjectManagement.sln
└── src/
    ├── ProjectManagement.Domain          Entities and enums; no dependencies
    ├── ProjectManagement.Application     DTOs, contracts, services, business rules
    ├── ProjectManagement.Infrastructure  EF Core, repositories, migrations, password/JWT services
    └── ProjectManagement.Api             Controllers, policies, middleware, Swagger, composition root
```

Dependency direction: Application -> Domain; Infrastructure -> Application + Domain; API -> Application + Infrastructure for dependency injection. Domain does not know EF Core or ASP.NET Core. Controllers depend on service interfaces; services depend on repository, unit-of-work and security abstractions. Concrete implementations are wired in the composition root. Separate small interfaces demonstrate ISP and DIP; each class has a focused responsibility (SRP). No generic repository abstraction is needed for query-specific operations.

Request flow: HTTPS -> exception middleware -> routing -> rate limiting -> authentication -> authorization -> controller/model validation -> application service -> repository -> EF Core -> SQL Server -> DTO response.

Database relationship: Users (1) -> ProjectUsers (many) <- (1) Projects. The composite join key prevents duplicate assignments. Foreign keys restrict hard deletion. Soft deletion retains user and assignment history but global query filters exclude deleted users and their links from active reads.

## 6. Security and performance

- ASP.NET Core Identity `PasswordHasher<T>` provides salted, versioned PBKDF2 password hashing; passwords and hashes never appear in response DTOs. Rehash on successful login when necessary; generic credential failures and dummy hash verification reduce account enumeration signals.
- Signed JWT uses HMAC SHA-256, checks issuer, audience, signature and expiration (default 30 minutes, no clock skew). Login again after expiration. Security stamp and current role are checked from the DB on each authenticated request to reject deleted users and changed accounts immediately after commit. This costs an indexed lookup per authenticated request; it is a deliberate security/performance tradeoff. No refresh token flow is required.
- `[Authorize(Policy = ...)]` enforces named policies; project visibility is filtered in SQL, not in memory. Data Annotations and automatic `[ApiController]` validation return 400 for malformed requests.
- Rate limiting uses in-memory fixed windows: 100 requests/minute/IP globally and 5 login requests/minute/IP; 429 and Retry-After when available. Behind trusted proxies, configure forwarded headers carefully; multi-instance deployments need a shared or gateway limiter.
- EF Core LINQ parameterizes user input; no concatenated raw SQL. Read-only repositories use `AsNoTracking` and project directly to DTOs. Pagination uses two SQL queries (count + page) and an ordered ID; project assignment counts are SQL-side, avoiding N+1. Offset pagination is simple but deep pages and contains searches may be costly; keyset pagination/full-text search can help at scale.
- Unique normalized-email index, `(IsDeleted, Role, Id)`, `(Status, Id)` and reverse assignment `(UserId, ProjectId)` indexes cover common queries. User updates use security stamp optimistic concurrency. Project updates are last-write-wins in this assignment; a rowversion could add optimistic concurrency. Concurrent requests already authorized may complete during account changes; production requirements may demand stronger transactional controls.
- Central middleware returns safe error responses and logs unexpected errors with trace IDs. Never log login bodies or JWTs. HTTPS is required; Swagger is enabled only in Development. Configuration excludes real secrets. No distributed cache, production provisioning pipeline, or load testing is included.

## 7. Manual verification checklist

`requests.http` includes an ordered set of sample requests for Visual Studio HTTP editor or VS Code REST Client. Keep tokens/passwords local; revert placeholders before committing. Alternatively use Swagger or Postman. Run these scenarios against a fresh dev database and substitute returned IDs:

| Scenario | Expected |
|---|---|
| Valid administrator login | 200, token and expiry |
| Wrong password / unknown email | 401, same generic message |
| Create user / project | 201, Location header |
| Duplicate email with different casing | 409 |
| Invalid email, short password, invalid enum | 400 |
| PageSize=101 | 400 |
| Update user, project status OnHold | 200 |
| Assign user twice | 204, single join record |
| User lists projects | Only assigned projects |
| User reads unassigned project | 404 |
| User lists users or creates project | 403 |
| No token / tampered token / expired token | 401 |
| Soft-delete user | 204; user excluded from lists, old token rejected |
| Sixth login within same rate-limit window | 429 |

To test expiration quickly, set `Jwt:ExpirationMinutes` to 1 in User Secrets, restart, login, wait until expiry and retry. Restore the normal value after testing. The rate limit applies to successful and failed login attempts together. Avoid running all login cases within one window unless testing rate limiting.

## 8. Submission and explanation

Build and test locally before submitting. The initial migration and model snapshot are included but have not been executed here. Confirm NuGet restore, database creation and the checklist on your machine. Optional bonus chosen: Swagger with JWT support only. To submit with Git, run `git init`, `git add .`, `git commit -m "Implement user and project management API"`, then push to your own repository. Do not commit real local credentials or tokens. The ZIP itself is also an accepted deliverable.
