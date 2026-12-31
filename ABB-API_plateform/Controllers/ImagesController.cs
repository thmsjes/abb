using ABB_API_plateform.Business;
using ABB_API_plateform.Data;
using ABB_API_plateform.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace ABB_API_plateform.Controllers;

[ApiController]
[Route("api/images")]
public class ImagesController : ControllerBase
{
    private readonly IImageService _imageService;
    private readonly ImagesData _imagesData;

    public ImagesController(IImageService imageService, ImagesData imagesData)
    {
        _imageService = imageService;
        _imagesData = imagesData;
    }

    [HttpPost]
    [RequestSizeLimit(10_485_760)]
    public async Task<IActionResult> Upload([FromForm] ImagesDTOs.UploadImageRequest request)
    {
        var result = await _imageService.UploadAsync(request);
        if (!result.Success || result.Record is null)
            return result.Error?.Contains("GUID", StringComparison.OrdinalIgnoreCase) == true
                ? Conflict(result.Error)
                : BadRequest(result.Error);

        return CreatedAtAction(nameof(GetByGuid), new { imageGuid = result.Record.ImageGuid }, result.Record);
    }

    [HttpGet("{imageGuid:guid}")]
    public async Task<IActionResult> GetByGuid(Guid imageGuid)
    {
        var record = await _imagesData.GetByGuidAsync(imageGuid);
        if (record is null || !System.IO.File.Exists(record.FilePath))
            return NotFound();

        Response.Headers.CacheControl = "public,max-age=86400";
        return PhysicalFile(record.FilePath, record.ContentType);
    }

    [HttpGet("property/{propertyId:int}")]
    public async Task<IActionResult> GetByProperty(int propertyId, [FromQuery] string? imageType = null)
    {
        if (propertyId <= 0)
            return BadRequest("A valid PropertyId is required.");

        var images = await _imagesData.GetByPropertyAsync(propertyId, imageType);
        return Ok(images);
    }

    [HttpDelete("{imageGuid:guid}")]
    public async Task<IActionResult> Delete(Guid imageGuid)
    {
        var deleted = await _imageService.DeleteAsync(imageGuid);
        return deleted ? NoContent() : NotFound();
    }
}