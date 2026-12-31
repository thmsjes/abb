using System.ComponentModel.DataAnnotations;

namespace ABB_API_plateform.DTOs
{
    public class ReconciliationDTOS
    {
        public class ReconciliationRequestDTO
        {
            [Required]
            public int PropertyId { get; set; }

            [Range(1, 12)]
            public int? Month { get; set; }

            [Required]
            [Range(1000, 9999)]
            public int Year { get; set; }
        }
    }
    public class ReconciliationResponseDTO
    {
        public int PropertyId { get; set; }
        public int Year { get; set; }
        public int? Month { get; set; }

        public ExpensesSummaryDTO Expenses { get; set; } = new();
        public MileageSummaryDTO Mileages { get; set; } = new();
        public TimeLogsSummaryDTO TimeLogs { get; set; } = new();
    }

    public class ExpensesSummaryDTO
    {
        public decimal GrandTotal { get; set; }
        public Dictionary<string, ExpenseCategoryGroupDTO> ByCategory { get; set; } = new();
    }

    public class ExpenseCategoryGroupDTO
    {
        public string Category { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public List<ExpenseItemDTO> Records { get; set; } = new();
    }

    public class ExpenseItemDTO
    {
        public int Id { get; set; }
        public string Date { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class MileageSummaryDTO
    {
        public decimal Total { get; set; }
        public List<MileageItemDTO> Records { get; set; } = new();
    }

    public class MileageItemDTO
    {
        public string Date { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class TimeLogsSummaryDTO
    {
        public string TotalTimeWorked { get; set; } = "00:00:00";
        public double TotalHours { get; set; }
        public List<TimeLogItemDTO> Records { get; set; } = new();
    }

    public class TimeLogItemDTO
    {
        public string Date { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string TotalTimeWorked { get; set; } = "00:00:00";
    }

    public class ExpenseApiResponseDTO
    {
        public bool IsSuccess { get; set; }
        public string? Message { get; set; }
        public List<ExpenseApiRecordDTO> Expenses { get; set; } = new();
    }

    public class ExpenseApiRecordDTO
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Date { get; set; } = string.Empty;
        public string? Category { get; set; }
        public int PropertyId { get; set; }
    }

    public class MileageApiResponseDTO
    {
        public bool IsSuccess { get; set; }
        public string? Message { get; set; }
        public List<MileageApiRecordDTO> Mileages { get; set; } = new();
    }

    public class MileageApiRecordDTO
    {
        public int Id { get; set; }
        public decimal Mileage { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public int PropertyId { get; set; }
    }

    public class TimeLogApiRecordDTO
    {
        public int TaskTimeLogId { get; set; }
        public int PropertyId { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public string Description { get; set; } = string.Empty;
        public int TotalSeconds { get; set; }
        public string TotalTimeWorked { get; set; } = "00:00:00";
    }
}
