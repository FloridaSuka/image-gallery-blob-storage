using Azure.Storage.Blobs;

namespace ImageGallery.Api.Services;

public class BlobService
{
    private readonly BlobContainerClient _containerClient;

    public BlobService(IConfiguration configuration)
    {
        var connectionString = GetSetting(
            configuration,
            "AzureBlobStorage:ConnectionString",
            "AZURE_BLOB_STORAGE_CONNECTION_STRING",
            "AZURE_STORAGE_CONNECTION_STRING");

        var containerName = GetSetting(
            configuration,
            "AzureBlobStorage:ContainerName",
            "AZURE_BLOB_STORAGE_CONTAINER_NAME",
            "AZURE_CONTAINER_NAME");

        if (string.IsNullOrWhiteSpace(connectionString) || string.IsNullOrWhiteSpace(containerName))
        {
            throw new InvalidOperationException(
                "Azure Blob Storage is not configured. Set the connection string and container name in configuration or environment variables.");
        }

        _containerClient =
            new BlobContainerClient(connectionString, containerName);
    }

    public async Task<string> UploadAsync(IFormFile file)
    {
        await EnsureContainerExistsAsync();

        var blobClient =
            _containerClient.GetBlobClient(file.FileName);

        using var stream = file.OpenReadStream();

        await blobClient.UploadAsync(stream, overwrite: true);

        return blobClient.Uri.ToString();
    }

    public async Task<List<string>> GetAllAsync()
    {
        await EnsureContainerExistsAsync();

        var images = new List<string>();

        await foreach (var blobItem in _containerClient.GetBlobsAsync())
        {
            var blobClient =
                _containerClient.GetBlobClient(blobItem.Name);

            images.Add(blobClient.Uri.ToString());
        }

        return images;
    }

    public async Task DeleteAsync(string fileName)
    {
        await EnsureContainerExistsAsync();

        var blobClient =
            _containerClient.GetBlobClient(fileName);

        await blobClient.DeleteIfExistsAsync();
    }

    public async Task<(Stream Content, string ContentType)> DownloadAsync(string fileName)
    {
        await EnsureContainerExistsAsync();

        var blobClient =
            _containerClient.GetBlobClient(fileName);

        var exists = await blobClient.ExistsAsync();
        if (!exists.Value)
        {
            throw new FileNotFoundException("The requested image was not found.", fileName);
        }

        var download = await blobClient.DownloadStreamingAsync();
        var contentType = download.Value.Details.ContentType;

        return (
            download.Value.Content,
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
    }

    private static string? GetSetting(
        IConfiguration configuration,
        string configurationKey,
        params string[] environmentVariableNames)
    {
        foreach (var environmentVariableName in environmentVariableNames)
        {
            var environmentValue = Environment.GetEnvironmentVariable(environmentVariableName);
            if (!string.IsNullOrWhiteSpace(environmentValue))
            {
                return environmentValue;
            }
        }

        var configurationValue = configuration[configurationKey];
        if (!string.IsNullOrWhiteSpace(configurationValue))
        {
            return configurationValue;
        }

        return null;
    }

    private async Task EnsureContainerExistsAsync()
    {
        await _containerClient.CreateIfNotExistsAsync();
    }
}
