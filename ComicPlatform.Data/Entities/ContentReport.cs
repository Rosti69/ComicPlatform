using System.ComponentModel.DataAnnotations;

namespace ComicPlatform.Data.Entities;

public class ContentReport
{
    public int Id { get; set; }

    [Required]
    [MaxLength(30)]
    public string TargetType { get; set; } = "Comic";

    public int TargetId { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(450)]
    public string? ReporterId { get; set; }
    public AppUser? Reporter { get; set; }

    [MaxLength(450)]
    public string? ModeratorId { get; set; }
    public AppUser? Moderator { get; set; }

    public bool IsResolved { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}
