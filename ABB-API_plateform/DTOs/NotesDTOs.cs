namespace Abb.DTOs
{
    public class NotesDTOs
    {
        public class CreateNoteRequestDTO
        {
            public int PropertyId { get; set; }
            public string ConfirmationNumber { get; set; } = string.Empty;
            public int CustomerId { get; set; }
            public string Notes { get; set; } = string.Empty;
        }

        public class NoteDetail
        {
            public int Id { get; set; }
            public int PropertyId { get; set; }
            public string ConfirmationNumber { get; set; } = string.Empty;
            public int CustomerId { get; set; }
            public string Notes { get; set; } = string.Empty;
            public DateTime DateTimeInserted { get; set; }
        }
    }
}
