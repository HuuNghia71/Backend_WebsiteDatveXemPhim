using System.Security.Claims;
using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim._07_Hubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/giu-ghe")]
public class GiuGheController : ControllerBase
{
    private readonly IGiuGheService _giuGheService;
    private readonly IHubContext<SeatMapHub> _hubContext;

    public GiuGheController(IGiuGheService giuGheService, IHubContext<SeatMapHub> hubContext)
    {
        _giuGheService = giuGheService;
        _hubContext = hubContext;
    }

    /// <summary>
    /// Khóa tạm các ghế khách vừa chọn trong 5 phút (tạo DonHang trạng thái "Cho thanh toan" + bản ghi GiuGhe).
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<GiuGheResponseDto>> HoldSeats([FromBody] CreateGiuGheRequestDto request)
    {
        try
        {
            var taiKhoanId = TryGetCurrentTaiKhoanId();
            var result = await _giuGheService.HoldSeatsAsync(request, taiKhoanId);

            await _hubContext.Clients
                .Group(SeatMapHub.GetShowtimeGroup(result.SuatChieuId))
                .SendAsync("SeatMapUpdated", new
                {
                    suatChieuId = result.SuatChieuId,
                    action = "held",
                    gheIds = result.GheIds,
                    tenGhes = result.TenGhes
                });

            return CreatedAtAction(nameof(GetHoldStatus), new { donHangId = result.DonHangId }, result);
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

    /// <summary>
    /// Kiểm tra trạng thái & số giây giữ ghế còn lại của 1 phiên giữ ghế.
    /// </summary>
    [HttpGet("{donHangId:int}")]
    public async Task<ActionResult<GiuGheStatusDto>> GetHoldStatus(int donHangId)
    {
        var status = await _giuGheService.GetHoldStatusAsync(donHangId);
        if (status == null)
        {
            return NotFound(new { message = "Không tìm thấy phiên giữ ghế." });
        }

        return Ok(status);
    }

    /// <summary>
    /// Nhả toàn bộ ghế đang tạm giữ (khi khách quay lại chọn ghế khác hoặc hết thời gian giữ ghế).
    /// </summary>
    [HttpDelete("{donHangId:int}")]
    public async Task<ActionResult<ReleaseGiuGheResponseDto>> ReleaseHold(int donHangId)
    {
        var result = await _giuGheService.ReleaseHoldAsync(donHangId);

        if (result.SoGheDaNha > 0 && result.SuatChieuId > 0)
        {
            await _hubContext.Clients
                .Group(SeatMapHub.GetShowtimeGroup(result.SuatChieuId))
                .SendAsync("SeatMapUpdated", new
                {
                    suatChieuId = result.SuatChieuId,
                    action = "released"
                });
        }

        return Ok(result);
    }

    /// <summary>
    /// Dọn sạch các bản ghi giữ ghế đã hết hạn (tùy chọn lọc theo SuatChieuId).
    /// </summary>
    [HttpPost("don-dep-het-han")]
    public async Task<IActionResult> CleanupExpired([FromQuery] int? suatChieuId = null)
    {
        var result = await _giuGheService.CleanupExpiredHoldsAsync(suatChieuId);

        foreach (var affectedId in result.AffectedSuatChieuIds)
        {
            await _hubContext.Clients
                .Group(SeatMapHub.GetShowtimeGroup(affectedId))
                .SendAsync("SeatMapUpdated", new
                {
                    suatChieuId = affectedId,
                    action = "expired"
                });
        }

        return Ok(new
        {
            soGheDaDonDep = result.SoGheDaDonDep,
            message = $"Đã giải phóng {result.SoGheDaDonDep} ghế giữ hết hạn."
        });
    }

    private int? TryGetCurrentTaiKhoanId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(raw, out var id) && id > 0 ? id : null;
    }
}
