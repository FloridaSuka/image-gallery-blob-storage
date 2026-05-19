namespace ImageGallery.Api.Dtos.Images;

public class ImageFileResponse
{
    public Guid Id { get; set; }

    public string BlobName { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public string? ContentType { get; set; }

    public long SizeInBytes { get; set; }

    public DateTime UploadedAtUtc { get; set; }

    public bool IsPublic { get; set; }

    public string? OwnerEmail { get; set; }
}
