using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/admin/danh-gia")]
[Authorize(Roles = "Admin")]
public class DanhGiaAdminController : ControllerBase
{
    private readonly IDanhGiaAdminService _service;

    public DanhGiaAdminController(IDanhGiaAdminService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetOverview()
    {
        var overview = await _service.GetOverviewAsync();
        return Ok(overview);
    }

    [HttpPatch("{id:int}/trang-thai")]
    public async Task<IActionResult> ToggleStatus(int id, [FromBody] ToggleDanhGiaStatusDto request)
    {
        try
        {
            var updated = await _service.ToggleStatusAsync(id, request.TrangThai);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}/phan-hoi")]
    public async Task<IActionResult> Reply(int id, [FromBody] ReplyDanhGiaRequestDto request)
    {
        try
        {
            var updated = await _service.ReplyAsync(id, request);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _service.DeleteAsync(id);
            return Ok(new { message = "Đã xóa đánh giá phim thành công." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
