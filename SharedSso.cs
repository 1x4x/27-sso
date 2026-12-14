using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public class Accounts(DbContextOptions<Accounts> options) : IdentityDbContext<IdentityUser>(options);

internal static class SharedSso
{
    public static void AddSharedSso(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        var keys = config["Sso:Keys"] ?? throw new InvalidOperationException("Set Sso__Keys.");
        if (!Path.IsPathFullyQualified(keys))
            throw new InvalidOperationException("Use an absolute key directory.");

        builder.Services.AddDataProtection()
            .SetApplicationName("27-sso")
            .PersistKeysToFileSystem(new DirectoryInfo(keys));

        var connection = config.GetConnectionString("Accounts")
            ?? throw new InvalidOperationException("Set ConnectionStrings__Accounts.");
        builder.Services.AddDbContext<Accounts>(db =>
        {
            if (builder.Environment.IsDevelopment() && config.GetValue<bool>("Sso:Sqlite"))
                db.UseSqlite(connection);
            else
                db.UseSqlServer(connection);
        });
        builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
        {
            options.Password.RequiredLength = 12;
            options.Lockout.MaxFailedAccessAttempts = 5;
        }).AddEntityFrameworkStores<Accounts>().AddDefaultTokenProviders();
        // Refresh role claims from the shared database on each authenticated request.
        builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Secure-27.Sso";
            options.Cookie.Domain = config["Sso:Domain"];
            options.Cookie.Path = "/";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromDays(30);
            options.SlidingExpiration = false;
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.Redirect(config["Sso:Portal"] ?? "https://localhost:7101/");
                return Task.CompletedTask;
            };
        });
        builder.Services.AddRazorPages();
    }

    public static void RunSharedSso(this WebApplication app)
    {
        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapRazorPages();
        app.Run();
    }
}
