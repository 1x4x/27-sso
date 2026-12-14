# 27-sso

Two .NET 10 Razor Pages apps share a protected authentication cookie. Reports challenges anonymous requests by redirecting to Portal. Portal signs in a single demo user and redirects to Reports. Checking Stay signed in persists the cookie for 30 days. Sign out from Portal and refresh Reports to check logout.

## Run locally

Install the .NET 10 SDK and trust a localhost development certificate with `dotnet dev-certs https --trust`. From the repository root in PowerShell, run these lines in two terminals.

```powershell
$env:Sso__Keys = Join-Path $env:LOCALAPPDATA '27-sso/keys'
dotnet build
```

In the first terminal run

```powershell
$env:DemoPassword = [guid]::NewGuid().ToString()
$env:DemoPassword
dotnet run --project Portal --no-build
```

In the second terminal run

```powershell
dotnet run --project Reports --no-build
```

Open https://localhost:7102/ and use the password printed in the first terminal. Cookies are shared across localhost ports. Use a separate browser profile if other localhost applications are running.

## Test on subdomains

In a private development environment, map portal.example.test and reports.example.test to loopback and configure a trusted HTTPS certificate covering both names. In both terminals before starting the apps set

```powershell
$env:Sso__Domain = 'example.test'
$env:Sso__Portal = 'https://portal.example.test:7101/'
$env:Sso__Reports = 'https://reports.example.test:7102/'
```

Visit the Reports URL using the configured hostname. Set only trusted fixed URLs. Every participating process needs the same key directory, application name, scheme, cookie name, domain and path. SharedSso.cs is compiled into both projects via Directory.Build.props.

## Verification

After building, run `python smoke.py` with Python 3.10+ from the root. It starts both processes on loopback ports 17101 and 17102, uses temporary keys and manually forwards the cookie over HTTP. It checks redirects, password rejection, cookie attributes, cross-app authentication, tamper rejection and cookie deletion. Verify browser domain handling and TLS separately.

## Before production

Portal deliberately requires Development. Keep the demo private. Replace its password check with real account authentication and lockout controls. For ASP.NET Core Identity configure the existing application cookie and match the Identity.Application scheme in every consumer. Enforce permissions separately in each app. Keep keys outside the web root, restrict filesystem access and configure encryption at rest. The sample stores keys unencrypted. Logout clears the browser cookie and does not revoke copies.

Only share a domain cookie when every subdomain is trusted. Apps with the keys can issue tickets for each other. Use OpenID Connect for independent trust boundaries.

[Microsoft cookie sharing guide](https://learn.microsoft.com/aspnet/core/security/cookie-sharing)
