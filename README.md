# Image Gallery (Blob Storage)

ASP.NET Core API + static frontend served from `wwwroot`, with:

- PostgreSQL (EF Core + Identity)
- Azure Blob Storage for image files
- JWT auth

## Prerequisites

- .NET SDK that supports `net10.0`
- PostgreSQL server (local install or container)
- An Azure Storage account + Blob container (or a compatible local emulator)

## Configure environment

This project loads environment variables from a repo-root `.env` file at startup.

1. Create `.env` in the repository root by copying `.env.example`.

2. Fill in values (minimum required):

- `DATABASE_CONNECTION_STRING` (PostgreSQL connection string)
- `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE`
- `AZURE_BLOB_STORAGE_CONNECTION_STRING`
- `AZURE_BLOB_STORAGE_CONTAINER_NAME` (defaults to `images`)

## Create the database

EF Core will create tables, but the PostgreSQL database itself must exist.

Example (psql):

```sql
CREATE DATABASE image_gallery;
```

Make sure your `DATABASE_CONNECTION_STRING` points to that database, e.g.:

```text
Host=localhost;Port=5432;Database=image_gallery;Username=postgres;Password=your_password_here
```

## Install dependencies

From the repository root:

```bash
dotnet restore
```

To run EF Core commands, install the `dotnet-ef` tool (once):

```bash
dotnet tool install --global dotnet-ef --version 10.*
```

## Run migrations (create tables)

From the repository root:

```bash
dotnet ef database update --project ImageGallery.Api --startup-project ImageGallery.Api
```

## Run the app

From the repository root:

```bash
dotnet run --project ImageGallery.Api
```

Development URLs (from launch settings):

- http://localhost:5074
- https://localhost:7077

Swagger is available in Development:

- http://localhost:5074/swagger

## Common EF Core commands

Add a new migration:

```bash
dotnet ef migrations add <MigrationName> --project ImageGallery.Api --startup-project ImageGallery.Api
```

Revert to a previous migration:

```bash
dotnet ef database update <MigrationNameOr0> --project ImageGallery.Api --startup-project ImageGallery.Api
```
