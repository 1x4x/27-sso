using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddSharedSso();
var app = builder.Build();

if (args.Contains("--schema"))
{
    using var scope = app.Services.CreateScope();
    Console.WriteLine(scope.ServiceProvider.GetRequiredService<Accounts>().Database.GenerateCreateScript());
    return;
}

if (args.Contains("--initialize"))
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    await services.GetRequiredService<Accounts>().Database.EnsureCreatedAsync();
    var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { "Admin", "Reporter" })
        if (!await roles.RoleExistsAsync(role))
            Check(await roles.CreateAsync(new IdentityRole(role)));

    if (app.Configuration["BootstrapPassword"] is { } password)
    {
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var admin = new IdentityUser("admin");
        // Never promote an existing registration based on its name.
        Check(await users.CreateAsync(admin, password));
        Check(await users.AddToRoleAsync(admin, "Admin"));
    }
    return;
}

app.RunSharedSso();

static void Check(IdentityResult result)
{
    if (!result.Succeeded)
        throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Code)));
}
