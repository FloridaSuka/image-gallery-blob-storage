using ImageGallery.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImageGallery.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ImagesController : ControllerBase
{
    private readonly BlobService _blobService;

    public ImagesController(BlobService blobService)
    {
        _blobService = blobService;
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

    [HttpGet("content/{fileName}")]
    public async Task<IActionResult> GetImageContent(string fileName)
    {
        try
        {
            var result = await _blobService.DownloadAsync(fileName);
            return File(result.Content, result.ContentType);
        }
        catch (FileNotFoundException)
        {
            return NotFound(new { message = "Image not found." });
        }
    }
}
