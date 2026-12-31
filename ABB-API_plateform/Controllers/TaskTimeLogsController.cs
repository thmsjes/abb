using ABB_API_plateform.Data;
using Microsoft.AspNetCore.Mvc;
using static ABB_API_plateform.DTOs.TaskTimeLogDTOs;

namespace ABB_API_plateform.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TaskTimeLogsController : ControllerBase
    {
        private readonly TaskTimeLogClass _timeLogData;

        public TaskTimeLogsController(TaskTimeLogClass timeLogData)
        {
            _timeLogData = timeLogData;
        }

        [HttpGet("{id:long}")]
        public async Task<ActionResult<TaskTimeLog>> GetById(long id)
        {
            var item = await _timeLogData.GetByIdAsync(id);
            return item is null ? NotFound() : Ok(item);
        }

        [HttpGet("property/{propertyId:int}")]
        public async Task<ActionResult<IReadOnlyList<TaskTimeLog>>> GetByProperty(int propertyId)
        {
            var items = await _timeLogData.GetByPropertyAsync(propertyId);
            return Ok(items);
        }

        [HttpPost]
        public async Task<ActionResult<TaskTimeLog>> Create([FromBody] CreateTaskTimeLogRequest request)
        {
            try
            {
                long id = await _timeLogData.CreateAsync(request);
                var created = await _timeLogData.GetByIdAsync(id);
                return CreatedAtAction(nameof(GetById), new { id }, created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id:long}")]
        public async Task<ActionResult<UpdateTaskTimeLogResponse>> Update(
    long id,
    [FromBody] UpdateTaskTimeLogRequest request)
        {
            try
            {
                var updated = await _timeLogData.UpdateAsync(id, request);
                if (updated is null)
                    return NotFound();

                bool isCompleted = updated.EndedAt.HasValue;

                var response = new UpdateTaskTimeLogResponse
                {
                    TaskTimeLogId = updated.TaskTimeLogId,
                    PropertyId = updated.PropertyId,
                    StartedAt = updated.StartedAt,
                    EndedAt = updated.EndedAt,
                    Description = updated.Description,
                    TotalSeconds = updated.TotalSeconds,
                    TotalTimeWorked = updated.TotalTimeWorked,
                    UpdatedAt = updated.UpdatedAt,
                    IsCompleted = isCompleted,
                    StatusMessage = isCompleted
                        ? "Task time log updated and completed."
                        : "Task time log updated; timer still running."
                };

                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            bool deleted = await _timeLogData.DeleteAsync(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}