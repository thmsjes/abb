namespace ABB_API_plateform.DTOs
{
    public class TaskTimeLogDTOs
    {
        public sealed class TaskTimeLog
        {
            public long TaskTimeLogId { get; set; }
            public int PropertyId { get; set; }
            public DateTime StartedAt { get; set; }
            public DateTime? EndedAt { get; set; }
            public string Description { get; set; } = string.Empty;
            public int TotalSeconds { get; set; }
            public DateTime DateTimeInserted { get; set; }
            public DateTime? UpdatedAt { get; set; }

            public TimeSpan TotalTimeWorked => TimeSpan.FromSeconds(TotalSeconds);
        }


        public sealed class CreateTaskTimeLogRequest
        {
            public int PropertyId { get; set; }
            public DateTime StartedAt { get; set; }
            public string Description { get; set; } = string.Empty;
        }
        public sealed class UpdateTaskTimeLogResponse
        {
            public long TaskTimeLogId { get; set; }
            public int PropertyId { get; set; }
            public DateTime StartedAt { get; set; }
            public DateTime? EndedAt { get; set; }
            public string Description { get; set; } = string.Empty;
            public int TotalSeconds { get; set; }
            public TimeSpan TotalTimeWorked { get; set; }
            public DateTime? UpdatedAt { get; set; }
            public bool IsCompleted { get; set; }
            public string StatusMessage { get; set; } = string.Empty;
        }

        public sealed class UpdateTaskTimeLogRequest
        {
            public int? PropertyId { get; set; }
            public DateTime? StartedAt { get; set; }
            public DateTime? EndedAt { get; set; }
            public string? Description { get; set; }
        }
    }
}
