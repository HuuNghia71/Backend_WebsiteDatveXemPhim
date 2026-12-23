using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/khuyen-mai")]
[AllowAnonymous]
public class KhuyenMaiPublicController : ControllerBase
{
    private readonly WebsiteDatVeXemPhimContext _context;

    public KhuyenMaiPublicController(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    [HttpGet("public")]
    public async Task<IActionResult> GetPublicPromotions()
    {
        var now = DateTime.Now;

        var promos = await _context.KhuyenMais
            .AsNoTracking()
            .Where(km =>
                km.TrangThai &&
                km.NgayKetThuc >= now &&
                (!km.SoLuong.HasValue || km.SoLuong.Value > 0))
            .OrderBy(km => km.NgayBatDau > now ? 1 : 0)
            .ThenBy(km => km.NgayKetThuc)
            .ToListAsync();

        var result = promos.Select(km =>
        {
            var isPercent = string.Equals(km.LoaiGiamGia, "PERCENT", StringComparison.OrdinalIgnoreCase) ||
                            km.LoaiGiamGia.Contains("phan", StringComparison.OrdinalIgnoreCase) ||
                            km.LoaiGiamGia.Contains("%", StringComparison.OrdinalIgnoreCase);

            var condParts = new List<string>();
            if (km.DonHangToiThieu > 0)
            {
                condParts.Add($"Đơn tối thiểu {km.DonHangToiThieu:N0}đ");
            }
            else
            {
                condParts.Add("Áp dụng cho mọi đơn đặt vé");
            }

            if (isPercent && km.GiamToiDa.HasValue && km.GiamToiDa.Value > 0)
            {
                condParts.Add($"Giảm tối đa {km.GiamToiDa.Value:N0}đ");
            }

            var isUpcoming = km.NgayBatDau > now;

            return new
            {
                km.KhuyenMaiId,
                km.MaKhuyenMai,
                km.TenKhuyenMai,
                LoaiGiamGia = isPercent ? "PERCENT" : "FIXED",
                km.GiaTriGiam,
                km.DonHangToiThieu,
                km.GiamToiDa,
                km.NgayBatDau,
                km.NgayKetThuc,
                km.SoLuong,
                TrangThaiHienThi = isUpcoming ? "SapDienRa" : "DangHoatDong",
                NhanTrangThai = isUpcoming ? "Sắp diễn ra" : "Đang hoạt động",
                MoTaDieuKien = string.Join(" • ", condParts)
            };
        }).ToList();

        return Ok(result);
    }
}
