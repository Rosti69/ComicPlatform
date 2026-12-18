using System.ComponentModel.DataAnnotations;
using ComicPlatform.Data.Entities;

namespace ComicPlatform.Web.ViewModels;

public class ComicDetailsViewModel
{
    public Comic Comic { get; set; } = null!;
    public ReviewViewModel Review { get; set; } = new();
    public bool IsInLibrary { get; init; }
}

public class ReviewViewModel
{
    [Range(1, 5, ErrorMessage = "Избери оценка от 1 до 5.")]
    public int Rating { get; set; } = 5;

    [Required(ErrorMessage = "Напиши кратък отзив.")]
    [StringLength(2000)]
    public string Comment { get; set; } = string.Empty;
}
