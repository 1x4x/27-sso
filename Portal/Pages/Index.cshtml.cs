using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Portal;

public class IndexModel(IConfiguration config, UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn) : PageModel
{
    public string Reports => config["Sso:Reports"] ?? "https://localhost:7102/";

    public async Task<IActionResult> OnPostAsync(string username, string password, bool remember)
    {
        if (!ModelState.IsValid) return Page();
        var result = await signIn.PasswordSignInAsync(username, password, remember, lockoutOnFailure: true);
        if (result.Succeeded) return Redirect(Reports);
        ModelState.AddModelError("", "Sign-in failed. Check your credentials or try again later.");
        return Page();
    }

    public async Task<IActionResult> OnPostRegisterAsync(string username, string password)
    {
        if (!ModelState.IsValid) return Page();
        var user = new IdentityUser(username);
        var result = await users.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await signIn.SignInAsync(user, isPersistent: false);
            return Redirect(Reports);
        }
        foreach (var error in result.Errors)
            ModelState.AddModelError("", error.Description);
        return Page();
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await signIn.SignOutAsync();
        return RedirectToPage();
    }
}
