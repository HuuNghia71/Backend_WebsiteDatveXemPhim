using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/admin/thanh-toan")]
[Authorize(Roles = "Admin")]
public class ThanhToanAdminController : ControllerBase
{
    private readonly IThanhToanAdminService _service;

    public ThanhToanAdminController(IThanhToanAdminService service)
    {
        _service = service;
    }

    /// <summary>
    /// Lấy danh sách giao dịch thanh toán, tổng hợp tính toán doanh thu theo kênh & kết quả đối soát 3 chiều với Đơn đặt vé.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<AdminThanhToanResponseDto>> GetReconciliation(
        [FromQuery] string? search = null,
        [FromQuery] string? trangThai = null,
        [FromQuery] string? phuongThuc = null,
        [FromQuery] DateOnly? tuNgay = null,
        [FromQuery] DateOnly? denNgay = null,
        [FromQuery] bool chiLech = false)
    {
        var result = await _service.GetReconciliationAsync(
            search,
            trangThai,
            phuongThuc,
            tuNgay,
            denNgay,
            chiLech);
        return Ok(result);
    }
}
