# 27-sso

## Can one login work across subdomains?

> is there a way to login from my C# blazor or.net core web app 1 time and stay logged in on all other web apps that are located in different subdomains

**Yes.** Sign in at `portal.example.test`, then open `reports.example.test` in the same browser. The browser sends the shared cookie to both apps, and Reports validates it without asking for your password again. Select **Stay signed in** during login to keep the session across browser restarts for up to 30 days.

This is single sign-on (SSO). Only share a domain cookie when you trust every subdomain. Each app still decides what the signed-in user can access.

## How the sample works

The same approach works with server-side Blazor when the ASP.NET Core host handles cookie authentication. For standalone Blazor WebAssembly, a backend must validate the cookie and enforce permissions. Keep the shared encryption keys on the server.

Two .NET 10 Razor Pages apps use ASP.NET Core Identity, one SQL Server database and a shared encrypted cookie. Portal owns registration, login, logout and role assignments. Reports requires login. Its /Private page also requires Reporter or Admin. Registration is open and grants neither role.

## Start on Windows

Install the .NET 10 SDK and SQL Server LocalDB. Run `dotnet dev-certs https --trust` for localhost. Open two PowerShell terminals at the repository root. In **both** set

```powershell
$env:Sso__Keys = Join-Path $env:LOCALAPPDATA '27-sso/keys'
$env:ConnectionStrings__Accounts = 'Server=(localdb)\MSSQLLocalDB;Database=Sso27;Integrated Security=True;TrustServerCertificate=True'
```

For development without SQL Server, also set these in both terminals before initialization. SQLite is enabled only in Development.

```powershell
$env:Sso__Sqlite = 'true'
$env:ConnectionStrings__Accounts = "Data Source=$env:LOCALAPPDATA\Sso27.db"
```

In the first terminal build and initialize a **new, dedicated database** before opening registration. Use PowerShell 7 and a unique password with 12+ characters, upper and lowercase, a digit and a symbol.

```powershell
dotnet build
$env:BootstrapPassword = Read-Host 'Initial admin password' -MaskInput
try { dotnet run --project Portal --no-build -- --initialize }
finally { Remove-Item Env:BootstrapPassword }
```

Check initialization succeeded before starting the apps. This creates the schema with EnsureCreated, seeds Admin and Reporter and creates the user `admin`. It refuses to promote an existing user. Omit BootstrapPassword for subsequent role seeding. EnsureCreated does not upgrade existing databases. Use reviewed migrations for schema changes. To inspect the provider's table creation SQL run `dotnet run --project Portal --no-build -- --schema`.

Start `dotnet run --project Portal --no-build` in terminal one and `dotnet run --project Reports --no-build` in terminal two.

1. Visit https://localhost:7102/ and register a user. Reports opens automatically. Visit /Private to verify HTTP 403.
2. In a separate browser profile sign in at https://localhost:7101/ as admin. Return to Portal, select Manage roles, find the registered username and grant Reporter.
3. Refresh /Private as the first user. Revoke Reporter and refresh again. Role claims are revalidated on each authenticated request, which adds database traffic. Administrators cannot edit their own roles.
4. Sign out via Portal and refresh Reports. Select Stay signed in at login to persist the cookie for up to 30 days. Logout deletes the browser cookie and does not invalidate stolen copies.

## Subdomains

For private testing map portal.example.test and reports.example.test to loopback and configure a trusted HTTPS certificate covering both names. Before launching both processes set

```powershell
$env:Sso__Domain = 'example.test'
$env:Sso__Portal = 'https://portal.example.test:7101/'
$env:Sso__Reports = 'https://reports.example.test:7102/'
```

Use the configured URLs. Localhost testing relies on cookies being shared across ports. Only use fixed trusted redirect URLs. SharedSso.cs is compiled into both projects via Directory.Build.props. All instances must share the Identity database, key directory, application name, Identity.Application scheme and cookie settings.

## Verification

Run `python smoke.py` after building with Python 3.10+ installed. The test starts both apps on loopback ports 17101 and 17102 with temporary SQLite data and keys. It exercises registration, sign-in, role grants and revocation, tamper rejection and logout. It manually forwards cookies over HTTP. Test browser domain handling, HTTPS and SQL Server separately.

## Deployment considerations

Only share cookies across trusted subdomains. Any service with the keys can mint tickets. Restrict key storage outside the web root and add encryption at rest. The sample stores keys unencrypted. Use a validated SQL Server certificate and least-privilege runtime credentials. Keep secrets in a secret store. Review open registration, abuse protection, account recovery and administrator MFA before public use. Each app must enforce its own permissions.

[Microsoft cookie sharing guide](https://learn.microsoft.com/aspnet/core/security/cookie-sharing)
