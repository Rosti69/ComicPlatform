using System.ComponentModel.DataAnnotations;

namespace ComicPlatform.Web.ViewModels;

public class ProfileViewModel
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Име за показване")]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "За мен")]
    public string? Bio { get; set; }

    public bool IsAuthor { get; set; }
}
