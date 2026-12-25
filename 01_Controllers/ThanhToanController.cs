using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim._07_Hubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/thanh-toan")]
public class ThanhToanController : ControllerBase
{
    private readonly IThanhToanService _thanhToanService;
    private readonly IHubContext<SeatMapHub> _hubContext;

    public ThanhToanController(
        IThanhToanService thanhToanService,
        IHubContext<SeatMapHub> hubContext)
    {
        _thanhToanService = thanhToanService;
        _hubContext = hubContext;
    }

    /// <summary>
    /// Lưu thông tin người nhận + bắp nước vào DonHang và khởi tạo giao dịch (MoMo Sandbox v2 hoặc Cổng tích hợp).
    /// </summary>
    [HttpPost("khoi-tao")]
    public async Task<ActionResult<InitPaymentResponseDto>> InitPayment([FromBody] InitPaymentRequestDto request)
    {
        try
        {
            var isCustomer = User?.Identity?.IsAuthenticated == true && User.IsInRole("Customer");
            var result = await _thanhToanService.InitPaymentAsync(request, isCustomer);
            return Ok(result);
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
    /// Xác nhận giao dịch từ cổng thanh toán tích hợp (QR ZaloPay/MoMo dự phòng, Thẻ ATM/Quốc tế + OTP)
    /// -> lưu Ve, ChiTietDonHang, ThanhToan, trừ tồn kho, xóa GiuGhe và phát SignalR đổi ghế sang "Đã đặt".
    /// </summary>
    [HttpPost("xac-nhan")]
    public async Task<ActionResult<BookingReceiptDto>> ConfirmMockPayment([FromBody] ConfirmMockPaymentRequestDto request)
    {
        try
        {
            var (receipt, suatChieuId) = await _thanhToanService.ConfirmMockPaymentAsync(request);

            if (suatChieuId > 0)
            {
                await _hubContext.Clients
                    .Group(SeatMapHub.GetShowtimeGroup(suatChieuId))
                    .SendAsync("SeatMapUpdated", new
                    {
                        suatChieuId,
                        action = "booked",
                        tenGhes = receipt.Ves.Select(v => v.TenGhe).ToList()
                    });
            }

            return Ok(receipt);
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
    /// Xác thực callback khi MoMo Sandbox chuyển hướng trình duyệt về trang /thanh-toan/ket-qua.
    /// </summary>
    [HttpPost("momo-xac-nhan")]
    public async Task<ActionResult<MoMoVerifyResultDto>> VerifyMoMoReturn([FromBody] MoMoCallbackRequestDto callback)
    {
        var (result, suatChieuId) = await _thanhToanService.VerifyMoMoCallbackAsync(callback);

        if (result.IsSuccess && suatChieuId.HasValue && suatChieuId.Value > 0)
        {
            await _hubContext.Clients
                .Group(SeatMapHub.GetShowtimeGroup(suatChieuId.Value))
                .SendAsync("SeatMapUpdated", new
                {
                    suatChieuId = suatChieuId.Value,
                    action = "booked",
                    tenGhes = result.Receipt?.Ves.Select(v => v.TenGhe).ToList() ?? new List<string>()
                });
        }

        return Ok(result);
    }

    /// <summary>
    /// Webhook IPN chuẩn MoMo v2 (khi deploy public / ngrok).
    /// </summary>
    [HttpPost("momo-ipn")]
    public async Task<IActionResult> MoMoIpn([FromBody] MoMoCallbackRequestDto callback)
    {
        var (result, suatChieuId) = await _thanhToanService.VerifyMoMoCallbackAsync(callback);

        if (result.IsSuccess && suatChieuId.HasValue && suatChieuId.Value > 0)
        {
            await _hubContext.Clients
                .Group(SeatMapHub.GetShowtimeGroup(suatChieuId.Value))
                .SendAsync("SeatMapUpdated", new
                {
                    suatChieuId = suatChieuId.Value,
                    action = "booked",
                    tenGhes = result.Receipt?.Ves.Select(v => v.TenGhe).ToList() ?? new List<string>()
                });
        }

        return NoContent();
    }

    /// <summary>
    /// Tra cứu hóa đơn & vé điện tử (E-Ticket) theo mã đơn hàng.
    /// </summary>
    [HttpGet("don-hang/{maDonHang}")]
    public async Task<ActionResult<BookingReceiptDto>> GetReceipt(string maDonHang)
    {
        var receipt = await _thanhToanService.GetReceiptByMaDonHangAsync(maDonHang);
        if (receipt == null)
        {
            return NotFound(new { message = "Không tìm thấy đơn đặt vé với mã này." });
        }

        return Ok(receipt);
    }
}
