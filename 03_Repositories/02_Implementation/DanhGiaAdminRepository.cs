using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class DanhGiaAdminRepository : IDanhGiaAdminRepository
{
    private readonly WebsiteDatVeXemPhimContext _context;

    public DanhGiaAdminRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<DanhGiaAdminOverviewDto> GetOverviewAsync()
    {
        var reviews = await _context.DanhGia
            .AsNoTracking()
            .AsSplitQuery()
            .Include(r => r.Phim)
            .Include(r => r.KhachHang)
                .ThenInclude(k => k.TaiKhoan)
            .OrderByDescending(r => r.NgayDanhGia)
            .ThenByDescending(r => r.DanhGiaId)
            .ToListAsync();

        // Xác thực tập hợp (KhachHangId, PhimId) đã từng mua vé thanh toán thành công
        var verifiedPairsList = await _context.Ves
            .AsNoTracking()
            .Where(v => v.DonHang.TrangThai == "Da thanh toan")
            .Select(v => new { v.DonHang.KhachHangId, v.SuatChieu.PhimId })
            .Distinct()
            .ToListAsync();

        var verifiedSet = verifiedPairsList
            .Select(x => (x.KhachHangId, x.PhimId))
            .ToHashSet();

        var items = reviews
            .Select(r => MapItem(r, verifiedSet.Contains((r.KhachHangId, r.PhimId))))
            .ToList();

        var visibleItems = items.Where(i => i.TrangThai).ToList();
        var total = items.Count;

        var kpi = new DanhGiaAdminKpiDto
        {
            TongDanhGia = total,
            DiemTrungBinh = visibleItems.Count > 0
                ? Math.Round(visibleItems.Average(i => i.SoSao), 1)
                : 0,
            DangHienThi = visibleItems.Count,
            DaAn = items.Count(i => !i.TrangThai),
            DanhGiaTichCuc = items.Count(i => i.SoSao >= 4),
            DanhGiaTieuCuc = items.Count(i => i.SoSao <= 2),
            DaPhanHoi = items.Count(i => !string.IsNullOrWhiteSpace(i.PhanHoiAdmin)),
            ChuaPhanHoi = items.Count(i => string.IsNullOrWhiteSpace(i.PhanHoiAdmin))
        };

        var starBuckets = Enumerable.Range(1, 5)
            .Reverse()
            .Select(star =>
            {
                var count = items.Count(i => i.SoSao == star);
                return new DanhGiaStarBucketDto
                {
                    SoSao = star,
                    SoLuong = count,
                    TyLe = total > 0 ? Math.Round(count * 100.0 / total, 1) : 0
                };
            })
            .ToList();

        var topPhims = items
            .GroupBy(i => new { i.PhimId, i.TenPhim, i.PosterPhim, i.TrangThaiPhim })
            .Select(g =>
            {
                var visible = g.Where(x => x.TrangThai).ToList();
                return new DanhGiaMovieSummaryDto
                {
                    PhimId = g.Key.PhimId,
                    TenPhim = g.Key.TenPhim,
                    Poster = g.Key.PosterPhim,
                    TrangThaiPhim = g.Key.TrangThaiPhim,
                    SoLuotDanhGia = g.Count(),
                    SoLuotHienThi = visible.Count,
                    DiemTrungBinh = visible.Count > 0
                        ? Math.Round(visible.Average(x => x.SoSao), 1)
                        : Math.Round(g.Average(x => x.SoSao), 1),
                    SoDanhGiaTieuCuc = g.Count(x => x.SoSao <= 2)
                };
            })
            .OrderByDescending(m => m.SoLuotDanhGia)
            .ThenByDescending(m => m.DiemTrungBinh)
            .ToList();

        return new DanhGiaAdminOverviewDto
        {
            Kpi = kpi,
            PhanBoSao = starBuckets,
            TopPhims = topPhims,
            Items = items
        };
    }

    public async Task<DanhGiaAdminItemDto> ToggleStatusAsync(int danhGiaId, bool trangThai)
    {
        var entity = await LoadTrackedReviewAsync(danhGiaId);
        entity.TrangThai = trangThai;
        await _context.SaveChangesAsync();

        var isVerified = await HasVerifiedTicketAsync(entity.KhachHangId, entity.PhimId);
        return MapItem(entity, isVerified);
    }

    public async Task<DanhGiaAdminItemDto> ReplyAsync(int danhGiaId, string? phanHoiAdmin)
    {
        var entity = await LoadTrackedReviewAsync(danhGiaId);
        var trimmed = string.IsNullOrWhiteSpace(phanHoiAdmin) ? null : phanHoiAdmin.Trim();

        entity.PhanHoiAdmin = trimmed;
        entity.NgayPhanHoi = trimmed != null ? DateTime.Now : null;

        await _context.SaveChangesAsync();

        var isVerified = await HasVerifiedTicketAsync(entity.KhachHangId, entity.PhimId);
        return MapItem(entity, isVerified);
    }

    public async Task DeleteAsync(int danhGiaId)
    {
        var entity = await _context.DanhGia
            .FirstOrDefaultAsync(r => r.DanhGiaId == danhGiaId)
            ?? throw new KeyNotFoundException("Không tìm thấy đánh giá phim cần xóa.");

        _context.DanhGia.Remove(entity);
        await _context.SaveChangesAsync();
    }

    // ==================== PRIVATE HELPERS ====================

    private async Task<DanhGium> LoadTrackedReviewAsync(int danhGiaId)
    {
        return await _context.DanhGia
            .AsSplitQuery()
            .Include(r => r.Phim)
            .Include(r => r.KhachHang)
                .ThenInclude(k => k.TaiKhoan)
            .FirstOrDefaultAsync(r => r.DanhGiaId == danhGiaId)
            ?? throw new KeyNotFoundException("Không tìm thấy đánh giá phim.");
    }

    private Task<bool> HasVerifiedTicketAsync(int khachHangId, int phimId)
    {
        return _context.Ves
            .AsNoTracking()
            .AnyAsync(v =>
                v.DonHang.KhachHangId == khachHangId &&
                v.DonHang.TrangThai == "Da thanh toan" &&
                v.SuatChieu.PhimId == phimId);
    }

    private static DanhGiaAdminItemDto MapItem(DanhGium r, bool isVerified)
    {
        return new DanhGiaAdminItemDto
        {
            DanhGiaId = r.DanhGiaId,
            PhimId = r.PhimId,
            TenPhim = r.Phim?.TenPhim ?? "Phim Aura Cinema",
            PosterPhim = r.Phim?.Poster,
            TrangThaiPhim = r.Phim?.TrangThai ?? "Dang chieu",
            KhachHangId = r.KhachHangId,
            MaThanhVien = $"#KH-{r.KhachHangId:D4}",
            TenKhachHang = r.KhachHang?.HoTen ?? "Khách hàng",
            EmailKhachHang = r.KhachHang?.TaiKhoan?.Email ?? "",
            TrangThaiTaiKhoan = r.KhachHang?.TaiKhoan?.TrangThai ?? true,
            SoSao = r.SoSao,
            NoiDung = r.NoiDung ?? string.Empty,
            NgayDanhGia = r.NgayDanhGia,
            TrangThai = r.TrangThai,
            PhanHoiAdmin = r.PhanHoiAdmin,
            NgayPhanHoi = r.NgayPhanHoi,
            DaXacThucMuaVe = isVerified
        };
    }
}
