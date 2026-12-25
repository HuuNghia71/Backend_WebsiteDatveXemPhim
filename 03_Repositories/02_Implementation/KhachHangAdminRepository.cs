using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class KhachHangAdminRepository : IKhachHangAdminRepository
{
    private readonly WebsiteDatVeXemPhimContext _context;
    private readonly PasswordHasher<TaiKhoan> _passwordHasher = new();

    public KhachHangAdminRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<KhachHangAdminOverviewDto> GetOverviewAsync()
    {
        var now = DateTime.Now;
        var customers = await _context.KhachHangs
            .AsNoTracking()
            .AsSplitQuery()
            .Include(k => k.TaiKhoan)
                .ThenInclude(t => t.VaiTro)
            .Include(k => k.DonHangs)
                .ThenInclude(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
            .Include(k => k.DanhGia)
            .Where(k => k.TaiKhoan.VaiTro.TenVaiTro == "Customer")
            .OrderByDescending(k => k.TaiKhoan.NgayTao)
            .ThenByDescending(k => k.KhachHangId)
            .ToListAsync();

        var items = customers
            .Select(k => MapSummaryItem(k, now))
            .OrderBy(i => i.LaKhachVangLai ? 1 : 0)
            .ThenByDescending(i => i.TongChiTieu)
            .ThenByDescending(i => i.NgayTao)
            .ToList();

        var members = items.Where(i => !i.LaKhachVangLai).ToList();
        var cutoff30Days = now.AddDays(-30);

        var kpi = new KhachHangAdminKpiDto
        {
            TongKhachHang = members.Count,
            DangHoatDong = members.Count(m => m.TrangThai),
            DaKhoa = members.Count(m => !m.TrangThai),
            KhachMoi30Ngay = members.Count(m => m.NgayTao >= cutoff30Days),
            TongChiTieuThanhVien = members.Sum(m => m.TongChiTieu),
            KhachVipCount = members.Count(m => m.HangCode is "gold" or "diamond"),
            SoHangKimCuong = members.Count(m => m.HangCode == "diamond"),
            SoHangVang = members.Count(m => m.HangCode == "gold"),
            SoHangBac = members.Count(m => m.HangCode == "silver"),
            SoHangThanhVien = members.Count(m => m.HangCode == "member")
        };

        return new KhachHangAdminOverviewDto
        {
            Kpi = kpi,
            Items = items
        };
    }

    public async Task<KhachHangAdminDetailDto?> GetDetailByIdAsync(int khachHangId)
    {
        var now = DateTime.Now;
        var entity = await _context.KhachHangs
            .AsNoTracking()
            .AsSplitQuery()
            .Include(k => k.TaiKhoan)
                .ThenInclude(t => t.VaiTro)
            .Include(k => k.DonHangs)
                .ThenInclude(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
                        .ThenInclude(sc => sc.Phim)
            .Include(k => k.DonHangs)
                .ThenInclude(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
                        .ThenInclude(sc => sc.PhongChieu)
            .Include(k => k.DonHangs)
                .ThenInclude(d => d.Ves)
                    .ThenInclude(v => v.Ghe)
            .Include(k => k.DonHangs)
                .ThenInclude(d => d.ThanhToans)
            .Include(k => k.DanhGia)
                .ThenInclude(r => r.Phim)
            .FirstOrDefaultAsync(k => k.KhachHangId == khachHangId && k.TaiKhoan.VaiTro.TenVaiTro == "Customer");

        if (entity == null)
        {
            return null;
        }

        var summary = MapSummaryItem(entity, now);

        var orders = entity.DonHangs
            .Where(d =>
                d.Ves.Count > 0 &&
                (string.Equals(d.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(d.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(d.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(d => d.NgayDat)
            .ThenByDescending(d => d.DonHangId)
            .Select(d =>
            {
                var firstTicket = d.Ves.FirstOrDefault();
                var sc = firstTicket?.SuatChieu;
                var latestPayment = d.ThanhToans
                    .OrderByDescending(t => string.Equals(t.TrangThai, "Thanh cong", StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(t => t.ThanhToanId)
                    .FirstOrDefault();

                return new KhachHangAdminOrderDto
                {
                    DonHangId = d.DonHangId,
                    MaDonHang = d.MaDonHang,
                    NgayDat = d.NgayDat,
                    TrangThai = d.TrangThai,
                    TenPhim = sc?.Phim?.TenPhim ?? "Phim Aura Cinema",
                    TenPhong = sc?.PhongChieu?.TenPhong ?? "—",
                    ThoiGianBatDau = sc?.ThoiGianBatDau,
                    DanhSachGhe = d.Ves
                        .OrderBy(v => v.Ghe?.HangGhe)
                        .ThenBy(v => v.Ghe?.CotGhe)
                        .Select(v => v.Ghe?.TenGhe ?? "")
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .ToList(),
                    PhuongThucThanhToan = latestPayment?.PhuongThuc ?? "Trực tuyến",
                    TongTienVe = d.TongTienVe,
                    TongTienSanPham = d.TongTienSanPham,
                    TienGiam = d.TienGiam,
                    TongThanhToan = d.TongThanhToan
                };
            })
            .ToList();

        var reviews = entity.DanhGia
            .OrderByDescending(r => r.NgayDanhGia)
            .ThenByDescending(r => r.DanhGiaId)
            .Select(r => new KhachHangAdminReviewDto
            {
                DanhGiaId = r.DanhGiaId,
                PhimId = r.PhimId,
                TenPhim = r.Phim?.TenPhim ?? "Phim Aura Cinema",
                Poster = r.Phim?.Poster,
                SoSao = r.SoSao,
                NoiDung = r.NoiDung ?? string.Empty,
                NgayDanhGia = r.NgayDanhGia,
                TrangThai = r.TrangThai,
                PhanHoiAdmin = r.PhanHoiAdmin
            })
            .ToList();

        return new KhachHangAdminDetailDto
        {
            KhachHangId = summary.KhachHangId,
            TaiKhoanId = summary.TaiKhoanId,
            MaThanhVien = summary.MaThanhVien,
            TenDangNhap = summary.TenDangNhap,
            Email = summary.Email,
            HoTen = summary.HoTen,
            SoDienThoai = summary.SoDienThoai,
            NgaySinh = summary.NgaySinh,
            GioiTinh = summary.GioiTinh,
            DiaChi = summary.DiaChi,
            TrangThai = summary.TrangThai,
            NgayTao = summary.NgayTao,
            LaKhachVangLai = summary.LaKhachVangLai,
            DiemTichLuy = summary.DiemTichLuy,
            HangThanhVien = summary.HangThanhVien,
            HangCode = summary.HangCode,
            TongChiTieu = summary.TongChiTieu,
            SoDonThanhCong = summary.SoDonThanhCong,
            SoDonDaHuy = summary.SoDonDaHuy,
            TongSoVe = summary.TongSoVe,
            SoVeSapChieu = summary.SoVeSapChieu,
            SoDanhGia = summary.SoDanhGia,
            LanDatGanNhat = summary.LanDatGanNhat,
            DonHangs = orders,
            DanhGias = reviews
        };
    }

    public async Task<KhachHangAdminItemDto> UpdateAsync(int khachHangId, UpdateKhachHangAdminRequestDto request)
    {
        var entity = await LoadTrackedCustomerAsync(khachHangId);
        EnsureNotGuestAccount(entity, "Không thể chỉnh sửa hồ sơ tài khoản hệ thống Khách vãng lai.");

        entity.HoTen = request.HoTen.Trim();
        entity.SoDienThoai = string.IsNullOrWhiteSpace(request.SoDienThoai) ? null : request.SoDienThoai.Trim();
        entity.NgaySinh = request.NgaySinh;
        entity.GioiTinh = string.IsNullOrWhiteSpace(request.GioiTinh) ? null : request.GioiTinh.Trim();
        entity.DiaChi = string.IsNullOrWhiteSpace(request.DiaChi) ? null : request.DiaChi.Trim();

        await _context.SaveChangesAsync();
        return MapSummaryItem(entity, DateTime.Now);
    }

    public async Task<KhachHangAdminItemDto> ToggleStatusAsync(int khachHangId, bool trangThai)
    {
        var entity = await LoadTrackedCustomerAsync(khachHangId);
        EnsureNotGuestAccount(entity, "Không thể khóa hoặc thay đổi trạng thái tài khoản hệ thống Khách vãng lai (đang dùng cho đặt vé không cần đăng nhập).");

        entity.TaiKhoan.TrangThai = trangThai;
        await _context.SaveChangesAsync();
        return MapSummaryItem(entity, DateTime.Now);
    }

    public async Task ResetPasswordAsync(int khachHangId, string matKhauMoi)
    {
        var entity = await LoadTrackedCustomerAsync(khachHangId);
        EnsureNotGuestAccount(entity, "Không thể đặt lại mật khẩu tài khoản hệ thống Khách vãng lai.");

        entity.TaiKhoan.MatKhauHash = _passwordHasher.HashPassword(entity.TaiKhoan, matKhauMoi);
        await _context.SaveChangesAsync();
    }

    // ==================== PRIVATE HELPERS ====================

    private async Task<KhachHang> LoadTrackedCustomerAsync(int khachHangId)
    {
        var entity = await _context.KhachHangs
            .AsSplitQuery()
            .Include(k => k.TaiKhoan)
                .ThenInclude(t => t.VaiTro)
            .Include(k => k.DonHangs)
                .ThenInclude(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
            .Include(k => k.DanhGia)
            .FirstOrDefaultAsync(k => k.KhachHangId == khachHangId);

        if (entity == null)
        {
            throw new KeyNotFoundException("Không tìm thấy khách hàng.");
        }

        if (!string.Equals(entity.TaiKhoan.VaiTro.TenVaiTro, "Customer", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Không thể thao tác tài khoản quản trị từ mục Quản lý khách hàng.");
        }

        return entity;
    }

    private static void EnsureNotGuestAccount(KhachHang entity, string message)
    {
        if (IsGuestAccount(entity.TaiKhoan.TenDangNhap))
        {
            throw new InvalidOperationException(message);
        }
    }

    private static bool IsGuestAccount(string? tenDangNhap)
        => string.Equals(tenDangNhap?.Trim(), "khachvanglai", StringComparison.OrdinalIgnoreCase);

    private static KhachHangAdminItemDto MapSummaryItem(KhachHang k, DateTime now)
    {
        var isGuest = IsGuestAccount(k.TaiKhoan.TenDangNhap);

        var paidOrders = k.DonHangs
            .Where(d => d.Ves.Count > 0 && string.Equals(d.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var cancelledOrders = k.DonHangs
            .Where(d => d.Ves.Count > 0 &&
                        (string.Equals(d.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(d.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var totalSpent = paidOrders.Sum(d => d.TongThanhToan);
        var points = isGuest ? 0 : (int)Math.Floor(totalSpent / 10000m);

        var (tierName, tierCode) = ResolveTier(points, isGuest);

        var totalTickets = paidOrders.Sum(d => d.Ves.Count);
        var upcomingTickets = paidOrders.Sum(d =>
            d.Ves.Count(v =>
                string.Equals(v.TrangThai, "Con hieu luc", StringComparison.OrdinalIgnoreCase) &&
                v.SuatChieu != null &&
                v.SuatChieu.ThoiGianBatDau > now));

        var lastOrderDate = paidOrders
            .Select(d => (DateTime?)d.NgayDat)
            .OrderByDescending(dt => dt)
            .FirstOrDefault();

        return new KhachHangAdminItemDto
        {
            KhachHangId = k.KhachHangId,
            TaiKhoanId = k.TaiKhoanId,
            MaThanhVien = isGuest ? "GUEST-SYS" : $"#KH-{k.KhachHangId:D4}",
            TenDangNhap = k.TaiKhoan.TenDangNhap,
            Email = k.TaiKhoan.Email,
            HoTen = k.HoTen,
            SoDienThoai = k.SoDienThoai,
            NgaySinh = k.NgaySinh,
            GioiTinh = k.GioiTinh,
            DiaChi = k.DiaChi,
            TrangThai = k.TaiKhoan.TrangThai,
            NgayTao = k.TaiKhoan.NgayTao,
            LaKhachVangLai = isGuest,
            DiemTichLuy = points,
            HangThanhVien = tierName,
            HangCode = tierCode,
            TongChiTieu = totalSpent,
            SoDonThanhCong = paidOrders.Count,
            SoDonDaHuy = cancelledOrders.Count,
            TongSoVe = totalTickets,
            SoVeSapChieu = upcomingTickets,
            SoDanhGia = k.DanhGia.Count,
            LanDatGanNhat = lastOrderDate
        };
    }

    private static (string Name, string Code) ResolveTier(int points, bool isGuest)
    {
        if (isGuest) return ("Khách vãng lai", "guest");
        if (points >= 300) return ("Hạng Kim Cương", "diamond");
        if (points >= 150) return ("Hạng Vàng", "gold");
        if (points >= 50) return ("Hạng Bạc", "silver");
        return ("Thành viên", "member");
    }
}
