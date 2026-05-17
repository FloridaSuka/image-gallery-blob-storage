using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImageGallery.Api.Data;
using ImageGallery.Api.Dtos.Images;
using ImageGallery.Api.Models;
using ImageGallery.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImageGallery.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ImagesController : ControllerBase
{
    private readonly BlobService _blobService;
    private readonly AppDbContext _dbContext;

    public ImagesController(BlobService blobService, AppDbContext dbContext)
    {
        _blobService = blobService;
        _dbContext = dbContext;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded.");
        }

        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var originalFileName = Path.GetFileName(file.FileName);
        var blobName = $"{userId}/{Guid.NewGuid():N}_{originalFileName}";
        var imageUrl = await _blobService.UploadAsync(file, blobName);

        var imageFile = new ImageFile
        {
            Id = Guid.NewGuid(),
            BlobName = blobName,
            OriginalFileName = originalFileName,
            Url = imageUrl,
            ContentType = file.ContentType,
            SizeInBytes = file.Length,
            UploadedAtUtc = DateTime.UtcNow,
            UserId = userId
        };

        _dbContext.ImageFiles.Add(imageFile);
        await _dbContext.SaveChangesAsync();

        return Ok(ToResponse(imageFile));
    }

    [HttpGet]
    public async Task<IActionResult> GetImages()
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var images = await _dbContext.ImageFiles
            .AsNoTracking()
            .Where(image => image.UserId == userId)
            .OrderByDescending(image => image.UploadedAtUtc)
            .Select(image => ToResponse(image))
            .ToListAsync();

        return Ok(images);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteImage(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var image = await _dbContext.ImageFiles
            .FirstOrDefaultAsync(image => image.Id == id && image.UserId == userId);

        if (image is null)
        {
            return NotFound(new { message = "Image not found." });
        }

        await _blobService.DeleteAsync(image.BlobName);

        _dbContext.ImageFiles.Remove(image);
        await _dbContext.SaveChangesAsync();

        return Ok(new { message = "Image deleted successfully." });
    }

    private string? GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
    }

    private static ImageFileResponse ToResponse(ImageFile image)
    {
        return new ImageFileResponse
        {
            Id = image.Id,
            BlobName = image.BlobName,
            OriginalFileName = image.OriginalFileName,
            Url = image.Url,
            ContentType = image.ContentType,
            SizeInBytes = image.SizeInBytes,
            UploadedAtUtc = image.UploadedAtUtc
        };
    }
}
