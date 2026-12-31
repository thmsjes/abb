using ABB_API_plateform.Business;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Text;
using static Abb.DTOs.TransactionsDTO;
using static ABB_API_plateform.DTOs.ImagesDTOs;

namespace Abb.Business
{
    public interface ITransactions
    {
        Task<TransactionResponseDTO> RegisterExpense(ExpenseRequestDTO request);
        Task<GetExpenseResponseDTO> GetExpenseByAttributes(GetExpenseByAttributesRequestDTO request);
        Task<TransactionResponseDTO> DeleteExpense(int expenseId);
        Task<GetMileageResponseDTO> GetMileageByPropertyId(int propertyId);
        Task<TransactionResponseDTO> CreateMileage(CreateMileageRequestDTO request);
        Task<TransactionResponseDTO> DeleteMileage(int mileageId);
        Task<GetExpenseByIdResponseDto?> GetExpenseDetailById(int id);
        Task<bool> UpdateExpenseById(UpdateExpenseRequestDTO request);
        Task<string?> GetImageUrlByPropertyIdAndDescription(int propertyId, string? name);
    }

    public class TransactionsService : ITransactions
    {
        private readonly string _connectionString;
        private readonly IConfiguration _configuration;
        private readonly ILogging _logging;
        private readonly IImageService _imageService;

        public TransactionsService(
            IConfiguration configuration,
            ILogging logging,
            IImageService imageService)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new ArgumentNullException(nameof(configuration));
            _configuration = configuration;
            _logging = logging;
            _imageService = imageService;
        }

        public async Task<TransactionResponseDTO> RegisterExpense(ExpenseRequestDTO request)
        {
            const string sql = @"
                INSERT INTO [Transactions] 
                    ([Description], [Amount], [DateAdded], [Category], [PropertyId], [Expense], [Payment]) 
                VALUES 
                    (@Description, @Amount, @Date, @Category, @PropertyId, @Expense, @Payment)";

            using (IDbConnection db = new SqlConnection(_connectionString))
            {
                try
                {
                    int rowsAffected = await db.ExecuteAsync(sql, request);

                    return new TransactionResponseDTO
                    {
                        IsSuccess = rowsAffected > 0,
                        Message = rowsAffected > 0
                            ? "Expense registered successfully."
                            : "Failed to register expense."
                    };
                }
                catch (SqlException sqlEx)
                {
                    _logging.LogToFile($"SQL Error in RegisterExpense - Error: {sqlEx.Number} - {sqlEx.Message}");
                    return new TransactionResponseDTO
                    {
                        IsSuccess = false,
                        Message = $"Database error: {sqlEx.Message}"
                    };
                }
                catch (Exception ex)
                {
                    _logging.LogToFile($"RegisterExpense Exception - Error: {ex.Message}");
                    return new TransactionResponseDTO
                    {
                        IsSuccess = false,
                        Message = $"An error occurred: {ex.Message}"
                    };
                }
            }
        }

