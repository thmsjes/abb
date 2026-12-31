using Abb.Business;
using Microsoft.AspNetCore.Mvc;
using static Abb.DTOs.NotesDTOs;

namespace ABB_API_plateform.Controllers
{
    [ApiController]
    [Route("api/notes")]
    public class NotesController(INotes notes) : ControllerBase
    {
        [HttpGet("property/{propertyId:int}")]
        public async Task<IActionResult> GetByProperty(int propertyId)
        {
            if (propertyId <= 0)
                return BadRequest("A valid PropertyId is required.");

            var result = await notes.GetNotesByPropertyId(propertyId);
            return Ok(result);
        }

        [HttpGet("property/{propertyId:int}/reservation/{confirmationNumber}")]
        public async Task<IActionResult> GetByConfirmationNumber(int propertyId, string confirmationNumber)
        {
            if (propertyId <= 0)
                return BadRequest("A valid PropertyId is required.");
            if (string.IsNullOrWhiteSpace(confirmationNumber))
                return BadRequest("A ConfirmationNumber is required.");

            var result = await notes.GetNotesByConfirmationNumber(propertyId, confirmationNumber);
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateNoteRequestDTO request)
        {
            if (request is null)
                return BadRequest("A request body is required.");
            if (request.PropertyId <= 0)
                return BadRequest("A valid PropertyId is required.");
            if (string.IsNullOrWhiteSpace(request.ConfirmationNumber))
                return BadRequest("A ConfirmationNumber is required.");
            if (request.CustomerId <= 0)
                return BadRequest("A valid CustomerId is required.");
            if (string.IsNullOrWhiteSpace(request.Notes))
                return BadRequest("Notes text is required.");

            var created = await notes.CreateNote(request);
            return CreatedAtAction(
                nameof(GetByConfirmationNumber),
                new { propertyId = created.PropertyId, confirmationNumber = created.ConfirmationNumber },
                created);
        }
    }
}
