using Microsoft.AspNetCore.DataProtection;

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

        builder.Services.AddAuthentication("SharedCookie").AddCookie("SharedCookie", options =>
        {
            options.Cookie.Name = "__Secure-27.Sso";
            options.Cookie.Domain = config["Sso:Domain"];
            options.Cookie.Path = "/";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromDays(30);
            options.SlidingExpiration = false;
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
