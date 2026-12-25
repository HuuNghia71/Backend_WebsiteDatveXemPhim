using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/admin/thong-ke")]
[Authorize(Roles = "Admin")]
public class ThongKeAdminController : ControllerBase
{
    private readonly IThongKeAdminService _service;

    public ThongKeAdminController(IThongKeAdminService service)
    {
        _service = service;
    }

    [HttpGet("doanh-thu")]
    public async Task<IActionResult> GetDoanhThuOverview(
        [FromQuery] string? period = "30d",
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null)
    {
        try
        {
            var data = await _service.GetDoanhThuOverviewAsync(period, from, to);
            return Ok(data);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
