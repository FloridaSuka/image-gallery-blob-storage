namespace ImageGallery.Api.Dtos.Images;

public class PublicImagesResponse
{
    public List<ImageFileResponse> Items { get; set; } = [];

    public int NextSkip { get; set; }

    public bool HasMore { get; set; }
}
