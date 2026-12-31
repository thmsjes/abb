namespace ABB_API_plateform.DTOs
{
    public class ImagesDTOs
    {
        public class ImageRecord
        {
            public int Id { get; set; }
            public Guid ImageGuid { get; set; }
            public int PropertyId { get; set; }
            public string Name { get; set; } = string.Empty;
            public string ImageType { get; set; } = string.Empty;
            public string ContentType { get; set; } = string.Empty;
            public string Extension { get; set; } = string.Empty;
            public string FilePath { get; set; } = string.Empty;
            public string ImageUrl { get; set; } = string.Empty;
            public int? ReservationId { get; set; }
            public DateTime CreatedAt { get; set; }
        }

        public class UploadImageRequest
        {
            public IFormFile File { get; set; } = null!;
            public string Name { get; set; } = string.Empty;
            public string ImageType { get; set; } = string.Empty;
            public int PropertyId { get; set; }
            public Guid ImageGuid { get; set; }
            public int? ReservationId { get; set; }
        }

        public class ImageResponse
        {
            public Guid ImageGuid { get; set; }
            public int PropertyId { get; set; }
            public string Name { get; set; } = string.Empty;
            public string ImageType { get; set; } = string.Empty;
            public string ContentType { get; set; } = string.Empty;
            public string ImageUrl { get; set; } = string.Empty;
            public DateTime CreatedAt { get; set; }
            public int? ReservationId { get; set; }
          }

        public record ImageUploadResult(bool Success, ImageResponse? Record, string? Error );
    }
}