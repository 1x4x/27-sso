using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Portal;

public class IndexModel(IConfiguration config) : PageModel
{
    public string Reports => config["Sso:Reports"] ?? "https://localhost:7102/";

    public async Task<IActionResult> OnPostAsync(string? password, bool remember)
    {
        if (string.IsNullOrEmpty(password) || password != config["DemoPassword"])
        {
            ModelState.AddModelError("", "Invalid password.");
            return Page();
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "Demo")], "SharedCookie");
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = remember });
        return Redirect(Reports);
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync();
        return RedirectToPage();
    }
}
