using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/admin/khach-hang")]
[Authorize(Roles = "Admin")]
public class KhachHangAdminController : ControllerBase
{
    private readonly IKhachHangAdminService _service;

    public KhachHangAdminController(IKhachHangAdminService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetOverview()
    {
        var overview = await _service.GetOverviewAsync();
        return Ok(overview);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetail(int id)
    {
        var detail = await _service.GetDetailByIdAsync(id);
        if (detail == null)
        {
            return NotFound(new { message = "Không tìm thấy hồ sơ khách hàng." });
        }
        return Ok(detail);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateKhachHangAdminRequestDto request)
    {
        try
        {
            var updated = await _service.UpdateAsync(id, request);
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
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPatch("{id:int}/trang-thai")]
    public async Task<IActionResult> ToggleStatus(int id, [FromBody] ToggleKhachHangStatusDto request)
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
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetKhachHangPasswordDto request)
    {
        try
        {
            await _service.ResetPasswordAsync(id, request);
            return Ok(new { message = "Đã đặt lại mật khẩu thành công cho khách hàng." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
