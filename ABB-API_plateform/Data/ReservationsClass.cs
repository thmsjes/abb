using Abb.Business;
using Abb.DTOs;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using static Abb.DTOs.ReservationDTOs;
using static Abb.DTOs.TransactionsDTO;
using ABB_API_plateform.Business;

namespace Abb.Data
{
    public interface IReservationsClass
    {
        Task<GetReservationResponseDTO> GetReservationByNumber(string confirmationNumber);
        Task<List<GetReservationResponseDTO>> GetAllReservationsByPropertyId(int propertyId);
        Task<TransactionResponseDTO> CreateReservation(CreateReservationRequestDTO request);
        Task<TransactionResponseDTO> UpdateReservationByNumber(UpdateReservationRequestDTO request);
        Task<TransactionResponseDTO> DeleteReservation(int id);
    }
    
    public class ReservationsClass : IReservationsClass
    {
        private readonly string _connectionString;
        private readonly ILogging _logging;

        public ReservationsClass(IConfiguration configuration, ILogging logging)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new ArgumentNullException(nameof(configuration));
            _logging = logging;
        }

        public async Task<List<GetReservationResponseDTO>> GetAllReservationsByPropertyId(int propertyId)
        {
            List<GetReservationResponseDTO> response = new List<GetReservationResponseDTO>();

            try
            {
                const string sql = @"
                    SELECT Id, ConfirmationNumber, CustomerId, PropertyId, StaffId, 
                           CheckInDate, CheckoutDate, LockCode, CleaningDateTime, GuestCount, Dogs, ReservationFrom
                    FROM Reservations
                    WHERE PropertyId = @PropertyId";
                    
                using (var conn = new SqlConnection(_connectionString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@PropertyId", propertyId);
                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (!await reader.ReadAsync()) return response;

                        do
                        {
                            var reservation = new GetReservationResponseDTO
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                ConfirmationNumber = reader["ConfirmationNumber"]?.ToString(),
                                CustomerId = reader.GetInt32(reader.GetOrdinal("CustomerId")),
                                PropertyId = reader.GetInt32(reader.GetOrdinal("PropertyId")),
                                StaffId = reader.GetInt32(reader.GetOrdinal("StaffId")),
                                CheckInDate = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("CheckInDate"))),
                                CheckoutDate = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("CheckoutDate"))),
                                LockCode = reader["LockCode"]?.ToString(),
                                CleaningDateTime = reader.IsDBNull(reader.GetOrdinal("CleaningDateTime")) 
                                    ? null 
                                    : reader.GetDateTime(reader.GetOrdinal("CleaningDateTime")),
                                GuestCount = reader.GetInt32(reader.GetOrdinal("GuestCount")),
                                Dogs = reader.GetBoolean(reader.GetOrdinal("Dogs")),
                                ReservationFrom = reader["ReservationFrom"]?.ToString()
                            };
                            response.Add(reservation);
                        }
                        while (await reader.ReadAsync());
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                _logging.LogToFile($"SQL Error in GetAllReservationsByPropertyId - PropertyId: {propertyId}, Error: {sqlEx.Number} - {sqlEx.Message}");
                throw; // Re-throw to let caller handle
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"Error in GetAllReservationsByPropertyId - PropertyId: {propertyId}, Error: {ex.Message}");
                throw;
            }
            
            return response;
        }

        public async Task<GetReservationResponseDTO> GetReservationByNumber(string confirmationNumber)
        {
            if (string.IsNullOrWhiteSpace(confirmationNumber))
                return null;

            try
            {
                const string sql = @"
                    SELECT Id, ConfirmationNumber, CustomerId, PropertyId, StaffId, 
                           CheckInDate, CheckoutDate, LockCode, CleaningDateTime, GuestCount, Dogs,ReservationFrom
                    FROM Reservations
                    WHERE ConfirmationNumber = @ConfirmationNumber";

                using (var conn = new SqlConnection(_connectionString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@ConfirmationNumber", confirmationNumber);
                    await conn.OpenAsync();

                    using (var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SingleRow))
                    {
                        if (!await reader.ReadAsync())
                            return null;

                        return new GetReservationResponseDTO
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("Id")),
                            ConfirmationNumber = reader["ConfirmationNumber"]?.ToString(),
                            CustomerId = reader.GetInt32(reader.GetOrdinal("CustomerId")),
                            PropertyId = reader.GetInt32(reader.GetOrdinal("PropertyId")),
                            StaffId = reader.GetInt32(reader.GetOrdinal("StaffId")),
                            CheckInDate = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("CheckInDate"))),
                            CheckoutDate = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("CheckoutDate"))),
                            LockCode = reader["LockCode"]?.ToString(),
                            CleaningDateTime = reader.IsDBNull(reader.GetOrdinal("CleaningDateTime")) 
                                ? null 
                                : reader.GetDateTime(reader.GetOrdinal("CleaningDateTime")),
                            GuestCount = reader.GetInt32(reader.GetOrdinal("GuestCount")),
                            Dogs = reader.GetBoolean(reader.GetOrdinal("Dogs")),
                            ReservationFrom = reader["ReservationFrom"]?.ToString()
                        };
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                _logging.LogToFile($"SQL Error in GetReservationByNumber - ConfirmationNumber: {confirmationNumber}, Error: {sqlEx.Number} - {sqlEx.Message}");
                throw;
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"Error in GetReservationByNumber - ConfirmationNumber: {confirmationNumber}, Error: {ex.Message}");
                throw;
            }
        }

        public async Task<TransactionResponseDTO> CreateReservation(CreateReservationRequestDTO request)
        {
            try
            {
                const string sql = @"
                    INSERT INTO [Reservations] (
                        [ConfirmationNumber], 
                        [CustomerId], 
                        [PropertyId], 
                        [CheckInDate], 
                        [CheckoutDate], 
                        [LockCode], 
                        [StaffId],
                        [CleaningDateTime],
                        [GuestCount],
                        [Dogs],
                        [ReservationFrom]
                    ) 
                    VALUES (
                        @ConfirmationNumber, 
                        @CustomerId, 
                        @PropertyId, 
                        @CheckInDate, 
                        @CheckoutDate, 
                        @LockCode, 
                        @StaffId,
                        @CleaningDateTime,
                        @GuestCount,
                        @Dogs,
                        @ReservationFrom
                    );
                    SELECT CAST(SCOPE_IDENTITY() as int);";

                using (IDbConnection db = new SqlConnection(_connectionString))
                {
                    int id = await db.QuerySingleAsync<int>(sql, request);
                    if (id == 0)
                    {
                        _logging.LogToFile($"Failed to create reservation for ConfirmationNumber: {request.ConfirmationNumber}");
                        return new TransactionResponseDTO
                        {
                            IsSuccess = false,
                            Message = "Unable to create reservation"
                        };
                    }
                    else return new TransactionResponseDTO
                    {
                        IsSuccess = true,
                        Message = $"Reservation id: {id} created"
                    };
                }
            }
            catch (SqlException sqlEx)
            {
               
                string errorMessage = sqlEx.Number switch
                {
                    2627 => $"Duplicate reservation: Confirmation number '{request.ConfirmationNumber}' already exists", // Unique constraint violation
                    547 => "Invalid foreign key reference: Check CustomerId, PropertyId, or StaffId", // Foreign key violation
                    515 => "Required field is missing or NULL", // Cannot insert NULL
                    _ => $"Database error ({sqlEx.Number}): {sqlEx.Message}"
                };
                
                _logging.LogToFile($"SQL Error in CreateReservation - ConfirmationNumber: {request.ConfirmationNumber}, Error: {sqlEx.Number} - {sqlEx.Message}");
                
                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = errorMessage
                };
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"CreateReservation Exception - ConfirmationNumber: {request.ConfirmationNumber}, Error: {ex.Message}");
                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = $"An error occurred: {ex.Message}"
                };
            }
        }

        public async Task<TransactionResponseDTO> UpdateReservationByNumber(UpdateReservationRequestDTO request)
        {
            if (string.IsNullOrWhiteSpace(request?.ConfirmationNumber))
            {
                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = "ConfirmationNumber is required"
                };
            }

            var updates = new List<string>();
            var parameters = new DynamicParameters();

            if (request.HasCustomerId) { updates.Add("[CustomerId] = @CustomerId"); parameters.Add("CustomerId", request.CustomerId); }
            if (request.HasPropertyId) { updates.Add("[PropertyId] = @PropertyId"); parameters.Add("PropertyId", request.PropertyId); }
            if (request.HasCheckInDate) { updates.Add("[CheckInDate] = @CheckInDate"); parameters.Add("CheckInDate", request.CheckInDate); }
            if (request.HasCheckoutDate) { updates.Add("[CheckoutDate] = @CheckoutDate"); parameters.Add("CheckoutDate", request.CheckoutDate); }
            if (request.HasLockCode) { updates.Add("[LockCode] = @LockCode"); parameters.Add("LockCode", request.LockCode); }
            if (request.HasStaffId) { updates.Add("[StaffId] = @StaffId"); parameters.Add("StaffId", request.StaffId); }
            if (request.HasCleaningDateTime) { updates.Add("[CleaningDateTime] = @CleaningDateTime"); parameters.Add("CleaningDateTime", request.CleaningDateTime); }
            if (request.HasGuestCount) { updates.Add("[GuestCount] = @GuestCount"); parameters.Add("GuestCount", request.GuestCount); }
            if (request.HasDogs) { updates.Add("[Dogs] = @Dogs"); parameters.Add("Dogs", request.Dogs); }
            if (request.HasReservationFrom) { updates.Add("[ReservationFrom] = @ReservationFrom"); parameters.Add("ReservationFrom", request.ReservationFrom); }

            if (updates.Count == 0)
            {
                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = "No fields were provided to update"
                };
            }

            parameters.Add("ConfirmationNumber", request.ConfirmationNumber);
            var sql = $"UPDATE [Reservations] SET {string.Join(", ", updates)} WHERE [ConfirmationNumber] = @ConfirmationNumber;";

            try
            {
                using IDbConnection db = new SqlConnection(_connectionString);
                int rowsAffected = await db.ExecuteAsync(sql, parameters);

                return rowsAffected > 0
                    ? new TransactionResponseDTO { IsSuccess = true, Message = "Reservation updated successfully" }
                    : new TransactionResponseDTO { IsSuccess = false, Message = $"Reservation not found: {request.ConfirmationNumber}" };
            }
            catch (SqlException sqlEx)
            {
                string errorMessage = sqlEx.Number switch
                {
                    547 => "Invalid foreign key reference: Check CustomerId, PropertyId, or StaffId",
                    515 => "Required field is missing or NULL",
                    _ => $"Database error ({sqlEx.Number}): {sqlEx.Message}"
                };

                _logging.LogToFile($"SQL Error in partial UpdateReservationByNumber - ConfirmationNumber: {request.ConfirmationNumber}, Error: {sqlEx.Number} - {sqlEx.Message}");
                return new TransactionResponseDTO { IsSuccess = false, Message = errorMessage };
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"Partial UpdateReservationByNumber Exception - ConfirmationNumber: {request.ConfirmationNumber}, Error: {ex.Message}");
                return new TransactionResponseDTO { IsSuccess = false, Message = $"An error occurred: {ex.Message}" };
            }
        }

        public async Task<TransactionResponseDTO> DeleteReservation(int id)
        {
            try
            {
                var response = new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = "Unable to delete reservation"
                };
                
                const string sql = "DELETE FROM [Reservations] WHERE [Id] = @Id";

                using (IDbConnection db = new SqlConnection(_connectionString))
                {
                    int rowsAffected = await db.ExecuteAsync(sql, new { Id = id });

                    if (rowsAffected > 0)
                    {
                        response.IsSuccess = true;
                        response.Message = "Reservation deleted successfully";
                        return response;
                    } 
                    else
                    {
                        response.Message = $"Reservation not found with Id: {id}";
                        return response;
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                string errorMessage = sqlEx.Number switch
                {
                    547 => "Cannot delete: Reservation has related records (foreign key constraint)",
                    _ => $"Database error ({sqlEx.Number}): {sqlEx.Message}"
                };
                
                _logging.LogToFile($"SQL Error in DeleteReservation - Id: {id}, Error: {sqlEx.Number} - {sqlEx.Message}");
                
                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = errorMessage
                };
            }
            catch (Exception ex)
            {
                _logging.LogToFile($"DeleteReservation Exception - Id: {id}, Error: {ex.Message}");
                return new TransactionResponseDTO
                {
                    IsSuccess = false,
                    Message = $"An error occurred: {ex.Message}"
                };
            }
        }
    }
}
