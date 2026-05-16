using ImageGallery.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageGallery.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ImagesController : ControllerBase
{
    private readonly BlobService _blobService;

    public ImagesController()
    {
        _blobService = new BlobService();
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded.");
        }

        var imageUrl = await _blobService.UploadAsync(file);

        return Ok(new { url = imageUrl });
    }

    [HttpGet]
    public async Task<IActionResult> GetImages()
    {
        var images = await _blobService.GetAllAsync();

        return Ok(images);
    }

    [HttpDelete("{fileName}")]
    public async Task<IActionResult> DeleteImage(string fileName)
    {
        await _blobService.DeleteAsync(fileName);

        return Ok(new { message = "Image deleted successfully." });
    }
}