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
        var today = DateOnly.FromDateTime(now);
        var todayDow = (int)now.DayOfWeek; // 0 = CN, 1 = T2 .. 6 = T7
        var isAuthenticated = User?.Identity?.IsAuthenticated == true && User.IsInRole("Customer");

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
            var allowedDays = ParseWeekdays(km.ThuApDung);
            var weekdayLabel = FormatWeekdayList(allowedDays);

            // Đánh giá ràng buộc sao chép phía server (khớp tuyệt đối với client)
            var canCopy = true;
            string? lockType = null;   // UPCOMING | LOGIN_REQUIRED | SPECIAL_DATE | WEEKDAY
            string? lockReason = null;

            if (isUpcoming)
            {
                canCopy = false;
                lockType = "UPCOMING";
                lockReason = $"Mã sẽ mở sao chép từ ngày {km.NgayBatDau:dd/MM/yyyy}.";
            }
            else if (km.ChiDanhChoThanhVien && !isAuthenticated)
            {
                canCopy = false;
                lockType = "LOGIN_REQUIRED";
                lockReason = "Ưu đãi dành riêng cho thành viên — vui lòng đăng nhập để mở khóa & sao chép mã.";
            }
            else if (km.NgayApDungDacBiet.HasValue && km.NgayApDungDacBiet.Value != today)
            {
                canCopy = false;
                lockType = "SPECIAL_DATE";
                lockReason = $"Mã ngày đặc biệt — chỉ được sao chép vào đúng ngày {km.NgayApDungDacBiet.Value:dd/MM/yyyy}.";
            }
            else if (allowedDays.Count > 0 && !allowedDays.Contains(todayDow))
            {
                canCopy = false;
                lockType = "WEEKDAY";
                lockReason = $"Hôm nay là {FormatSingleWeekday(todayDow)} — mã chỉ cho phép sao chép vào {weekdayLabel}.";
            }

            // Ẩn một phần mã ngay từ server nếu chưa đủ điều kiện sao chép
            var displayCode = canCopy ? km.MaKhuyenMai : MaskPromoCode(km.MaKhuyenMai);

            return new
            {
                km.KhuyenMaiId,
                MaKhuyenMai = displayCode,
                km.TenKhuyenMai,
                LoaiGiamGia = isPercent ? "PERCENT" : "FIXED",
                km.GiaTriGiam,
                km.DonHangToiThieu,
                km.GiamToiDa,
                km.NgayBatDau,
                km.NgayKetThuc,
                km.SoLuong,
                km.ChiDanhChoThanhVien,
                km.ThuApDung,
                NhanThuApDung = weekdayLabel,
                km.NgayApDungDacBiet,
                TrangThaiHienThi = isUpcoming ? "SapDienRa" : "DangHoatDong",
                NhanTrangThai = isUpcoming ? "Sắp diễn ra" : "Đang hoạt động",
                MoTaDieuKien = string.Join(" • ", condParts),
                CoTheSaoChep = canCopy,
                LoaiKhoa = lockType,
                LyDoKhoa = lockReason
            };
        }).ToList();

        return Ok(result);
    }

    public sealed class CheckPromoRequestDto
    {
        public string MaKhuyenMai { get; set; } = string.Empty;
        public decimal TongTruocGiam { get; set; }
    }

    [HttpPost("kiem-tra")]
    public async Task<IActionResult> ValidatePromo([FromBody] CheckPromoRequestDto request)
    {
        var code = (request?.MaKhuyenMai ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new { message = "Vui lòng nhập mã giảm giá." });
        }

        var subtotal = Math.Max(0m, request?.TongTruocGiam ?? 0m);
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var todayDow = (int)now.DayOfWeek;
        var isCustomer = User?.Identity?.IsAuthenticated == true && User.IsInRole("Customer");

        var km = await _context.KhuyenMais
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaKhuyenMai.ToUpper() == code);

        if (km == null)
        {
            return NotFound(new { message = $"Mã giảm giá '{code}' không tồn tại." });
        }

        if (!km.TrangThai)
        {
            return Conflict(new { message = $"Mã '{km.MaKhuyenMai}' hiện đang tạm ngưng áp dụng." });
        }

        if (now < km.NgayBatDau)
        {
            return Conflict(new { message = $"Mã '{km.MaKhuyenMai}' chưa đến thời gian áp dụng (mở từ {km.NgayBatDau:dd/MM/yyyy})." });
        }

        if (now > km.NgayKetThuc)
        {
            return Conflict(new { message = $"Mã '{km.MaKhuyenMai}' đã hết hạn sử dụng." });
        }

        if (km.SoLuong.HasValue && km.SoLuong.Value <= 0)
        {
            return Conflict(new { message = $"Mã '{km.MaKhuyenMai}' đã hết lượt sử dụng." });
        }

        if (km.ChiDanhChoThanhVien && !isCustomer)
        {
            return Conflict(new { message = $"Mã '{km.MaKhuyenMai}' chỉ dành riêng cho thành viên đã đăng nhập. Vui lòng đăng nhập tài khoản để sử dụng." });
        }

        if (km.NgayApDungDacBiet.HasValue && km.NgayApDungDacBiet.Value != today)
        {
            return Conflict(new { message = $"Mã '{km.MaKhuyenMai}' chỉ áp dụng duy nhất vào ngày {km.NgayApDungDacBiet.Value:dd/MM/yyyy}." });
        }

        var allowedDays = ParseWeekdays(km.ThuApDung);
        if (allowedDays.Count > 0 && !allowedDays.Contains(todayDow))
        {
            var label = FormatWeekdayList(allowedDays);
            return Conflict(new { message = $"Hôm nay là {FormatSingleWeekday(todayDow)} — mã '{km.MaKhuyenMai}' chỉ áp dụng vào {label}." });
        }

        if (subtotal < km.DonHangToiThieu)
        {
            var missing = km.DonHangToiThieu - subtotal;
            return Conflict(new
            {
                message = $"Mã '{km.MaKhuyenMai}' yêu cầu đơn hàng tối thiểu {km.DonHangToiThieu:N0}đ (cần thêm {missing:N0}đ)."
            });
        }

        var isPercent = string.Equals(km.LoaiGiamGia, "PERCENT", StringComparison.OrdinalIgnoreCase) ||
                        km.LoaiGiamGia.Contains("phan", StringComparison.OrdinalIgnoreCase) ||
                        km.LoaiGiamGia.Contains("%", StringComparison.OrdinalIgnoreCase);

        decimal discount;
        if (isPercent)
        {
            discount = Math.Round(subtotal * Math.Min(km.GiaTriGiam, 100m) / 100m, 0, MidpointRounding.AwayFromZero);
            if (km.GiamToiDa.HasValue && km.GiamToiDa.Value > 0 && discount > km.GiamToiDa.Value)
            {
                discount = km.GiamToiDa.Value;
            }
        }
        else
        {
            discount = km.GiaTriGiam;
        }

        discount = Math.Min(discount, subtotal);
        var finalTotal = Math.Max(0m, subtotal - discount);

        return Ok(new
        {
            km.KhuyenMaiId,
            km.MaKhuyenMai,
            km.TenKhuyenMai,
            LoaiGiamGia = isPercent ? "PERCENT" : "FIXED",
            km.GiaTriGiam,
            km.DonHangToiThieu,
            km.GiamToiDa,
            TienGiam = discount,
            TongSauGiam = finalTotal
        });
    }

    private static List<int> ParseWeekdays(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new List<int>();
        return raw
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var d) ? d : -1)
            .Where(d => d >= 0 && d <= 6)
            .Distinct()
            .OrderBy(d => d == 0 ? 7 : d)
            .ToList();
    }

    private static string FormatSingleWeekday(int dow) => dow switch
    {
        0 => "Chủ Nhật",
        1 => "Thứ 2",
        2 => "Thứ 3",
        3 => "Thứ 4",
        4 => "Thứ 5",
        5 => "Thứ 6",
        6 => "Thứ 7",
        _ => ""
    };

    private static string? FormatWeekdayList(List<int> days)
    {
        if (days.Count == 0 || days.Count >= 7) return null;
        return string.Join(", ", days.Select(FormatSingleWeekday));
    }

    private static string MaskPromoCode(string code)
    {
        if (string.IsNullOrEmpty(code) || code.Length <= 3) return "••••";
        return $"{code[..2]}{new string('•', Math.Min(5, Math.Max(3, code.Length - 3)))}{code[^1]}";
    }
}
