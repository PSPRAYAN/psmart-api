
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace PersonalApp.Services
{
    public class AzureBlobStorageService
    {
        private readonly BlobContainerClient _container;

        public AzureBlobStorageService(
            IConfiguration configuration)
        {
            string connectionString =
                configuration["AzureBlobStorage:ConnectionString"]
                ?? throw new InvalidOperationException(
                    "Azure Blob connection string is missing.");

            string containerName =
                configuration["AzureBlobStorage:ContainerName"]
                ?? "product-reviews";

            var blobServiceClient =
                new BlobServiceClient(connectionString);

            _container =
                blobServiceClient.GetBlobContainerClient(
                    containerName);
        }

        public async Task<string> UploadReviewImageAsync(
            IFormFile file)
        {
            string extension =
                Path.GetExtension(file.FileName).ToLowerInvariant();

            string blobName =
                $"reviews/{Guid.NewGuid():N}{extension}";

            BlobClient blobClient =
                _container.GetBlobClient(blobName);

            await using var stream = file.OpenReadStream();

            await blobClient.UploadAsync(
                stream,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders
                    {
                        ContentType = file.ContentType
                    }
                });

            return blobClient.Uri.ToString();
        }

        public async Task DeleteReviewImageAsync(string imageUrl)
        {
            if (Uri.TryCreate(
                imageUrl,
                UriKind.Absolute,
                out var uri))
            {
                string blobName =
                    Uri.UnescapeDataString(
                        uri.AbsolutePath
                            .Split(
                                _container.Name + "/",
                                StringSplitOptions.None)
                            .Last());

                await _container
                    .GetBlobClient(blobName)
                    .DeleteIfExistsAsync();
            }
        }
    }
}
