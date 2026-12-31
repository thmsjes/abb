using Abb.Business;
using ABB_API_plateform.Data;
using ABB_API_plateform.DTOs;
using static Abb.DTOs.TransactionsDTO;
using static ABB_API_plateform.DTOs.ReconciliationDTOS;

namespace ABB_API_plateform.Business
{
    public class Reconciliation
    {
        private readonly ITransactions _transactionsService;
        private readonly TaskTimeLogClass _taskTimeLogClass;
        private readonly ILogger<Reconciliation> _logger;

        public Reconciliation(
            ITransactions transactionsService,
            TaskTimeLogClass taskTimeLogClass,
            ILogger<Reconciliation> logger)
        {
            _transactionsService = transactionsService;
            _taskTimeLogClass = taskTimeLogClass;
            _logger = logger;
        }

        public async Task<ReconciliationResponseDTO> BuildAsync(ReconciliationRequestDTO request)
        {
            var (startDate, endDate) = GetDateRange(request.Year, request.Month);

            ExpensesSummaryDTO expenses;
            MileageSummaryDTO mileages;
            TimeLogsSummaryDTO timeLogs;

            try
            {
                expenses = await GetExpensesAsync(request.PropertyId, startDate, endDate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reconciliation expense query failed for PropertyId={PropertyId}, Range={StartDate}..{EndDate}", request.PropertyId, startDate, endDate);
                expenses = new ExpensesSummaryDTO();
            }

            try
            {
                mileages = await GetMileagesAsync(request.PropertyId, request.Year, request.Month);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reconciliation mileage query failed for PropertyId={PropertyId}, Year={Year}, Month={Month}", request.PropertyId, request.Year, request.Month);
                mileages = new MileageSummaryDTO();
            }

            try
            {
                timeLogs = await GetTimeLogsAsync(request.PropertyId, request.Year, request.Month);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reconciliation time-log query failed for PropertyId={PropertyId}, Year={Year}, Month={Month}", request.PropertyId, request.Year, request.Month);
                timeLogs = new TimeLogsSummaryDTO();
            }

            return new ReconciliationResponseDTO
            {
                PropertyId = request.PropertyId,
                Year = request.Year,
                Month = request.Month,
                Expenses = expenses,
                Mileages = mileages,
                TimeLogs = timeLogs
            };
        }

        private async Task<ExpensesSummaryDTO> GetExpensesAsync(int propertyId, DateOnly startDate, DateOnly endDate)
        {
            var expenseRequest = new GetExpenseByAttributesRequestDTO
            {
                StartDate = startDate,
                EndDate = endDate,
                Category = "",
                PropertyId = propertyId
            };

            var data = await _transactionsService.GetExpenseByAttributes(expenseRequest);
            var expenseList = data?.Expenses ?? new();

            var grouped = expenseList
                .GroupBy(e => string.IsNullOrWhiteSpace(e.Category) ? "Uncategorized" : e.Category.Trim())
                .ToDictionary(
                    g => g.Key,
                    g => new ExpenseCategoryGroupDTO
                    {
                        Category = g.Key,
                        Total = g.Sum(x => x.Amount),
                        Records = g.Select(x => new ExpenseItemDTO
                        {
                            Id = x.Id,
                            Date = x.Date.ToString("yyyy-MM-dd"),
                            Description = x.Description ?? string.Empty,
                            Amount = x.Amount
                        }).ToList()
                    });

            return new ExpensesSummaryDTO
            {
                GrandTotal = expenseList.Sum(x => x.Amount),
                ByCategory = grouped
            };
        }

        private async Task<MileageSummaryDTO> GetMileagesAsync(int propertyId, int year, int? month)
        {
            var data = await _transactionsService.GetMileageByPropertyId(propertyId);
            var mileageList = data?.Mileages ?? new();

            var filtered = mileageList
                .Where(m => MatchesPeriod(m.Date, year, month))
                .Select(m => new MileageItemDTO
                {
                    Date = m.Date.ToString("yyyy-MM-dd"),
                    Description = m.Description ?? string.Empty,
                    Amount = m.Mileage
                })
                .ToList();

            return new MileageSummaryDTO
            {
                Total = filtered.Sum(x => x.Amount),
                Records = filtered
            };
        }

        private async Task<TimeLogsSummaryDTO> GetTimeLogsAsync(int propertyId, int year, int? month)
        {
            var logs = await _taskTimeLogClass.GetByPropertyAsync(propertyId)
                ?? Array.Empty<TaskTimeLogDTOs.TaskTimeLog>();

            var filteredLogs = logs
                .Where(t => t.StartedAt.Year == year && (!month.HasValue || t.StartedAt.Month == month.Value))
                .ToList();

            var totalSeconds = filteredLogs.Sum(t =>
                t.TotalSeconds > 0 ? t.TotalSeconds : (int)t.TotalTimeWorked.TotalSeconds);

            var totalSpan = TimeSpan.FromSeconds(totalSeconds);

            return new TimeLogsSummaryDTO
            {
                TotalTimeWorked = $"{(int)totalSpan.TotalHours:00}:{totalSpan.Minutes:00}:{totalSpan.Seconds:00}",
                TotalHours = Math.Round(totalSpan.TotalHours, 2),
                Records = filteredLogs.Select(t => new TimeLogItemDTO
                {
                    Date = t.StartedAt.ToString("yyyy-MM-dd"),
                    Description = t.Description ?? string.Empty,
                    TotalTimeWorked = FormatTimeSpan(t.TotalTimeWorked)
                }).ToList()
            };
        }

        private static (DateOnly Start, DateOnly End) GetDateRange(int year, int? month)
        {
            if (month.HasValue)
            {
                var start = new DateOnly(year, month.Value, 1);
                var end = new DateOnly(year, month.Value, DateTime.DaysInMonth(year, month.Value));
                return (start, end);
            }

            return (new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
        }

        private static bool MatchesPeriod(DateOnly date, int year, int? month)
        {
            return date.Year == year && (!month.HasValue || date.Month == month.Value);
        }

        private static string FormatTimeSpan(TimeSpan ts) =>
            $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
    }
}