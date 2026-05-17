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
    private const int MaxPublicImagesPerUser = 5;
    private const int PublicPageSize = 10;

    private readonly BlobService _blobService;
    private readonly AppDbContext _dbContext;

    public ImagesController(BlobService blobService, AppDbContext dbContext)
    {
        _blobService = blobService;
        _dbContext = dbContext;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload([FromForm] UploadImageRequest request)
    {
        if (request.File == null || request.File.Length == 0)
        {
            return BadRequest("No file uploaded.");
        }

        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        if (request.IsPublic)
        {
            var publicImagesCount = await _dbContext.ImageFiles
                .CountAsync(image => image.UserId == userId && image.IsPublic);

            if (publicImagesCount >= MaxPublicImagesPerUser)
            {
                return BadRequest(new
                {
                    message = $"You can only have {MaxPublicImagesPerUser} public images at a time."
                });
            }
        }

        var originalFileName = Path.GetFileName(request.File.FileName);
        var blobName = $"{userId}/{Guid.NewGuid():N}_{originalFileName}";
        var imageUrl = await _blobService.UploadAsync(request.File, blobName);

        var imageFile = new ImageFile
        {
            Id = Guid.NewGuid(),
            BlobName = blobName,
            OriginalFileName = originalFileName,
            Url = imageUrl,
            ContentType = request.File.ContentType,
            SizeInBytes = request.File.Length,
            UploadedAtUtc = DateTime.UtcNow,
            IsPublic = request.IsPublic,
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
            .ToListAsync();

        return Ok(images.Select(ToResponse));
    }

    [HttpGet("public")]
    public async Task<IActionResult> GetPublicImages([FromQuery] int skip = 0, [FromQuery] int take = PublicPageSize)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        skip = Math.Max(0, skip);
        take = PublicPageSize;

        var publicImages = await _dbContext.ImageFiles
            .AsNoTracking()
            .Include(image => image.User)
            .Where(image => image.IsPublic && image.UserId != userId)
            .OrderByDescending(image => image.UploadedAtUtc)
            .Skip(skip)
            .Take(take + 1)
            .ToListAsync();

        var hasMore = publicImages.Count > take;
        if (hasMore)
        {
            publicImages.RemoveAt(publicImages.Count - 1);
        }

        return Ok(new PublicImagesResponse
        {
            Items = publicImages.Select(ToResponse).ToList(),
            NextSkip = skip + publicImages.Count,
            HasMore = hasMore
        });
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

    private ImageFileResponse ToResponse(ImageFile image)
    {
        return new ImageFileResponse
        {
            Id = image.Id,
            BlobName = image.BlobName,
            OriginalFileName = image.OriginalFileName,
            Url = _blobService.GetReadUrl(image.BlobName),
            ContentType = image.ContentType,
            SizeInBytes = image.SizeInBytes,
            UploadedAtUtc = image.UploadedAtUtc,
            IsPublic = image.IsPublic,
            OwnerEmail = image.User?.Email
        };
    }
}
