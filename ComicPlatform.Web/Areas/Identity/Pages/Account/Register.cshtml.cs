using System.ComponentModel.DataAnnotations;
using ComicPlatform.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ComicPlatform.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class RegisterModel : PageModel
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly ILogger<RegisterModel> _logger;
    private readonly IConfiguration _configuration;

    public RegisterModel(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        ILogger<RegisterModel> logger,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
        _configuration = configuration;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string ReturnUrl { get; private set; } = "/";

    public IActionResult OnGet(string? returnUrl = null)
    {
        ReturnUrl = GetLocalReturnUrl(returnUrl);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = GetLocalReturnUrl(returnUrl);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = new AppUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            DisplayName = Input.DisplayName.Trim()
        };

        var result = await _userManager.CreateAsync(user, Input.Password);
        if (result.Succeeded)
        {
            var readerResult = await _userManager.AddToRoleAsync(user, "Reader");
            if (!readerResult.Succeeded)
            {
                var errors = string.Join("; ", readerResult.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Failed to assign the Reader role: {errors}");
            }

            var administratorEmail = _configuration["Admin:Email"];
            if (string.Equals(
                user.Email,
                administratorEmail,
                StringComparison.OrdinalIgnoreCase))
            {
                var roleResult = await _userManager.AddToRoleAsync(user, "Administrator");
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));
                    throw new InvalidOperationException(
                        $"Failed to assign the Administrator role to {user.Email}: {errors}");
                }
            }

            _logger.LogInformation("A new user registered.");
            await _signInManager.SignInAsync(user, isPersistent: false);
            return LocalRedirect(ReturnUrl);
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return Page();
    }

    private string GetLocalReturnUrl(string? returnUrl)
    {
        return Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Content("~/") ?? "/";
    }

    public sealed class InputModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Име за показване")]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

    }
}
