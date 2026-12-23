using System.Security.Claims;
using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim._07_Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/khach-hang")]
[Authorize]
public class KhachHangPortalController : ControllerBase
{
    private readonly IKhachHangPortalService _service;
    private readonly IHubContext<SeatMapHub> _hubContext;

    public KhachHangPortalController(
        IKhachHangPortalService service,
        IHubContext<SeatMapHub> hubContext)
    {
        _service = service;
        _hubContext = hubContext;
    }

    [HttpGet("overview")]
    public async Task<ActionResult<KhachHangOverviewDto>> GetOverview()
    {
        var taiKhoanId = GetCurrentTaiKhoanId();
        if (taiKhoanId <= 0) return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ." });

        try
        {
            var data = await _service.GetOverviewAsync(taiKhoanId);
            return Ok(data);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("ho-so")]
    public async Task<ActionResult<KhachHangProfileDto>> UpdateProfile([FromBody] UpdateKhachHangProfileRequestDto request)
    {
        var taiKhoanId = GetCurrentTaiKhoanId();
        if (taiKhoanId <= 0) return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ." });

        try
        {
            var updated = await _service.UpdateProfileAsync(taiKhoanId, request);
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

    [HttpPost("doi-mat-khau")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request)
    {
        var taiKhoanId = GetCurrentTaiKhoanId();
        if (taiKhoanId <= 0) return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ." });

        try
        {
            await _service.ChangePasswordAsync(taiKhoanId, request);
            return Ok(new { message = "Đổi mật khẩu thành công." });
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

    [HttpPost("don-hang/{donHangId:int}/huy-ve")]
    public async Task<ActionResult<KhachHangOrderItemDto>> CancelOwnOrder(int donHangId)
    {
        var taiKhoanId = GetCurrentTaiKhoanId();
        if (taiKhoanId <= 0) return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ." });

        try
        {
            var (updatedOrder, suatChieuId) = await _service.CancelOwnOrderAsync(taiKhoanId, donHangId);

            if (suatChieuId.HasValue && suatChieuId.Value > 0)
            {
                await _hubContext.Clients
                    .Group(SeatMapHub.GetShowtimeGroup(suatChieuId.Value))
                    .SendAsync("SeatMapUpdated", new
                    {
                        suatChieuId = suatChieuId.Value,
                        action = "cancelled"
                    });
            }

            return Ok(updatedOrder);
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

    [HttpPost("danh-gia")]
    public async Task<ActionResult<KhachHangReviewItemDto>> UpsertReview([FromBody] UpsertDanhGiaRequestDto request)
    {
        var taiKhoanId = GetCurrentTaiKhoanId();
        if (taiKhoanId <= 0) return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ." });

        try
        {
            var saved = await _service.UpsertReviewAsync(taiKhoanId, request);
            return Ok(saved);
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

    [HttpDelete("danh-gia/{danhGiaId:int}")]
    public async Task<IActionResult> DeleteReview(int danhGiaId)
    {
        var taiKhoanId = GetCurrentTaiKhoanId();
        if (taiKhoanId <= 0) return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ." });

        try
        {
            await _service.DeleteReviewAsync(taiKhoanId, danhGiaId);
            return Ok(new { message = "Đã xóa đánh giá thành công." });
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

    private int GetCurrentTaiKhoanId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(raw, out var id) ? id : 0;
    }
}
