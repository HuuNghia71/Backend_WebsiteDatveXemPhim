using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim._07_Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/admin/don-dat-ve")]
[Authorize(Roles = "Admin")]
public class DonDatVeAdminController : ControllerBase
{
    private readonly IDonDatVeAdminService _service;
    private readonly IHubContext<SeatMapHub> _hubContext;

    public DonDatVeAdminController(
        IDonDatVeAdminService service,
        IHubContext<SeatMapHub> hubContext)
    {
        _service = service;
        _hubContext = hubContext;
    }

    /// <summary>
    /// Lấy danh sách đơn đặt vé kèm thống kê KPI (hỗ trợ lọc trạng thái, tìm kiếm, ngày).
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<AdminDonDatVeListResponseDto>> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] string? trangThai = null,
        [FromQuery] DateOnly? ngay = null)
    {
        var result = await _service.GetAllAsync(search, trangThai, ngay);
        return Ok(result);
    }

    /// <summary>
    /// Xem chi tiết 1 đơn đặt vé (khách hàng, suất chiếu, từng mã vé MaVe, bắp nước & thanh toán).
    /// </summary>
    [HttpGet("{donHangId:int}")]
    public async Task<ActionResult<AdminDonDatVeItemDto>> GetById(int donHangId)
    {
        var order = await _service.GetByIdAsync(donHangId);
        if (order == null)
        {
            return NotFound(new { message = "Không tìm thấy đơn đặt vé." });
        }
        return Ok(order);
    }

    /// <summary>
    /// Soát vé / Check-in tại quầy (toàn bộ vé trong đơn hoặc 1 vé theo veId).
    /// </summary>
    [HttpPost("{donHangId:int}/soat-ve")]
    public async Task<ActionResult<AdminDonDatVeItemDto>> CheckIn(
        int donHangId,
        [FromBody] AdminCheckInRequestDto? request = null)
    {
        try
        {
            var updated = await _service.CheckInAsync(donHangId, request?.VeId, request?.ForceOverride ?? false);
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

    /// <summary>
    /// Hủy đơn đặt vé & giải phóng ghế real-time (đồng thời hoàn tồn kho bắp nước nếu đã thanh toán).
    /// </summary>
    [HttpPost("{donHangId:int}/huy-ve")]
    public async Task<ActionResult<AdminDonDatVeItemDto>> CancelOrder(int donHangId)
    {
        try
        {
            var (updated, suatChieuId) = await _service.CancelOrderAsync(donHangId);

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
}
