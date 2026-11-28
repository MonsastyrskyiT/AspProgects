# UserManager + ASP.NET Core Identity + JWT (practice)

Project is adapted from your `UserManager_0811.zip`. Keeps the current Users CRUD,
AutoMapper, tests and PostgreSQL data model.

## Design choices

- `User` in table `Users` is the existing CRUD/profile entity.
- `AppUser` in table `AspNetUsers` is the ASP.NET Identity sign-in account with
  password hash, while Identity roles are in `AspNetRoles` and `AspNetUserRoles`.
- Both tables share **one PostgreSQL database and one AppDbContext**.
- `POST /api/Auth/register` creates an Identity account and `Users` profile with
  the **same GUID** in a single transaction.
- Existing `Users` records from before the upgrade don't automatically have
  credentials; they cannot log in until account migration/onboarding is done.
- The legacy `POST /api/Users` is admin-only and creates a profile without a
  password, not a new login account. Use `/api/Auth/register` for sign-up.
- Open registration always gets the `User` role; never accepts a requested role.

## First run (Visual Studio 2022 with .NET 10 SDK)

1. Open `UserManager.slnx` and restore NuGet packages.
2. Set up **new empty database** `UserManagerJwtPracticeDb` (recommended for practice).
3. Right-click UserManager project > Manage User Secrets, or open Package Manager Console:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=UserManagerJwtPracticeDb;Username=postgres;Password=YOUR_PASSWORD" --project UserManager
   dotnet user-secrets set "JwtSettings:SecretKey" "REPLACE_WITH_RANDOM_SECRET_OF_AT_LEAST_32_CHARACTERS" --project UserManager
   ```

   For a more secure demo, generate the secret using PowerShell:

   ```powershell
   $secret = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
   dotnet user-secrets set "JwtSettings:SecretKey" "$secret" --project UserManager
   ```

4. With `UserManager` as **Default project** in NuGet Package Manager Console,
   run:

   ```powershell
   Add-Migration AddIdentity -Context AppDbContext
   Update-Database -Context AppDbContext
   ```

   Existing Init migration is retained; EF creates Identity tables as the next
   migration. On a new DB, both old + new migrations run. On an existing DB,
   back up data first and inspect the generated migration before running Update-Database.

5. Optional: create a demo Admin in Development, **after the database is migrated**.
   Set these in User Secrets:

   ```powershell
   dotnet user-secrets set "SeedAdmin:Email" "admin@example.test" --project UserManager
   dotnet user-secrets set "SeedAdmin:Password" "ChangeThisDemoPassword123!" --project UserManager
   ```

   At startup the AdminSeeder creates one Identity admin and its Users profile.
   Once verified, delete the seed secrets to avoid repeatedly using dev credentials.
   For real deployment use proper admin provisioning, not a static demo password.

6. Press F5, visit `https://localhost:7246/swagger` (port from launchSettings.json).

## Testing in Swagger

1. `POST /api/Auth/register` without JWT:
   ```json
   { "fullName": "Oleg Smith", "email": "oleg@example.test", "password": "Password123" }
   ```
2. `POST /api/Auth/login` with email/password; copy `token`.
3. Click **Authorize** in Swagger, paste **only the token**, confirm.
4. `GET /api/Profile/me` -> 200 (profile claims).
5. `GET /api/Users` -> 200 (with JWT), 401 without JWT.
6. `DELETE /api/Users/{id}` -> 403 as User; 204 as seeded Admin.
7. `GET /api/Profile/admin-dashboard` -> 403 for User, 200 for Admin.
8. Incorrect login -> 401.

## Auth matrix

| Endpoint | Anonymous | User JWT | Admin JWT |
| --- | --- | --- | --- |
| POST /api/Auth/register | allow | allow | allow |
| POST /api/Auth/login | allow | allow | allow |
| GET /api/Profile/me | 401 | 200 | 200 |
| GET /api/Profile/admin-dashboard | 401 | 403 | 200 |
| GET /api/Users[/get/{id}] | 401 | 200 | 200 |
| POST /api/Users | 401 | 403 | 201 |
| DELETE /api/Users/{id} | 401 | 403 | 204 / 404 |

## Notes

- User Secrets are **not** included in the ZIP; set your local PostgreSQL
  password and JWT secret yourself.
- Tests in `UserManager.Tests` keep a fake `Admin` identity via a test-only auth
  handler; these verify controller behavior; separate `JwtAuthorizationIntegrationTests` verify the real JWT middleware without contacting PostgreSQL.
- Existing `Users` records have no Identity password; a migration/onboarding
  process is needed if keeping old users with logins. Never create plain-text
  passwords in the database.
- JWTs are valid until expiry even if a user is removed. Production applications
  should consider token revocation, refresh tokens, email verification, MFA,
  registration abuse controls and authoritative role lifecycle.
