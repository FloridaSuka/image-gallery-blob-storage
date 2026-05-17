using Azure.Storage.Blobs;

namespace ImageGallery.Api.Services;

public class BlobService
{
    private readonly BlobContainerClient _containerClient;

    public BlobService()
    {
        DotNetEnv.Env.Load();

        var connectionString =
            Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING");

        var containerName =
            Environment.GetEnvironmentVariable("AZURE_CONTAINER_NAME");

        _containerClient =
            new BlobContainerClient(connectionString, containerName);
    }

    public async Task<string> UploadAsync(IFormFile file, string blobName)
    {
        var blobClient =
            _containerClient.GetBlobClient(blobName);

        using var stream = file.OpenReadStream();

        await blobClient.UploadAsync(stream, overwrite: true);

        return blobClient.Uri.ToString();
    }

    public async Task<List<string>> GetAllAsync()
    {
        var images = new List<string>();

        await foreach (var blobItem in _containerClient.GetBlobsAsync())
        {
            var blobClient =
                _containerClient.GetBlobClient(blobItem.Name);

            images.Add(blobClient.Uri.ToString());
        }

        return images;
    }

    public async Task DeleteAsync(string blobName)
    {
        var blobClient =
            _containerClient.GetBlobClient(blobName);

        await blobClient.DeleteIfExistsAsync();
    }
}
