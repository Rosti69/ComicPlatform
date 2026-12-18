using System.ComponentModel.DataAnnotations;

namespace ComicPlatform.Web.ViewModels;

public class ReportViewModel
{
    [Required]
    [StringLength(30)]
    public string TargetType { get; set; } = "Comic";

    [Range(1, int.MaxValue)]
    public int TargetId { get; set; }

    [Required(ErrorMessage = "Посочи причина за сигнала.")]
    [StringLength(1000)]
    public string Reason { get; set; } = string.Empty;
}