        public async Task<GetExpenseResponseDTO> GetExpenseByAttributes(GetExpenseByAttributesRequestDTO request)
        {
            StringBuilder sql = new StringBuilder(@"
                SELECT [Id], [Description], [Amount], [DateAdded], [Category], [Expense], [Payment], [PropertyId]
                FROM [Transactions] 
                WHERE 1=1 ");

            if (request.PropertyId > 0)
                sql.Append(" AND PropertyId = @PropertyId");

            if (request.StartDate.HasValue)
                sql.Append(" AND DateAdded >= @StartDate");

            if (request.EndDate.HasValue)
                sql.Append(" AND DateAdded <= @EndDate");

            if (!string.IsNullOrEmpty(request.Category))
                sql.Append(" AND Category = @Category");

            using (IDbConnection db = new SqlConnection(_connectionString))
            {
                try
                {
                    var results = await db.QueryAsync<ExpenseDetail>(sql.ToString(), request);
                    var expenses = new List<ExpenseDetail>();
                    foreach (var expense in results)
                    {
                        var amount = NormalizeSignedAmount(expense.Amount, expense.Expense, expense.Payment);

                        expenses.Add(new ExpenseDetail
                        {
                            Id = expense.Id,
                            Description = expense.Description,
                            Amount = amount,
                            Date = expense.DateAdded,
                            Category = expense.Category,
                            PropertyId = expense.PropertyId
                        });
                    }

                    return new GetExpenseResponseDTO
                    {
                        IsSuccess = true,
                        Message = $"Retrieved {results.Count()} expense(s)",
                        Expenses = expenses
                    };
                }
                catch (SqlException sqlEx)
                {
                    _logging.LogToFile($"SQL Error in GetExpenseByAttributes - Error: {sqlEx.Number} - {sqlEx.Message}");
                    return new GetExpenseResponseDTO
                    {
                        IsSuccess = false,
                        Message = $"Database error: {sqlEx.Message}",
                        Expenses = new List<ExpenseDetail>()
                    };
                }
                catch (Exception ex)
                {
                    _logging.LogToFile($"GetExpenseByAttributes Exception - Error: {ex.Message}");
                    return new GetExpenseResponseDTO
                    {
                        IsSuccess = false,
                        Message = $"An error occurred: {ex.Message}",
                        Expenses = new List<ExpenseDetail>()
                    };
                }
            }
        }

        public async Task<GetExpenseByIdResponseDto?> GetExpenseDetailById(int id)
        {
            var response = new GetExpenseByIdResponseDto();

            try
            {
                const string sql = @"
                    SELECT
                        [Id],
                        [Description],
                        [Amount],
                        [DateAdded],
                        [Category],
                        [Expense],
                        [Payment],
                        [PropertyId]
                    FROM [Transactions]
                    WHERE [Id] = @Id;";

                using IDbConnection db = new SqlConnection(_connectionString);
                var expenseDetail = await db.QuerySingleOrDefaultAsync<ExpenseDetail>(
                    sql,
                    new { Id = id });

                if (expenseDetail is null)
                {
                    return null;
                }

                string? imageUrl = null;
                if (expenseDetail.PropertyId > 0 && !string.IsNullOrWhiteSpace(expenseDetail.Description))
                {
                    imageUrl = await GetImageUrlByPropertyIdAndDescription(
                        expenseDetail.PropertyId,
                        expenseDetail.Description);
                }

                response.Expense = expenseDetail;
                response.ImageUrl = imageUrl;

                return response;
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"GetExpenseDetailById Exception - Error: {ex.Message}");
                return null;
            }
        }

