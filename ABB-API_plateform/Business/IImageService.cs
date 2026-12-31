using ABB_API_plateform.Data;
using ABB_API_plateform.DTOs;
using static ABB_API_plateform.DTOs.ImagesDTOs;

namespace ABB_API_plateform.Business
{
    public interface IImageService
    {
        Task<ImageUploadResult> UploadAsync(UploadImageRequest request);
        Task<ImageUploadResult> ReplaceAsync(Guid existingImageGuid, UploadImageRequest request);
        Task<bool> DeleteAsync(Guid imageGuid);
    }

    public class ImagesService : IImageService
    {
        private readonly ImagesData _imagesData;
        private readonly string _rootPath;
        private readonly string _publicBaseUrl;
        private readonly long _maxFileSizeBytes;
        private readonly ILogger<ImagesService> _logger;

        private static readonly Dictionary<string, string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" },
            { ".png", "image/png" }
        };

        public ImagesService(
            ImagesData imagesData,
            IConfiguration config,
            ILogger<ImagesService> logger)
        {
            _imagesData = imagesData;
            _rootPath = config["ImageStorage:RootPath"]
                ?? throw new InvalidOperationException("Missing ImageStorage:RootPath.");
            _publicBaseUrl = (config["ImageStorage:PublicBaseUrl"] ?? string.Empty).TrimEnd('/');
            _maxFileSizeBytes = config.GetValue<long>("ImageStorage:MaxFileSizeBytes", 10 * 1024 * 1024);
            _logger = logger;
        }

        public async Task<ImageUploadResult> UploadAsync(UploadImageRequest request)
        {
            var validationError = ValidateRequest(request, out var extension, out var contentType);
            if (validationError is not null)
                return new ImageUploadResult(false, null, validationError);

            var fullFilePath = BuildFilePath(request.PropertyId, request.ImageGuid, extension);

            var record = new ImageRecord
            {
                ImageGuid = request.ImageGuid,
                PropertyId = request.PropertyId,
                Name = request.Name.Trim(),
                ImageType = request.ImageType.Trim(),
                ContentType = contentType,
                Extension = extension,
                FilePath = fullFilePath,
                ImageUrl = $"{_publicBaseUrl}/{request.ImageGuid}",
                ReservationId = request.ReservationId
            };

            await WriteFileAsync(request.File, fullFilePath);

            try
            {
                var saved = await _imagesData.InsertAsync(record);
                if (saved is null)
                {
                    TryDeleteFile(fullFilePath, request.ImageGuid, "duplicate GUID rollback");
                    return new ImageUploadResult(false, null, "An image with this GUID already exists.");
                }

                return new ImageUploadResult(true, saved, null);
            }
            catch
            {
                TryDeleteFile(fullFilePath, request.ImageGuid, "failed insert rollback");
                throw;
            }
        }

        public async Task<ImageUploadResult> ReplaceAsync(Guid existingImageGuid, UploadImageRequest request)
        {
            var validationError = ValidateRequest(request, out var extension, out var contentType, requireNonEmptyGuid: false);
            if (validationError is not null)
                return new ImageUploadResult(false, null, validationError);

            // Always generate a fresh GUID so callers cannot trigger a third-GUID collision or stale cache hit.
            var newImageGuid = Guid.NewGuid();
            var fullFilePath = BuildFilePath(request.PropertyId, newImageGuid, extension);

            var record = new ImageRecord
            {
                ImageGuid = newImageGuid,
                PropertyId = request.PropertyId,
                Name = request.Name.Trim(),
                ImageType = request.ImageType.Trim(),
                ContentType = contentType,
                Extension = extension,
                FilePath = fullFilePath,
                ImageUrl = $"{_publicBaseUrl}/{newImageGuid}",
                ReservationId = request.ReservationId
            };

            await WriteFileAsync(request.File, fullFilePath);

            try
            {
                var (inserted, oldFilePath, oldNotFound) = await _imagesData.ReplaceAsync(record, existingImageGuid);
                if (inserted is null)
                {
                    TryDeleteFile(fullFilePath, newImageGuid, "replacement insert collision rollback");
                    return new ImageUploadResult(false, null, "An image with this GUID already exists.");
                }

                if (oldNotFound)
                {
                    _logger.LogWarning(
                        "Replaced image slot with {NewGuid}, but no existing row was found for {OldGuid}.",
                        newImageGuid,
                        existingImageGuid);
                }

                if (!string.IsNullOrWhiteSpace(oldFilePath))
                {
                    TryDeleteFile(oldFilePath, existingImageGuid, "post-replace old file cleanup");
                }

                return new ImageUploadResult(true, inserted, null);
            }
            catch
            {
                TryDeleteFile(fullFilePath, newImageGuid, "failed replacement rollback");
                throw;
            }
        }

        public async Task<bool> DeleteAsync(Guid imageGuid)
        {
            var deleted = await _imagesData.DeleteByGuidAsync(imageGuid);
            if (deleted is null)
                return false;

            TryDeleteFile(deleted.FilePath, imageGuid, "delete cleanup");
            return true;
        }

        private string BuildFilePath(int propertyId, Guid imageGuid, string extension)
        {
            var folder = Path.Combine(_rootPath, propertyId.ToString());
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, $"{imageGuid}{extension}");
        }

        private static async Task WriteFileAsync(IFormFile file, string fullFilePath)
        {
            await using var stream = new FileStream(fullFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
            await file.CopyToAsync(stream);
        }

        private string? ValidateRequest(
            UploadImageRequest request,
            out string extension,
            out string contentType,
            bool requireNonEmptyGuid = true)
        {
            extension = string.Empty;
            contentType = string.Empty;

            if (request.File is null || request.File.Length == 0)
                return "Image file is required.";
            if (request.File.Length > _maxFileSizeBytes)
                return $"File exceeds the maximum allowed size of {_maxFileSizeBytes / (1024 * 1024)} MB.";
            if (requireNonEmptyGuid && request.ImageGuid == Guid.Empty)
                return "A valid ImageGuid is required.";
            if (request.PropertyId <= 0)
                return "A valid PropertyId is required.";
            if (string.IsNullOrWhiteSpace(request.Name))
                return "Name is required.";
            if (string.IsNullOrWhiteSpace(request.ImageType))
                return "ImageType is required.";

            extension = Path.GetExtension(request.File.FileName).ToLowerInvariant();
            if (!AllowedExtensions.TryGetValue(extension, out contentType!))
                return "Only .jpg, .jpeg, and .png files are allowed.";

            return null;
        }

        private void TryDeleteFile(string? path, Guid imageGuid, string reason)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;

            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to delete file '{FilePath}' for image {ImageGuid} during {Reason}.",
                    path,
                    imageGuid,
                    reason);
            }
        }
    }
}