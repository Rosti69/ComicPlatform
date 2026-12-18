using ComicPlatform.Data.Entities;
using ComicPlatform.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ComicPlatform.Web.Controllers;

[Authorize]
public class ProfilesController : Controller
{
    private readonly UserManager<AppUser> _userManager;

    public ProfilesController(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        return View(new ProfileViewModel
        {
            DisplayName = user.DisplayName,
            Bio = user.Bio,
            IsAuthor = await _userManager.IsInRoleAsync(user, "Author")
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProfileViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Index", model);

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        user.DisplayName = model.DisplayName.Trim();
        user.Bio = model.Bio?.Trim();
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View("Index", model);
        }

        TempData["SuccessMessage"] = "Профилът е запазен.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BecomeAuthor()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        if (!await _userManager.IsInRoleAsync(user, "Author"))
        {
            var result = await _userManager.AddToRoleAsync(user, "Author");
            if (!result.Succeeded)
                return Problem(string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        TempData["SuccessMessage"] = "Авторският профил е активиран.";
        return RedirectToAction(nameof(Index));
    }
}
