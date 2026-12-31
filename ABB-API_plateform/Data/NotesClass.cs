using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using static Abb.DTOs.NotesDTOs;

namespace Abb.Data
{
    public interface INotesClass
    {
        Task<List<NoteDetail>> GetNotesByPropertyId(int propertyId);
        Task<List<NoteDetail>> GetNotesByConfirmationNumber(int propertyId, string confirmationNumber);
        Task<NoteDetail> CreateNote(CreateNoteRequestDTO request);
    }

    public class NotesClass : INotesClass
    {
        private readonly string _connectionString;

        public NotesClass(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing DefaultConnection connection string.");
        }

        public async Task<List<NoteDetail>> GetNotesByPropertyId(int propertyId)
        {
            const string sql = @"
                SELECT [Id], [PropertyId], [ConfirmationNumber], [CustomerId], [Notes], [DateTimeInserted]
                FROM [ABB].[dbo].[Notes]
                WHERE [PropertyId] = @PropertyId
                ORDER BY [DateTimeInserted] DESC, [Id] DESC";

            using IDbConnection db = new SqlConnection(_connectionString);
            var notes = await db.QueryAsync<NoteDetail>(sql, new { PropertyId = propertyId });
            return notes.ToList();
        }

        public async Task<List<NoteDetail>> GetNotesByConfirmationNumber(int propertyId, string confirmationNumber)
        {
            const string sql = @"
                SELECT [Id], [PropertyId], [ConfirmationNumber], [CustomerId], [Notes], [DateTimeInserted]
                FROM [ABB].[dbo].[Notes]
                WHERE [PropertyId] = @PropertyId AND [ConfirmationNumber] = @ConfirmationNumber
                ORDER BY [DateTimeInserted] DESC, [Id] DESC";

            using IDbConnection db = new SqlConnection(_connectionString);
            var notes = await db.QueryAsync<NoteDetail>(sql, new { PropertyId = propertyId, ConfirmationNumber = confirmationNumber });
            return notes.ToList();
        }

        public async Task<NoteDetail> CreateNote(CreateNoteRequestDTO request)
        {
            const string sql = @"
                INSERT INTO [ABB].[dbo].[Notes]
                    ([PropertyId], [ConfirmationNumber], [CustomerId], [Notes], [DateTimeInserted])
                OUTPUT
                    INSERTED.[Id], INSERTED.[PropertyId], INSERTED.[ConfirmationNumber],
                    INSERTED.[CustomerId], INSERTED.[Notes], INSERTED.[DateTimeInserted]
                VALUES
                    (@PropertyId, @ConfirmationNumber, @CustomerId, @Notes, @DateTimeInserted)";

            using IDbConnection db = new SqlConnection(_connectionString);
            return await db.QuerySingleAsync<NoteDetail>(sql, new
            {
                request.PropertyId,
                request.ConfirmationNumber,
                request.CustomerId,
                request.Notes,
                DateTimeInserted = DateTime.Now
            });
        }
    }
}
