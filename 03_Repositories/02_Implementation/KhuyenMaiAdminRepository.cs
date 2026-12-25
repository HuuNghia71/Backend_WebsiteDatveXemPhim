using System.Text.RegularExpressions;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class KhuyenMaiAdminRepository : IKhuyenMaiAdminRepository
{
    private static readonly Regex PromoCodeRegex = new(@"^[A-Z0-9_-]{3,30}$", RegexOptions.Compiled);
    private readonly WebsiteDatVeXemPhimContext _context;

    public KhuyenMaiAdminRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<KhuyenMaiAdminOverviewDto> GetOverviewAsync()
    {
        var now = DateTime.Now;

        var promos = await _context.KhuyenMais
            .AsNoTracking()
            .OrderByDescending(k => k.TrangThai)
            .ThenByDescending(k => k.KhuyenMaiId)
            .ToListAsync();

        var usageList = await _context.DonHangs
            .AsNoTracking()
            .Where(d => d.KhuyenMaiId != null)
            .GroupBy(d => d.KhuyenMaiId!.Value)
            .Select(g => new PromoUsageStats
            {
                KhuyenMaiId = g.Key,
                TongDonLienKet = g.Count(),
                SoLuotDaDung = g.Count(d => d.TrangThai == "Da thanh toan"),
                TongTienDaGiam = g.Where(d => d.TrangThai == "Da thanh toan").Sum(d => (decimal?)d.TienGiam) ?? 0m,
                TongDoanhThuTuMa = g.Where(d => d.TrangThai == "Da thanh toan").Sum(d => (decimal?)d.TongThanhToan) ?? 0m
            })
            .ToListAsync();

        var usageMap = usageList.ToDictionary(x => x.KhuyenMaiId);

        var items = promos
            .Select(km => MapItem(km, usageMap.GetValueOrDefault(km.KhuyenMaiId), now))
            .ToList();

        var summary = new KhuyenMaiAdminSummaryDto
        {
            TongChuongTrinh = items.Count,
            DangHoatDong = items.Count(x => x.TrangThaiHienThi == "DangHoatDong"),
            SapDienRa = items.Count(x => x.TrangThaiHienThi == "SapDienRa"),
            HetHanHoacHetLuot = items.Count(x => x.TrangThaiHienThi == "HetHan" || x.TrangThaiHienThi == "HetLuot"),
            TamNgung = items.Count(x => x.TrangThaiHienThi == "TamNgung"),
            TongLuotDaDung = items.Sum(x => x.SoLuotDaDung),
            TongTienDaGiam = items.Sum(x => x.TongTienDaGiam)
        };

        return new KhuyenMaiAdminOverviewDto
        {
            Summary = summary,
            Items = items
        };
    }

    public async Task<KhuyenMaiAdminItemDto?> GetByIdAsync(int id)
    {
        var km = await _context.KhuyenMais
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.KhuyenMaiId == id);

        if (km == null) return null;

        var stats = await GetUsageStatsAsync(id);
        return MapItem(km, stats, DateTime.Now);
    }

    public async Task<KhuyenMaiAdminItemDto> CreateAsync(CreateUpdateKhuyenMaiDto request)
    {
        var normalized = ValidateAndNormalize(request, isCreate: true);

        var existsCode = await _context.KhuyenMais
            .AsNoTracking()
            .AnyAsync(k => k.MaKhuyenMai.ToUpper() == normalized.MaKhuyenMai);

        if (existsCode)
        {
            throw new InvalidOperationException(
                $"Mã khuyến mãi '{normalized.MaKhuyenMai}' đã tồn tại. Vui lòng chọn mã khác.");
        }

        var entity = new KhuyenMai
        {
            MaKhuyenMai = normalized.MaKhuyenMai,
            TenKhuyenMai = normalized.TenKhuyenMai,
            LoaiGiamGia = normalized.LoaiGiamGia,
            GiaTriGiam = normalized.GiaTriGiam,
            DonHangToiThieu = normalized.DonHangToiThieu,
            GiamToiDa = normalized.GiamToiDa,
            NgayBatDau = normalized.NgayBatDau,
            NgayKetThuc = normalized.NgayKetThuc,
            SoLuong = normalized.SoLuong,
            TrangThai = normalized.TrangThai,
            ChiDanhChoThanhVien = normalized.ChiDanhChoThanhVien,
            ThuApDung = normalized.ThuApDung,
            NgayApDungDacBiet = normalized.NgayApDungDacBiet
        };

        _context.KhuyenMais.Add(entity);
        await _context.SaveChangesAsync();

        return MapItem(entity, null, DateTime.Now);
    }

    public async Task<KhuyenMaiAdminItemDto> UpdateAsync(int id, CreateUpdateKhuyenMaiDto request)
    {
        var entity = await _context.KhuyenMais
            .FirstOrDefaultAsync(k => k.KhuyenMaiId == id)
            ?? throw new KeyNotFoundException("Không tìm thấy chương trình khuyến mãi.");

        var normalized = ValidateAndNormalize(request, isCreate: false);

        var stats = await GetUsageStatsAsync(id);
        var hasLinkedOrders = stats.TongDonLienKet > 0;

        if (hasLinkedOrders)
        {
            if (!string.Equals(entity.MaKhuyenMai, normalized.MaKhuyenMai, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Mã '{entity.MaKhuyenMai}' đã phát sinh {stats.TongDonLienKet} đơn hàng nên không thể đổi mã code. Bạn vẫn có thể sửa tên, gia hạn thời gian, tăng lượt dùng hoặc tạm ngưng.");
            }

            if (!string.Equals(entity.LoaiGiamGia, normalized.LoaiGiamGia, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Mã '{entity.MaKhuyenMai}' đã có đơn hàng sử dụng nên không thể đổi hình thức giảm giá (% ↔ Tiền mặt) để đảm bảo đối soát kế toán.");
            }
        }
        else
        {
            var duplicateCode = await _context.KhuyenMais
                .AsNoTracking()
                .AnyAsync(k => k.KhuyenMaiId != id && k.MaKhuyenMai.ToUpper() == normalized.MaKhuyenMai);

            if (duplicateCode)
            {
                throw new InvalidOperationException(
                    $"Mã khuyến mãi '{normalized.MaKhuyenMai}' đã tồn tại ở chương trình khác.");
            }

            entity.MaKhuyenMai = normalized.MaKhuyenMai;
            entity.LoaiGiamGia = normalized.LoaiGiamGia;
        }

        entity.TenKhuyenMai = normalized.TenKhuyenMai;
        entity.GiaTriGiam = normalized.GiaTriGiam;
        entity.DonHangToiThieu = normalized.DonHangToiThieu;
        entity.GiamToiDa = normalized.GiamToiDa;
        entity.NgayBatDau = normalized.NgayBatDau;
        entity.NgayKetThuc = normalized.NgayKetThuc;
        entity.SoLuong = normalized.SoLuong;
        entity.TrangThai = normalized.TrangThai;
        entity.ChiDanhChoThanhVien = normalized.ChiDanhChoThanhVien;
        entity.ThuApDung = normalized.ThuApDung;
        entity.NgayApDungDacBiet = normalized.NgayApDungDacBiet;

        await _context.SaveChangesAsync();

        return MapItem(entity, stats, DateTime.Now);
    }

    public async Task<KhuyenMaiAdminItemDto> ToggleStatusAsync(int id, bool trangThai)
    {
        var entity = await _context.KhuyenMais
            .FirstOrDefaultAsync(k => k.KhuyenMaiId == id)
            ?? throw new KeyNotFoundException("Không tìm thấy chương trình khuyến mãi.");

        if (trangThai && entity.NgayKetThuc <= DateTime.Now)
        {
            throw new InvalidOperationException(
                "Chương trình khuyến mãi đã hết hạn sử dụng. Vui lòng chỉnh sửa gia hạn Ngày kết thúc trước khi kích hoạt lại.");
        }

        if (trangThai && entity.SoLuong.HasValue && entity.SoLuong.Value <= 0)
        {
            throw new InvalidOperationException(
                "Mã khuyến mãi đã hết lượt sử dụng (Số lượng = 0). Vui lòng bổ sung số lượng trước khi kích hoạt lại.");
        }

        entity.TrangThai = trangThai;
        await _context.SaveChangesAsync();

        var stats = await GetUsageStatsAsync(id);
        return MapItem(entity, stats, DateTime.Now);
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _context.KhuyenMais
            .FirstOrDefaultAsync(k => k.KhuyenMaiId == id)
            ?? throw new KeyNotFoundException("Không tìm thấy chương trình khuyến mãi cần xóa.");

        var linkedOrdersCount = await _context.DonHangs
            .AsNoTracking()
            .CountAsync(d => d.KhuyenMaiId == id);

        if (linkedOrdersCount > 0)
        {
            throw new InvalidOperationException(
                $"Không thể xóa mã '{entity.MaKhuyenMai}' vì đã có {linkedOrdersCount} đơn hàng áp dụng mã này. Vui lòng chuyển sang trạng thái 'Tạm ngưng' để bảo toàn lịch sử đối soát.");
        }

        _context.KhuyenMais.Remove(entity);
        await _context.SaveChangesAsync();
    }

    // ==================== PRIVATE HELPERS ====================

    private async Task<PromoUsageStats> GetUsageStatsAsync(int khuyenMaiId)
    {
        var orders = await _context.DonHangs
            .AsNoTracking()
            .Where(d => d.KhuyenMaiId == khuyenMaiId)
            .Select(d => new { d.TrangThai, d.TienGiam, d.TongThanhToan })
            .ToListAsync();

        var paid = orders.Where(o => o.TrangThai == "Da thanh toan").ToList();
        return new PromoUsageStats
        {
            KhuyenMaiId = khuyenMaiId,
            TongDonLienKet = orders.Count,
            SoLuotDaDung = paid.Count,
            TongTienDaGiam = paid.Sum(o => o.TienGiam),
            TongDoanhThuTuMa = paid.Sum(o => o.TongThanhToan)
        };
    }

    private static CreateUpdateKhuyenMaiDto ValidateAndNormalize(CreateUpdateKhuyenMaiDto input, bool isCreate)
    {
        if (input == null)
        {
            throw new ArgumentException("Dữ liệu khuyến mãi không hợp lệ.");
        }

        var code = (input.MaKhuyenMai ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Vui lòng nhập Mã khuyến mãi.");
        }
        if (!PromoCodeRegex.IsMatch(code))
        {
            throw new ArgumentException(
                "Mã khuyến mãi dài 3–30 ký tự, chỉ gồm chữ in hoa không dấu (A-Z), số (0-9), dấu gạch ngang (-) hoặc gạch dưới (_).");
        }

        var name = (input.TenKhuyenMai ?? string.Empty).Trim();
        if (name.Length < 3 || name.Length > 150)
        {
            throw new ArgumentException("Tên chương trình khuyến mãi phải từ 3 đến 150 ký tự.");
        }

        var typeRaw = (input.LoaiGiamGia ?? string.Empty).Trim().ToUpperInvariant();
        if (typeRaw != "PERCENT" && typeRaw != "FIXED")
        {
            throw new ArgumentException("Loại giảm giá chỉ chấp nhận 'PERCENT' (theo %) hoặc 'FIXED' (tiền cố định).");
        }

        if (input.GiaTriGiam <= 0)
        {
            throw new ArgumentException("Giá trị giảm phải lớn hơn 0.");
        }

        if (typeRaw == "PERCENT" && input.GiaTriGiam > 100)
        {
            throw new ArgumentException("Mức giảm theo phần trăm không được vượt quá 100%.");
        }

        if (typeRaw == "FIXED" && input.GiaTriGiam > 50_000_000m)
        {
            throw new ArgumentException("Mức giảm tiền mặt cố định không hợp lệ (tối đa 50,000,000đ).");
        }

        if (input.DonHangToiThieu < 0)
        {
            throw new ArgumentException("Giá trị đơn hàng tối thiểu không được âm.");
        }

        decimal? maxDiscount = null;
        if (typeRaw == "PERCENT" && input.GiamToiDa.HasValue)
        {
            if (input.GiamToiDa.Value <= 0)
            {
                throw new ArgumentException("Mức giảm tối đa (nếu thiết lập) phải lớn hơn 0đ.");
            }
            maxDiscount = Math.Round(input.GiamToiDa.Value, 2);
        }

        if (input.NgayKetThuc <= input.NgayBatDau)
        {
            throw new ArgumentException("Ngày kết thúc phải lớn hơn Ngày bắt đầu.");
        }

        int? quantity = input.SoLuong;
        if (quantity.HasValue)
        {
            if (isCreate && quantity.Value <= 0)
            {
                throw new ArgumentException("Số lượng mã khi tạo mới phải lớn hơn 0 (hoặc để trống nếu không giới hạn).");
            }
            if (!isCreate && quantity.Value < 0)
            {
                throw new ArgumentException("Số lượng mã không được âm.");
            }
        }

        string? normalizedDays = null;
        if (!string.IsNullOrWhiteSpace(input.ThuApDung))
        {
            var validDays = input.ThuApDung
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var d) ? d : -1)
                .Where(d => d >= 0 && d <= 6)
                .Distinct()
                .OrderBy(d => d == 0 ? 7 : d)
                .ToList();

            if (validDays.Count > 0 && validDays.Count < 7)
            {
                normalizedDays = string.Join(",", validDays);
            }
        }

        if (input.NgayApDungDacBiet.HasValue)
        {
            var spDate = input.NgayApDungDacBiet.Value;
            if (spDate < DateOnly.FromDateTime(input.NgayBatDau) || spDate > DateOnly.FromDateTime(input.NgayKetThuc))
            {
                throw new ArgumentException(
                    "Ngày áp dụng đặc biệt phải nằm trong khoảng từ Ngày bắt đầu đến Ngày kết thúc.");
            }
        }

        return new CreateUpdateKhuyenMaiDto
        {
            MaKhuyenMai = code,
            TenKhuyenMai = name,
            LoaiGiamGia = typeRaw,
            GiaTriGiam = Math.Round(input.GiaTriGiam, 2),
            DonHangToiThieu = Math.Round(input.DonHangToiThieu, 2),
            GiamToiDa = maxDiscount,
            NgayBatDau = input.NgayBatDau,
            NgayKetThuc = input.NgayKetThuc,
            SoLuong = quantity,
            TrangThai = input.TrangThai,
            ChiDanhChoThanhVien = input.ChiDanhChoThanhVien,
            ThuApDung = normalizedDays,
            NgayApDungDacBiet = input.NgayApDungDacBiet
        };
    }

    private static KhuyenMaiAdminItemDto MapItem(KhuyenMai km, PromoUsageStats? stats, DateTime now)
    {
        var (statusCode, statusLabel) = ComputeRuntimeStatus(km, now);
        var linkedCount = stats?.TongDonLienKet ?? 0;

        return new KhuyenMaiAdminItemDto
        {
            KhuyenMaiId = km.KhuyenMaiId,
            MaKhuyenMai = km.MaKhuyenMai,
            TenKhuyenMai = km.TenKhuyenMai,
            LoaiGiamGia = km.LoaiGiamGia,
            GiaTriGiam = km.GiaTriGiam,
            DonHangToiThieu = km.DonHangToiThieu,
            GiamToiDa = km.GiamToiDa,
            NgayBatDau = km.NgayBatDau,
            NgayKetThuc = km.NgayKetThuc,
            SoLuong = km.SoLuong,
            TrangThai = km.TrangThai,
            ChiDanhChoThanhVien = km.ChiDanhChoThanhVien,
            ThuApDung = km.ThuApDung,
            NgayApDungDacBiet = km.NgayApDungDacBiet,
            TrangThaiHienThi = statusCode,
            NhanTrangThai = statusLabel,
            SoLuotDaDung = stats?.SoLuotDaDung ?? 0,
            TongDonLienKet = linkedCount,
            TongTienDaGiam = stats?.TongTienDaGiam ?? 0m,
            TongDoanhThuTuMa = stats?.TongDoanhThuTuMa ?? 0m,
            CoTheXoa = linkedCount == 0
        };
    }

    private static (string Code, string Label) ComputeRuntimeStatus(KhuyenMai km, DateTime now)
    {
        if (!km.TrangThai)
        {
            return ("TamNgung", "Tạm ngưng");
        }

        if (km.NgayKetThuc < now)
        {
            return ("HetHan", "Đã hết hạn");
        }

        if (km.SoLuong.HasValue && km.SoLuong.Value <= 0)
        {
            return ("HetLuot", "Đã hết lượt");
        }

        if (km.NgayBatDau > now)
        {
            return ("SapDienRa", "Sắp diễn ra");
        }

        return ("DangHoatDong", "Đang hoạt động");
    }

    private sealed class PromoUsageStats
    {
        public int KhuyenMaiId { get; set; }
        public int TongDonLienKet { get; set; }
        public int SoLuotDaDung { get; set; }
        public decimal TongTienDaGiam { get; set; }
        public decimal TongDoanhThuTuMa { get; set; }
    }
}
