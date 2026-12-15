# 27-sso · One login, two websites

Sign in once at **Portal** and open **Reports** without typing your password again. These two ASP.NET Core apps share an encrypted authentication cookie across trusted subdomains.

![Portal accepts the password once. Reports validates the shared cookie and opens without a second prompt.](docs/flow.svg)

## 🔑 Try it as Alex

After [starting both apps](#start-on-windows), use an existing account in one browser profile. The example uses `alex`. The default setup uses two localhost ports. The [subdomain setup](#subdomains) gives each site its own hostname.

1. **Sign in at Portal.** Open [Portal](https://localhost:7101/) and enter your credentials once. Portal sets the cookie and redirects you to [Reports](https://localhost:7102/).
2. **Check Reports.** You should see **Private reports** and **Signed in as alex**. Bookmark Reports and open it in a new tab. As long as the cookie is valid, the page opens directly.
3. **Compare both sites.** Follow **Go to portal to sign out**. Portal shows the same username. Select **Sign out of both apps**, then refresh Reports to see the login page again.

![Portal sign-in form with the optional Stay signed in checkbox and account registration](docs/login.png)

| 🏠 Portal · portal.example.test | 📊 Reports · reports.example.test |
| --- | --- |
| ![Portal shows alex and a sign-out button](docs/portal.png) | ![Reports shows alex without a sign-in form](docs/reports.png) |

*Screenshots show the repository’s Razor pages rendered locally with a sample identity.*

**Stay signed in for 30 days** keeps the cookie across browser restarts. Leave it unchecked to try SSO within a single browser session.

> [!IMPORTANT]
> Only share a domain cookie when you trust every subdomain. Each app still decides what the signed-in user can access. For example, Alex can open Reports, but needs the Reporter or Admin role to view `/Private`.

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
