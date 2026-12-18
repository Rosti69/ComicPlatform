
using System.ComponentModel.DataAnnotations;
using ComicPlatform.Data.Entities;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ComicPlatform.Web.ViewModels;

public class ComicViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Заглавието е задължително.")]
    [StringLength(150, ErrorMessage = "Заглавието не може да бъде над 150 символа.")]
    [Display(Name = "Заглавие")]
    public string Title { get; set; } = string.Empty;

    [StringLength(3000)]
    [Display(Name = "Описание")]
    public string Description { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "URL на корицата")]
    public string? CoverImageUrl { get; set; }

    [Display(Name = "Статус")]
    public ComicStatus Status { get; set; } = ComicStatus.Draft;

    public List<int> GenreIds { get; set; } = [];
    public List<int> TagIds { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SelectListItem> AvailableGenres { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SelectListItem> AvailableTags { get; set; } = [];
}
