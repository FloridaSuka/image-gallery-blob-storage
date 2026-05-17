using System.ComponentModel.DataAnnotations;

namespace ImageGallery.Api.Models;

public class ImageFile
{
    public Guid Id { get; set; }

    [Required]
    public string BlobName { get; set; } = string.Empty;

    [Required]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required]
    public string Url { get; set; } = string.Empty;

    public string? ContentType { get; set; }

    public long SizeInBytes { get; set; }

    public DateTime UploadedAtUtc { get; set; }

    public bool IsPublic { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }
}
