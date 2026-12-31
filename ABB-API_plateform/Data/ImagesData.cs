using ABB_API_plateform.DTOs;
using Dapper;
using Microsoft.Data.SqlClient;
using static ABB_API_plateform.DTOs.ImagesDTOs;

namespace ABB_API_plateform.Data
{
    public class ImagesData
    {
        private readonly string _connectionString;

        public ImagesData(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing DefaultConnection string.");
        }

        public async Task<ImagesDTOs.ImageResponse?> InsertAsync(ImageRecord record)
        {
            const string sql = """
            INSERT INTO dbo.Images
                (ImageGuid, PropertyId, Name, ImageType, ContentType, Extension, FilePath, ImageUrl, ReservationId)
            OUTPUT
                INSERTED.ImageGuid,
                INSERTED.PropertyId,
                INSERTED.Name,
                INSERTED.ImageType,
                INSERTED.ContentType,
                INSERTED.ImageUrl,
                INSERTED.ReservationId,
                INSERTED.CreatedAt
            VALUES
                (@ImageGuid, @PropertyId, @Name, @ImageType, @ContentType, @Extension, @FilePath, @ImageUrl, @ReservationId);
            """;

            try
            {
                await using var conn = new SqlConnection(_connectionString);
                return await conn.QuerySingleAsync<ImagesDTOs.ImageResponse>(sql, record);
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                return null;
            }
        }

        public async Task<ImageRecord?> GetByGuidAsync(Guid imageGuid)
        {
            const string sql = """
            SELECT Id, ImageGuid, PropertyId, Name, ImageType, ContentType, Extension, FilePath, ImageUrl, ReservationId, CreatedAt
            FROM dbo.Images
            WHERE ImageGuid = @ImageGuid;
            """;

            await using var conn = new SqlConnection(_connectionString);
            return await conn.QuerySingleOrDefaultAsync<ImageRecord>(sql, new { ImageGuid = imageGuid });
        }

        public async Task<IEnumerable<ImagesDTOs.ImageResponse>> GetByPropertyAsync(int propertyId, string? imageType = null)
        {
            const string sql = """
            SELECT ImageGuid, PropertyId, Name, ImageType, ContentType, ImageUrl, ReservationId, CreatedAt
            FROM dbo.Images
            WHERE PropertyId = @PropertyId
              AND (@ImageType IS NULL OR ImageType = @ImageType)
            ORDER BY CreatedAt ASC, Id ASC;
            """;

            await using var conn = new SqlConnection(_connectionString);
            return await conn.QueryAsync<ImagesDTOs.ImageResponse>(sql, new
            {
                PropertyId = propertyId,
                ImageType = string.IsNullOrWhiteSpace(imageType) ? null : imageType.Trim()
            });
        }

        public async Task<ImageRecord?> DeleteByGuidAsync(Guid imageGuid)
        {
            const string sql = """
            DELETE FROM dbo.Images
            OUTPUT
                DELETED.Id,
                DELETED.ImageGuid,
                DELETED.PropertyId,
                DELETED.Name,
                DELETED.ImageType,
                DELETED.ContentType,
                DELETED.Extension,
                DELETED.FilePath,
                DELETED.ImageUrl,
                DELETED.ReservationId,
                DELETED.CreatedAt
            WHERE ImageGuid = @ImageGuid;
            """;

            await using var conn = new SqlConnection(_connectionString);
            return await conn.QuerySingleOrDefaultAsync<ImageRecord>(sql, new { ImageGuid = imageGuid });
        }

        public async Task<(ImageResponse? Inserted, string? OldFilePath, bool OldNotFound)> ReplaceAsync(
            ImageRecord newRecord,
            Guid existingImageGuid)
        {
            const string insertSql = """
            INSERT INTO dbo.Images
                (ImageGuid, PropertyId, Name, ImageType, ContentType, Extension, FilePath, ImageUrl, ReservationId)
            OUTPUT
                INSERTED.ImageGuid,
                INSERTED.PropertyId,
                INSERTED.Name,
                INSERTED.ImageType,
                INSERTED.ContentType,
                INSERTED.ImageUrl,
                INSERTED.ReservationId,
                INSERTED.CreatedAt
            VALUES
                (@ImageGuid, @PropertyId, @Name, @ImageType, @ContentType, @Extension, @FilePath, @ImageUrl, @ReservationId);
            """;

            const string deleteOldSql = """
            DELETE FROM dbo.Images
            OUTPUT DELETED.FilePath
            WHERE ImageGuid = @ExistingImageGuid;
            """;

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();

            ImageResponse? inserted;
            try
            {
                inserted = await conn.QuerySingleAsync<ImageResponse>(insertSql, newRecord, tx);
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                await tx.RollbackAsync();
                return (null, null, false);
            }

            string? oldFilePath = null;
            var oldNotFound = false;

            if (existingImageGuid != Guid.Empty)
            {
                oldFilePath = await conn.QuerySingleOrDefaultAsync<string>(
                    deleteOldSql,
                    new { ExistingImageGuid = existingImageGuid },
                    tx);

                if (oldFilePath is null)
                    oldNotFound = true;
            }

            await tx.CommitAsync();
            return (inserted, oldFilePath, oldNotFound);
        }
    }
}