# User Management API (C#, ASP.NET Core 8, EF Core)

Authentication (JWT + rotating refresh tokens), authorization, and RBAC.

## Run
```bash
dotnet tool install --global dotnet-ef        # once
dotnet restore
dotnet ef migrations add InitialCreate
dotnet run
```
Open `https://localhost:<port>/swagger`.

Seeded admin (change in appsettings.json): `admin` / `Admin@12345`.
**Replace `Jwt:Key` with a strong secret (user-secrets or env var) before deploying.**

## Endpoints
| Method | Route | Access |
|---|---|---|
| POST | /api/auth/register | Anonymous (gets `User` role) |
| POST | /api/auth/login | Anonymous |
| POST | /api/auth/refresh | Anonymous (rotates refresh token) |
| POST | /api/auth/logout | Authenticated |
| GET | /api/users/me | Authenticated |
| GET | /api/users, /api/users/{id} | Manager, Admin |
| PUT | /api/users/{id}/roles | Admin |
| DELETE | /api/users/{id}/roles/{role} | Admin |
| PUT | /api/users/{id}/active?value=bool | Admin |
| DELETE | /api/users/{id} | Admin |

## Security features
- BCrypt password hashing
- Account lockout (5 failures -> 15 min)
- Generic login errors (no user enumeration)
- Refresh tokens stored hashed, single-use (rotation), revocable
- Fallback policy: all endpoints require auth unless `[AllowAnonymous]`
- Unique indexes on username/email; admin cannot remove own Admin role
