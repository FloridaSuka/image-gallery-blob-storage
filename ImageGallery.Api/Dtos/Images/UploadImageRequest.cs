using System.ComponentModel.DataAnnotations;

namespace ImageGallery.Api.Dtos.Images;

public class UploadImageRequest
{
    [Required]
    public IFormFile? File { get; set; }

    public bool IsPublic { get; set; }
}
