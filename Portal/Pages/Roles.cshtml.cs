using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Portal;

[Authorize(Roles = "Admin")]
public class RolesModel(UserManager<IdentityUser> users) : PageModel
{
    public IdentityUser? Account { get; private set; }
    public IList<string> Memberships { get; private set; } = [];

    public async Task OnGetAsync(string? username)
    {
        if (string.IsNullOrWhiteSpace(username)) return;
        Account = await users.FindByNameAsync(username);
        if (Account != null) Memberships = await users.GetRolesAsync(Account);
        else ModelState.AddModelError("", "User not found.");
    }

    public async Task<IActionResult> OnPostAsync(string id, string role, bool grant)
    {
        if (!ModelState.IsValid || role is not ("Admin" or "Reporter")) return BadRequest();
        if (id == users.GetUserId(User)) return Forbid();
        var account = await users.FindByIdAsync(id);
        if (account == null) return NotFound();
        var result = grant ? await users.AddToRoleAsync(account, role)
                           : await users.RemoveFromRoleAsync(account, role);
        if (!result.Succeeded) return BadRequest("Role change failed. Reload the user and retry.");
        return RedirectToPage(new { username = account.UserName });
    }
}
