using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;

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

    public async Task<string> UploadAsync(IFormFile file, string blobName)
    {
        await EnsureContainerExistsAsync();

        var blobClient =
            _containerClient.GetBlobClient(blobName);

        using var stream = file.OpenReadStream();

        var uploadOptions = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders
            {
                ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                    ? "application/octet-stream"
                    : file.ContentType
            }
        };

        await blobClient.UploadAsync(stream, uploadOptions);

        return blobClient.Uri.ToString();
    }

    public async Task DeleteAsync(string blobName)
    {
        await EnsureContainerExistsAsync();

        var blobClient =
            _containerClient.GetBlobClient(blobName);

        await blobClient.DeleteIfExistsAsync();
    }

    public async Task<List<BlobItem>> ListBlobsAsync(string prefix)
    {
        await EnsureContainerExistsAsync();

        var blobs = new List<BlobItem>();

        await foreach (var blob in _containerClient.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, default))
        {
            blobs.Add(blob);
        }

        return blobs;
    }

    public string GetReadUrl(string blobName, TimeSpan? lifetime = null)
    {
        var blobClient =
            _containerClient.GetBlobClient(blobName);

        if (!blobClient.CanGenerateSasUri)
        {
            return blobClient.Uri.ToString();
        }

        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = _containerClient.Name,
            BlobName = blobName,
            Resource = "b",
            ExpiresOn = DateTimeOffset.UtcNow.Add(lifetime ?? TimeSpan.FromMinutes(15))
        };

        sasBuilder.SetPermissions(BlobSasPermissions.Read);

        return blobClient.GenerateSasUri(sasBuilder).ToString();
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
