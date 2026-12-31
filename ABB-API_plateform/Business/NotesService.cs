using Abb.Data;
using static Abb.DTOs.NotesDTOs;

namespace Abb.Business
{
    public interface INotes
    {
        Task<List<NoteDetail>> GetNotesByPropertyId(int propertyId);
        Task<List<NoteDetail>> GetNotesByConfirmationNumber(int propertyId, string confirmationNumber);
        Task<NoteDetail> CreateNote(CreateNoteRequestDTO request);
    }

    public class NotesService(INotesClass notesClass) : INotes
    {
        public Task<List<NoteDetail>> GetNotesByPropertyId(int propertyId)
        {
            return notesClass.GetNotesByPropertyId(propertyId);
        }

        public Task<List<NoteDetail>> GetNotesByConfirmationNumber(int propertyId, string confirmationNumber)
        {
            return notesClass.GetNotesByConfirmationNumber(propertyId, confirmationNumber);
        }

        public Task<NoteDetail> CreateNote(CreateNoteRequestDTO request)
        {
            return notesClass.CreateNote(request);
        }
    }
}
