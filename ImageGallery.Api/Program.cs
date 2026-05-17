using DotNetEnv;

static void LoadDotEnvIfPresent()
{
    var environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
    if (!string.Equals(environmentName, Environments.Development, StringComparison.OrdinalIgnoreCase))
    {
        return;
    }

    var currentDir = Directory.GetCurrentDirectory();
    for (var depth = 0; depth < 6; depth++)
    {
        var candidate = Path.Combine(currentDir, ".env");
        if (File.Exists(candidate))
        {
            try
            {
                Env.Load(candidate);
            }
            catch
            {
            }

            return;
        }

        var parent = Directory.GetParent(currentDir);
        if (parent is null)
        {
            return;
        }

        currentDir = parent.FullName;
    }
}

LoadDotEnvIfPresent();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<ImageGallery.Api.Services.BlobService>();

var blobConnectionString = Environment.GetEnvironmentVariable("AZURE_BLOB_STORAGE_CONNECTION_STRING");
if (!string.IsNullOrWhiteSpace(blobConnectionString))
{
    builder.Configuration["AzureBlobStorage:ConnectionString"] = blobConnectionString;
}

var blobContainerName = Environment.GetEnvironmentVariable("AZURE_BLOB_STORAGE_CONTAINER_NAME");
if (!string.IsNullOrWhiteSpace(blobContainerName))
{
    builder.Configuration["AzureBlobStorage:ContainerName"] = blobContainerName;
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();

app.Run();
