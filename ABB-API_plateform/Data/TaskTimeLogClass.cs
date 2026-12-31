using Dapper;
using Microsoft.Data.SqlClient;
using static ABB_API_plateform.DTOs.TaskTimeLogDTOs;

namespace ABB_API_plateform.Data
{
    public class TaskTimeLogClass
    {
        private readonly string _connectionString;

        public TaskTimeLogClass(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
        }

        private SqlConnection CreateConnection() => new(_connectionString);

        public async Task<long> CreateAsync(CreateTaskTimeLogRequest request)
        {
            const string sql = """
                INSERT INTO dbo.TaskTimeLogs
                (
                    PropertyId,
                    StartedAt,
                    EndedAt,
                    [Description],
                    TotalSeconds,
                    DateTimeInserted
                )
                VALUES
                (
                    @PropertyId,
                    @StartedAt,
                    NULL,
                    @Description,
                    0,
                    SYSUTCDATETIME()
                );

                SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
                """;

            await using var connection = CreateConnection();
            return await connection.ExecuteScalarAsync<long>(sql, new
            {
                request.PropertyId,
                request.StartedAt,
                request.Description
            });
        }

        public async Task<TaskTimeLog?> GetByIdAsync(long id)
        {
            const string sql = """
                SELECT
                    TaskTimeLogId,
                    PropertyId,
                    StartedAt,
                    EndedAt,
                    [Description],
                    TotalSeconds,
                    DateTimeInserted,
                    UpdatedAt
                FROM dbo.TaskTimeLogs
                WHERE TaskTimeLogId = @Id;
                """;

            await using var connection = CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<TaskTimeLog>(sql, new { Id = id });
        }

        public async Task<IReadOnlyList<TaskTimeLog>> GetByPropertyAsync(int propertyId)
        {
            const string sql = """
                SELECT
                    TaskTimeLogId,
                    PropertyId,
                    StartedAt,
                    EndedAt,
                    [Description],
                    TotalSeconds,
                    DateTimeInserted,
                    UpdatedAt
                FROM dbo.TaskTimeLogs
                WHERE PropertyId = @PropertyId
                ORDER BY StartedAt DESC, TaskTimeLogId DESC;
                """;

            await using var connection = CreateConnection();
            var rows = await connection.QueryAsync<TaskTimeLog>(sql, new { PropertyId = propertyId });
            return rows.AsList();
        }

        public async Task<TaskTimeLog?> UpdateAsync(long id, UpdateTaskTimeLogRequest request)
        {
            await using var connection = CreateConnection();
            await connection.OpenAsync();

            const string selectSql = """
        SELECT
            TaskTimeLogId,
            PropertyId,
            StartedAt,
            EndedAt,
            [Description],
            TotalSeconds,
            DateTimeInserted,
            UpdatedAt
        FROM dbo.TaskTimeLogs
        WHERE TaskTimeLogId = @Id;
        """;

            var existing = await connection.QuerySingleOrDefaultAsync<TaskTimeLog>(
                selectSql,
                new { Id = id });

            if (existing is null)
                return null;

            int propertyId = request.PropertyId ?? existing.PropertyId;
            DateTime startedAt = request.StartedAt ?? existing.StartedAt;
            DateTime? endedAt = request.EndedAt ?? existing.EndedAt;
            string description = request.Description ?? existing.Description;

            // Only recalculate when an end time exists (either newly supplied or already on the record).
            int totalSeconds = endedAt.HasValue
                ? CalculateTotalSeconds(startedAt, endedAt.Value)
                : existing.TotalSeconds;

            const string updateSql = """
        UPDATE dbo.TaskTimeLogs
        SET
            PropertyId = @PropertyId,
            StartedAt = @StartedAt,
            EndedAt = @EndedAt,
            [Description] = @Description,
            TotalSeconds = @TotalSeconds,
            UpdatedAt = SYSUTCDATETIME()
        OUTPUT
            INSERTED.TaskTimeLogId,
            INSERTED.PropertyId,
            INSERTED.StartedAt,
            INSERTED.EndedAt,
            INSERTED.[Description],
            INSERTED.TotalSeconds,
            INSERTED.DateTimeInserted,
            INSERTED.UpdatedAt
        WHERE TaskTimeLogId = @Id;
        """;

            return await connection.QuerySingleOrDefaultAsync<TaskTimeLog>(updateSql, new
            {
                Id = id,
                PropertyId = propertyId,
                StartedAt = startedAt,
                EndedAt = endedAt,
                Description = description,
                TotalSeconds = totalSeconds
            });
        }
        public async Task<bool> DeleteAsync(long id)
        {
            const string sql = """
                DELETE FROM dbo.TaskTimeLogs
                WHERE TaskTimeLogId = @Id;
                """;

            await using var connection = CreateConnection();
            int affected = await connection.ExecuteAsync(sql, new { Id = id });
            return affected > 0;
        }

        private static int CalculateTotalSeconds(DateTime startedAt, DateTime? endedAt)
        {
            if (!endedAt.HasValue)
                return 0;

            if (endedAt.Value < startedAt)
                throw new ArgumentException("EndedAt cannot be earlier than StartedAt.");

            return (int)(endedAt.Value - startedAt).TotalSeconds;
        }
    }
}