        public async Task<bool> UpdateExpenseById(UpdateExpenseRequestDTO request)
        {
            try
            {
                if (request is null || request.Id <= 0)
                {
                    return false;
                }

                // 1. Verify the transaction exists first
                var existing = await GetExpenseDetailById(request.Id);
                if (existing is null)
                {
                    return false;
                }

                // 2. Upload or replace image if a new file was supplied
                if (request.File is not null)
                {
                    var imageType = request.Payment == true
                        ? "Payment"
                        : request.Expense == true
                            ? "Expense"
                            : existing.Expense?.Payment == true
                                ? "Payment"
                                : "Expense";

                    var uploadRequest = new UploadImageRequest
                    {
                        File = request.File,
                        Name = request.Description,
                        ImageType = imageType,
                        PropertyId = request.PropertyId,
                        ImageGuid = Guid.NewGuid()
                    };

                    var existingImage = await GetExistingImageRecordAsync(
                        existing.Expense?.PropertyId ?? request.PropertyId,
                        existing.Expense?.Description);

                    ImageUploadResult imageResult = existingImage is not null
                        ? await _imageService.ReplaceAsync(existingImage.ImageGuid, uploadRequest)
                        : await _imageService.UploadAsync(uploadRequest);

                    if (!imageResult.Success)
                    {
                        _logging.LogToFile($"UpdateExpenseById Image Error: {imageResult.Error}");
                        return false;
                    }
                }

                // 3. Update only fields that were supplied (coalescing nullable fields to existing values)
                const string sql = @"
                    UPDATE [Transactions]
                    SET
                        [Description] = @Description,
                        [Amount]      = COALESCE(@Amount, [Amount]),
                        [DateAdded]   = @DateAdded,
                        [Category]    = COALESCE(@Category, [Category]),
                        [PropertyId]  = @PropertyId,
                        [Expense]     = COALESCE(@Expense, [Expense]),
                        [Payment]     = COALESCE(@Payment, [Payment])
                    WHERE [Id] = @Id;";

                using IDbConnection db = new SqlConnection(_connectionString);
                var rowsAffected = await db.ExecuteAsync(sql, new
                {
                    Id = request.Id,
                    Description = request.Description,
                    Amount = request.Amount,
                    DateAdded = request.Date.ToDateTime(TimeOnly.MinValue),
                    Category = request.Category,
                    PropertyId = request.PropertyId,
                    Expense = request.Expense,
                    Payment = request.Payment
                });

                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"UpdateExpenseById Exception - Error: {ex.Message}");
                return false;
            }
        }

        public async Task<TransactionResponseDTO> DeleteExpense(int expenseId)
        {
            try
            {
                const string sql = "DELETE FROM [Transactions] WHERE [Id] = @Id";

                using (IDbConnection db = new SqlConnection(_connectionString))
                {
                    int rowsAffected = await db.ExecuteAsync(sql, new { Id = expenseId });

                    if (rowsAffected > 0)
                    {
                        return new TransactionResponseDTO
                        {
                            IsSuccess = true,
                            Message = "Expense deleted successfully"
                        };
                    }

                    return new TransactionResponseDTO
                    {
                        IsSuccess = false,
                        Message = $"Expense not found with ID: {expenseId}"
                    };
                }
            }
            catch (SqlException sqlEx)
            {
                string errorMessage = sqlEx.Number switch
                {
                    547 => "Cannot delete: Expense has related records",
                    _ => $"Database error ({sqlEx.Number}): {sqlEx.Message}"
                };

                _logging.LogToFile($"SQL Error in DeleteExpense - Id: {expenseId}, Error: {sqlEx.Number} - {sqlEx.Message}");

                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = errorMessage
                };
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"DeleteExpense Exception - Id: {expenseId}, Error: {ex.Message}");
                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = $"An error occurred: {ex.Message}"
                };
            }
        }

        public async Task<GetMileageResponseDTO> GetMileageByPropertyId(int propertyId)
        {
            try
            {
                const string sql = @"
                    SELECT [Id], [Mileage], [Description], [DateTimeInserted], [PropertyId], [Date]
                    FROM [ABB].[dbo].[Mileage]
                    WHERE [PropertyId] = @PropertyId
                    ORDER BY [Date] DESC";

                using (IDbConnection db = new SqlConnection(_connectionString))
                {
                    var mileages = await db.QueryAsync<MileageDetail>(sql, new { PropertyId = propertyId });

                    return new GetMileageResponseDTO
                    {
                        IsSuccess = true,
                        Message = $"Retrieved {mileages.Count()} mileage record(s)",
                        Mileages = mileages.ToList()
                    };
                }
            }
            catch (SqlException sqlEx)
            {
                _logging.LogToFile($"SQL Error in GetMileageByPropertyId - PropertyId: {propertyId}, Error: {sqlEx.Number} - {sqlEx.Message}");
                return new GetMileageResponseDTO
                {
                    IsSuccess = false,
                    Message = $"Database error: {sqlEx.Message}",
                    Mileages = new List<MileageDetail>()
                };
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"GetMileageByPropertyId Exception - PropertyId: {propertyId}, Error: {ex.Message}");
                return new GetMileageResponseDTO
                {
                    IsSuccess = false,
                    Message = $"An error occurred: {ex.Message}",
                    Mileages = new List<MileageDetail>()
                };
            }
        }

        public async Task<TransactionResponseDTO> CreateMileage(CreateMileageRequestDTO request)
        {
            try
            {
                const string sql = @"
                    INSERT INTO [ABB].[dbo].[Mileage] 
                        ([Mileage], [Description], [DateTimeInserted], [PropertyId], [Date])
                    VALUES 
                        (@Mileage, @Description, @DateTimeInserted, @PropertyId, @Date);
                    SELECT CAST(SCOPE_IDENTITY() as int);";

                using (IDbConnection db = new SqlConnection(_connectionString))
                {
                    var dateTimeInserted = request.DateTimeInserted ?? DateTime.Now;

                    int id = await db.QuerySingleAsync<int>(sql, new
                    {
                        request.Mileage,
                        request.Description,
                        DateTimeInserted = dateTimeInserted,
                        request.PropertyId,
                        request.Date
                    });

                    if (id > 0)
                    {
                        return new TransactionResponseDTO
                        {
                            IsSuccess = true,
                            Message = $"Mileage created successfully with ID: {id}"
                        };
                    }

                    return new TransactionResponseDTO
                    {
                        IsSuccess = false,
                        Message = "Failed to create mileage"
                    };
                }
            }
            catch (SqlException sqlEx)
            {
                string errorMessage = sqlEx.Number switch
                {
                    547 => "Invalid PropertyId: Property does not exist",
                    515 => "Required field is missing or NULL",
                    _ => $"Database error ({sqlEx.Number}): {sqlEx.Message}"
                };

                _logging.LogToFile($"SQL Error in CreateMileage - PropertyId: {request.PropertyId}, Error: {sqlEx.Number} - {sqlEx.Message}");

                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = errorMessage
                };
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"CreateMileage Exception - PropertyId: {request.PropertyId}, Error: {ex.Message}");
                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = $"An error occurred: {ex.Message}"
                };
            }
        }

        public async Task<TransactionResponseDTO> DeleteMileage(int mileageId)
        {
            try
            {
                const string sql = "DELETE FROM [ABB].[dbo].[Mileage] WHERE [Id] = @Id";

                using (IDbConnection db = new SqlConnection(_connectionString))
                {
                    int rowsAffected = await db.ExecuteAsync(sql, new { Id = mileageId });

                    if (rowsAffected > 0)
                    {
                        return new TransactionResponseDTO
                        {
                            IsSuccess = true,
                            Message = "Mileage deleted successfully"
                        };
                    }

                    return new TransactionResponseDTO
                    {
                        IsSuccess = false,
                        Message = $"Mileage not found with ID: {mileageId}"
                    };
                }
            }
            catch (SqlException sqlEx)
            {
                string errorMessage = sqlEx.Number switch
                {
                    547 => "Cannot delete: Mileage has related records",
                    _ => $"Database error ({sqlEx.Number}): {sqlEx.Message}"
                };

                _logging.LogToFile($"SQL Error in DeleteMileage - Id: {mileageId}, Error: {sqlEx.Number} - {sqlEx.Message}");

                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = errorMessage
                };
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"DeleteMileage Exception - Id: {mileageId}, Error: {ex.Message}");
                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = $"An error occurred: {ex.Message}"
                };
            }
        }

        static decimal NormalizeSignedAmount(decimal amount, bool? isExpense, bool? isPayment)
        {
            var absAmount = Math.Abs(amount);
            var expense = isExpense == true;
            var payment = isPayment == true;

            // Expense only -> negative; everything else (payment only, both true, both false/null) -> positive
            return (expense && !payment) ? -absAmount : absAmount;
        }

        public async Task<string?> GetImageUrlByPropertyIdAndDescription(int propertyId, string? name)
        {
            try
            {
                if (propertyId <= 0 || string.IsNullOrWhiteSpace(name))
                {
                    return null;
                }

                const string sql = @"
                    SELECT TOP (1) [ImageUrl]
                    FROM [ABB].[dbo].[Images]
                    WHERE [PropertyId] = @PropertyId
                      AND [Name] = @Name
                    ORDER BY [CreatedAt] DESC, [Id] DESC;";

                using IDbConnection db = new SqlConnection(_connectionString);
                return await db.QueryFirstOrDefaultAsync<string?>(
                    sql,
                    new { PropertyId = propertyId, Name = name });
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"GetImageUrlByPropertyIdAndDescription Exception - Error: {ex.Message}");
                return null;
            }
        }

        private async Task<ImageRecord?> GetExistingImageRecordAsync(int propertyId, string? name)
        {
            if (propertyId <= 0 || string.IsNullOrWhiteSpace(name))
                return null;

            const string sql = @"
                SELECT TOP (1)
                    [Id],
                    [ImageGuid],
                    [PropertyId],
                    [Name],
                    [ImageType],
                    [ContentType],
                    [Extension],
                    [FilePath],
                    [ImageUrl],
                    [CreatedAt]
                FROM [ABB].[dbo].[Images]
                WHERE [PropertyId] = @PropertyId
                  AND [Name] = @Name
                ORDER BY [CreatedAt] DESC, [Id] DESC;";

            using IDbConnection db = new SqlConnection(_connectionString);
            return await db.QueryFirstOrDefaultAsync<ImageRecord>(
                sql,
                new { PropertyId = propertyId, Name = name });
        }
    }
}