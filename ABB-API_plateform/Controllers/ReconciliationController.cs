using ABB_API_plateform.Business;
using ABB_API_plateform.DTOs;
using Microsoft.AspNetCore.Mvc;
using static ABB_API_plateform.DTOs.ReconciliationDTOS;

namespace ABB_API_plateform.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReconciliationController : ControllerBase
    {
        private readonly Reconciliation _reconciliation;
        private readonly ILogger<ReconciliationController> _logger;

        public ReconciliationController(Reconciliation reconciliation, ILogger<ReconciliationController> logger)
        {
            _reconciliation = reconciliation;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<ReconciliationResponseDTO>> Reconcile([FromBody] ReconciliationRequestDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var result = await _reconciliation.BuildAsync(request);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reconciliation failed for PropertyId={PropertyId}, Year={Year}, Month={Month}", request?.PropertyId, request?.Year, request?.Month);
                return StatusCode(500, "An error occurred while generating the reconciliation.");
            }
        }
    }
}