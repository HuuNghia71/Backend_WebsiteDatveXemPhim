using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class ThanhToanAdminRepository : IThanhToanAdminRepository
{
    private readonly WebsiteDatVeXemPhimContext _context;

    public ThanhToanAdminRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<AdminThanhToanResponseDto> GetReconciliationAsync(
        string? search,
        string? trangThai,
        string? phuongThuc,
        DateOnly? tuNgay,
        DateOnly? denNgay,
        bool chiLech)
    {
        var now = DateTime.Now;
        var rawPayments = await _context.ThanhToans
            .AsNoTracking()
            .AsSplitQuery()
            .Include(t => t.DonHang)
                .ThenInclude(d => d.KhachHang)
                    .ThenInclude(k => k.TaiKhoan)
            .Include(t => t.DonHang)
                .ThenInclude(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
                        .ThenInclude(sc => sc.Phim)
            .Include(t => t.DonHang)
                .ThenInclude(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
                        .ThenInclude(sc => sc.PhongChieu)
            .Include(t => t.DonHang)
                .ThenInclude(d => d.Ves)
                    .ThenInclude(v => v.Ghe)
            .Include(t => t.DonHang)
                .ThenInclude(d => d.GiuGhes)
                    .ThenInclude(h => h.SuatChieu)
                        .ThenInclude(sc => sc.Phim)
            .Include(t => t.DonHang)
                .ThenInclude(d => d.GiuGhes)
                    .ThenInclude(h => h.SuatChieu)
                        .ThenInclude(sc => sc.PhongChieu)
            .Include(t => t.DonHang)
                .ThenInclude(d => d.GiuGhes)
                    .ThenInclude(h => h.Ghe)
            .Include(t => t.DonHang)
                .ThenInclude(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
            .Include(t => t.DonHang)
                .ThenInclude(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.Combo)
            .OrderByDescending(t => t.NgayThanhToan ?? t.DonHang.NgayDat)
            .ThenByDescending(t => t.ThanhToanId)
            .ToListAsync();

        // Lọc bỏ các giao dịch chờ thanh toán của đơn tạm giữ đã hết hạn (giống rule của Quản lý Đơn đặt vé)
        var validPayments = rawPayments.Where(t =>
        {
            if (t.DonHang == null) return false;
            if (string.Equals(t.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(t.DonHang.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase) &&
                       t.DonHang.GiuGhes.Any(h => h.ThoiGianHetHan > now);
            }
            return true;
        }).ToList();

        var mappedAll = validPayments.Select(MapPaymentItem).ToList();

        // Áp dụng bộ lọc thời gian, phương thức, trạng thái, tìm kiếm, chỉ xem lệch
        IEnumerable<AdminThanhToanItemDto> filtered = mappedAll;

        if (tuNgay.HasValue)
        {
            var fromDate = tuNgay.Value.ToDateTime(TimeOnly.MinValue).Date;
            filtered = filtered.Where(x => (x.NgayThanhToan ?? x.NgayDat).Date >= fromDate);
        }

        if (denNgay.HasValue)
        {
            var toDate = denNgay.Value.ToDateTime(TimeOnly.MinValue).Date;
            filtered = filtered.Where(x => (x.NgayThanhToan ?? x.NgayDat).Date <= toDate);
        }

        if (!string.IsNullOrWhiteSpace(phuongThuc) && !string.Equals(phuongThuc, "all", StringComparison.OrdinalIgnoreCase))
        {
            var methodKey = phuongThuc.Trim().ToLowerInvariant();
            filtered = filtered.Where(x => NormalizeChannelKey(x.PhuongThuc) == methodKey);
        }

        if (!string.IsNullOrWhiteSpace(trangThai) && !string.Equals(trangThai, "all", StringComparison.OrdinalIgnoreCase))
        {
            var st = trangThai.Trim().ToLowerInvariant();
            filtered = st switch
            {
                "success" or "thanh cong" => filtered.Where(x => string.Equals(x.TrangThaiGiaoDich, "Thanh cong", StringComparison.OrdinalIgnoreCase)),
                "refunded" or "hoan tien" => filtered.Where(x => string.Equals(x.TrangThaiGiaoDich, "Hoan tien", StringComparison.OrdinalIgnoreCase)),
                "pending" or "cho thanh toan" => filtered.Where(x => string.Equals(x.TrangThaiGiaoDich, "Cho thanh toan", StringComparison.OrdinalIgnoreCase)),
                "failed" or "that bai" => filtered.Where(x => string.Equals(x.TrangThaiGiaoDich, "That bai", StringComparison.OrdinalIgnoreCase)),
                _ => filtered
            };
        }

        if (chiLech)
        {
            filtered = filtered.Where(x => x.TrangThaiDoiSoat != "KHOP");
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().TrimStart('#').ToLowerInvariant();
            filtered = filtered.Where(x =>
                x.MaGiaoDich.ToLowerInvariant().Contains(q) ||
                x.MaDonHang.ToLowerInvariant().Contains(q) ||
                x.HoTenKhach.ToLowerInvariant().Contains(q) ||
                x.SoDienThoai.ToLowerInvariant().Contains(q) ||
                x.Email.ToLowerInvariant().Contains(q) ||
                x.TenPhim.ToLowerInvariant().Contains(q) ||
                x.PhuongThuc.ToLowerInvariant().Contains(q));
        }

        var filteredList = filtered.ToList();

        // Tính tổng hợp kế toán dựa trên tập dữ liệu (nếu lọc ngày/kênh thì summary phản ánh đúng tập đang đối soát!)
        var today = DateTime.Today;
        var successItems = filteredList
            .Where(x => string.Equals(x.TrangThaiGiaoDich, "Thanh cong", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var refundedItems = filteredList
            .Where(x => string.Equals(x.TrangThaiGiaoDich, "Hoan tien", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var pendingItems = filteredList
            .Where(x => string.Equals(x.TrangThaiGiaoDich, "Cho thanh toan", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var failedItems = filteredList
            .Where(x => string.Equals(x.TrangThaiGiaoDich, "That bai", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var todaySuccess = mappedAll
            .Where(x =>
                string.Equals(x.TrangThaiGiaoDich, "Thanh cong", StringComparison.OrdinalIgnoreCase) &&
                (x.NgayThanhToan ?? x.NgayDat).Date == today)
            .ToList();

        var totalSuccessRevenue = successItems.Sum(x => x.SoTienGiaoDich);

        var summary = new AdminThanhToanSummaryDto
        {
            TongGiaoDich = filteredList.Count,
            SoGiaoDichHomNay = todaySuccess.Count,
            DoanhThuHomNay = todaySuccess.Sum(x => x.SoTienGiaoDich),
            SoGiaoDichThanhCong = successItems.Count,
            SoGiaoDichHoanTien = refundedItems.Count,
            SoGiaoDichChoXuLy = pendingItems.Count,
            SoGiaoDichThatBai = failedItems.Count,
            SoGiaoDichLech = filteredList.Count(x => x.TrangThaiDoiSoat != "KHOP"),
            TongThuThucTe = totalSuccessRevenue,
            TongTienVeThucThu = successItems.Sum(x => x.TongTienVe),
            TongTienBapNuocThucThu = successItems.Sum(x => x.TongTienSanPham),
            TongTienGiamGia = successItems.Sum(x => x.TienGiam),
            TongHoanTien = refundedItems.Sum(x => x.SoTienGiaoDich)
        };

        // Phân bổ theo từng phương thức thanh toán
        var breakdowns = filteredList
            .GroupBy(x => NormalizeChannelDisplay(x.PhuongThuc))
            .Select(g =>
            {
                var succ = g.Where(x => string.Equals(x.TrangThaiGiaoDich, "Thanh cong", StringComparison.OrdinalIgnoreCase)).ToList();
                var refd = g.Where(x => string.Equals(x.TrangThaiGiaoDich, "Hoan tien", StringComparison.OrdinalIgnoreCase)).ToList();
                var succSum = succ.Sum(x => x.SoTienGiaoDich);

                return new AdminPaymentChannelBreakdownDto
                {
                    PhuongThuc = g.Key,
                    SoGiaoDichThanhCong = succ.Count,
                    TongThuThanhCong = succSum,
                    SoGiaoDichHoanTien = refd.Count,
                    TongHoanTien = refd.Sum(x => x.SoTienGiaoDich),
                    TyTrongPhanTram = totalSuccessRevenue > 0
                        ? Math.Round((double)(succSum * 100m / totalSuccessRevenue), 1)
                        : 0
                };
            })
            .OrderByDescending(b => b.TongThuThanhCong)
            .ThenByDescending(b => b.SoGiaoDichThanhCong)
            .ToList();

        return new AdminThanhToanResponseDto
        {
            Summary = summary,
            ChannelBreakdowns = breakdowns,
            Items = filteredList
        };
    }

    private static AdminThanhToanItemDto MapPaymentItem(ThanhToan t)
    {
        var d = t.DonHang;
        var isGuest = string.Equals(d.KhachHang?.TaiKhoan?.TenDangNhap, "khachvanglai", StringComparison.OrdinalIgnoreCase);

        var customerName = !string.IsNullOrWhiteSpace(d.HoTenNguoiNhan)
            ? d.HoTenNguoiNhan
            : (d.KhachHang?.HoTen ?? "Khách vãng lai");
        var customerPhone = !string.IsNullOrWhiteSpace(d.SoDienThoaiNguoiNhan)
            ? d.SoDienThoaiNguoiNhan
            : (d.KhachHang?.SoDienThoai ?? "—");
        var customerEmail = !string.IsNullOrWhiteSpace(d.EmailNguoiNhan)
            ? d.EmailNguoiNhan
            : (isGuest ? "—" : (d.KhachHang?.TaiKhoan?.Email ?? "—"));

        var suatChieu = d.Ves.FirstOrDefault()?.SuatChieu ?? d.GiuGhes.FirstOrDefault()?.SuatChieu;
        var seatNames = d.Ves.Count > 0
            ? d.Ves.OrderBy(v => v.Ghe?.HangGhe).ThenBy(v => v.Ghe?.CotGhe).Select(v => v.Ghe?.TenGhe ?? "").Where(s => !string.IsNullOrEmpty(s)).ToList()
            : d.GiuGhes.OrderBy(h => h.Ghe?.HangGhe).ThenBy(h => h.Ghe?.CotGhe).Select(h => h.Ghe?.TenGhe ?? "").Where(s => !string.IsNullOrEmpty(s)).ToList();

        var concessionParts = d.ChiTietDonHangs
            .Select(ct => $"{ct.SoLuong} × {ct.Combo?.TenCombo ?? ct.SanPham?.TenSanPham ?? "Bắp nước"}")
            .ToList();

        // Đối soát 3 chiều: ThanhToan <-> DonHang <-> (Ve + ChiTietDonHang)
        var ticketSumFromVe = d.Ves.Sum(v => v.GiaVe);
        var productSumFromItems = d.ChiTietDonHangs.Sum(ct => ct.ThanhTien);
        var calculatedOrderTotal = Math.Max(0m, d.TongTienVe + d.TongTienSanPham - d.TienGiam);
        var diff = t.SoTien - calculatedOrderTotal;

        var txStatus = (t.TrangThai ?? "").Trim();
        var orderStatus = (d.TrangThai ?? "").Trim();

        string reconcileStatus = "KHOP";
        string reconcileNote = "Khớp 100% giữa Giao dịch, Đơn đặt vé và Chi tiết vé/bắp nước.";

        var hasAmountMismatch =
            diff != 0m ||
            t.SoTien != d.TongThanhToan ||
            (d.Ves.Count > 0 && ticketSumFromVe != d.TongTienVe) ||
            (d.ChiTietDonHangs.Count > 0 && productSumFromItems != d.TongTienSanPham);

        var isStatusConsistent =
            (string.Equals(txStatus, "Thanh cong", StringComparison.OrdinalIgnoreCase) && string.Equals(orderStatus, "Da thanh toan", StringComparison.OrdinalIgnoreCase)) ||
            (string.Equals(txStatus, "Hoan tien", StringComparison.OrdinalIgnoreCase) && string.Equals(orderStatus, "Da huy", StringComparison.OrdinalIgnoreCase)) ||
            (string.Equals(txStatus, "Cho thanh toan", StringComparison.OrdinalIgnoreCase) && string.Equals(orderStatus, "Cho thanh toan", StringComparison.OrdinalIgnoreCase)) ||
            string.Equals(txStatus, "That bai", StringComparison.OrdinalIgnoreCase);

        if (hasAmountMismatch)
        {
            reconcileStatus = "LECH_TIEN";
            reconcileNote = diff != 0m
                ? $"Chênh lệch {diff:+0,0;-0,0;0}đ giữa số tiền giao dịch ({t.SoTien:N0}đ) và tổng tính toán ({calculatedOrderTotal:N0}đ)."
                : "Tổng tiền trên đơn hàng không khớp với tổng chi tiết vé hoặc bắp nước.";
        }
        else if (!isStatusConsistent)
        {
            reconcileStatus = "LECH_TRANG_THAI";
            reconcileNote = $"Trạng thái giao dịch ({txStatus}) chưa đồng bộ với trạng thái đơn hàng ({orderStatus}).";
        }

        return new AdminThanhToanItemDto
        {
            ThanhToanId = t.ThanhToanId,
            MaGiaoDich = string.IsNullOrWhiteSpace(t.MaGiaoDich) ? $"TX-{t.ThanhToanId}" : t.MaGiaoDich,
            PhuongThuc = NormalizeChannelDisplay(t.PhuongThuc),
            SoTienGiaoDich = t.SoTien,
            TrangThaiGiaoDich = txStatus,
            NgayThanhToan = t.NgayThanhToan,

            DonHangId = d.DonHangId,
            MaDonHang = d.MaDonHang,
            NgayDat = d.NgayDat,
            TrangThaiDonHang = orderStatus,
            HoTenKhach = customerName,
            SoDienThoai = customerPhone,
            Email = customerEmail,

            TenPhim = suatChieu?.Phim?.TenPhim ?? "Chưa xác định phim",
            TenPhong = suatChieu?.PhongChieu?.TenPhong ?? "—",
            ThoiGianBatDau = suatChieu?.ThoiGianBatDau,
            DanhSachGhe = seatNames.Count > 0 ? string.Join(", ", seatNames) : "—",
            SoLuongVe = d.Ves.Count > 0 ? d.Ves.Count : d.GiuGhes.Count,
            ConcessionsSummary = concessionParts.Count > 0 ? string.Join(", ", concessionParts) : "Không kèm bắp nước",

            TongTienVe = d.TongTienVe,
            TongTienVeTheoVe = ticketSumFromVe,
            TongTienSanPham = d.TongTienSanPham,
            TongTienSanPhamTheoChiTiet = productSumFromItems,
            TienGiam = d.TienGiam,
            TongDonHangTinhToan = calculatedOrderTotal,
            TongThanhToanDonHang = d.TongThanhToan,
            ChenhLech = diff,
            TrangThaiDoiSoat = reconcileStatus,
            GhiChuDoiSoat = reconcileNote
        };
    }

    private static string NormalizeChannelDisplay(string? raw)
    {
        var lower = (raw ?? "").Trim().ToLowerInvariant();
        if (lower.Contains("momo")) return "MoMo";
        if (lower.Contains("zalo")) return "ZaloPay";
        if (lower.Contains("atm") || lower.Contains("noi dia") || lower.Contains("nội địa") || lower.Contains("napas"))
            return "Thẻ nội địa";
        if (lower.Contains("quoc te") || lower.Contains("quốc tế") || lower.Contains("visa") || lower.Contains("master") || lower.Contains("card"))
            return "Thẻ quốc tế";
        return string.IsNullOrWhiteSpace(raw) ? "Khác" : raw.Trim();
    }

    private static string NormalizeChannelKey(string? raw)
    {
        var lower = (raw ?? "").Trim().ToLowerInvariant();
        if (lower.Contains("momo")) return "momo";
        if (lower.Contains("zalo")) return "zalopay";
        if (lower.Contains("atm") || lower.Contains("noi dia") || lower.Contains("nội địa") || lower.Contains("napas"))
            return "atm";
        if (lower.Contains("quoc te") || lower.Contains("quốc tế") || lower.Contains("visa") || lower.Contains("master") || lower.Contains("card"))
            return "card";
        return lower;
    }
}
