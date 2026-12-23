using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class SuatChieuRepository : ISuatChieuRepository
{
    private readonly WebsiteDatVeXemPhimContext _context;

    public SuatChieuRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<List<SuatChieu>> GetAllWithDetailsAsync(
        string? search = null,
        DateOnly? ngay = null,
        int? phongChieuId = null,
        int? phimId = null,
        string? trangThai = null)
    {
        var query = _context.SuatChieus
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Phim)
            .Include(s => s.PhongChieu)
                .ThenInclude(pc => pc.Ghes)
            .Include(s => s.Ves)
            .Include(s => s.GiuGhes)
            .AsQueryable();

        if (ngay.HasValue)
        {
            var startOfDay = ngay.Value.ToDateTime(TimeOnly.MinValue);
            var nextDay = ngay.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(s => s.ThoiGianBatDau >= startOfDay && s.ThoiGianBatDau < nextDay);
        }

        if (phongChieuId.HasValue)
        {
            query = query.Where(s => s.PhongChieuId == phongChieuId.Value);
        }

        if (phimId.HasValue)
        {
            query = query.Where(s => s.PhimId == phimId.Value);
        }

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            query = query.Where(s => s.TrangThai == trangThai);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLower();
            query = query.Where(s =>
                s.Phim.TenPhim.ToLower().Contains(kw) ||
                s.PhongChieu.TenPhong.ToLower().Contains(kw));
        }

        return await query
            .OrderBy(s => s.ThoiGianBatDau)
            .ThenBy(s => s.PhongChieu.TenPhong)
            .ToListAsync();
    }

    public async Task<SuatChieu?> GetByIdWithDetailsAsync(int id)
    {
        return await _context.SuatChieus
            .AsSplitQuery()
            .Include(s => s.Phim)
            .Include(s => s.PhongChieu)
                .ThenInclude(pc => pc.Ghes)
            .Include(s => s.Ves)
            .Include(s => s.GiuGhes)
            .FirstOrDefaultAsync(s => s.SuatChieuId == id);
    }

    public async Task<SuatChieu?> GetByIdWithSeatMapAsync(int id)
    {
        return await _context.SuatChieus
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Phim)
            .Include(s => s.PhongChieu)
                .ThenInclude(pc => pc.Ghes)
                    .ThenInclude(g => g.LoaiGhe)
            .Include(s => s.Ves)
            .Include(s => s.GiuGhes)
            .FirstOrDefaultAsync(s => s.SuatChieuId == id);
    }

    public async Task<List<SuatChieu>> GetRoomShowtimesAroundDateAsync(
        int phongChieuId,
        DateTime centerDate,
        int? excludeSuatChieuId = null)
    {
        var windowStart = centerDate.Date.AddDays(-1);
        var windowEnd = centerDate.Date.AddDays(2);

        return await _context.SuatChieus
            .Include(s => s.Phim)
            .Where(s =>
                s.PhongChieuId == phongChieuId &&
                s.TrangThai != "Da huy" &&
                s.ThoiGianBatDau >= windowStart &&
                s.ThoiGianBatDau < windowEnd &&
                (!excludeSuatChieuId.HasValue || s.SuatChieuId != excludeSuatChieuId.Value))
            .OrderBy(s => s.ThoiGianBatDau)
            .ToListAsync();
    }

    public async Task<Phim?> GetPhimByIdAsync(int phimId)
    {
        return await _context.Phims.FirstOrDefaultAsync(p => p.PhimId == phimId);
    }

    public async Task<PhongChieu?> GetPhongChieuByIdAsync(int phongChieuId)
    {
        return await _context.PhongChieus.FirstOrDefaultAsync(p => p.PhongChieuId == phongChieuId);
    }

    public async Task<List<LoaiGhe>> GetLoaiGhesAsync()
    {
        return await _context.LoaiGhes.OrderBy(l => l.LoaiGheId).ToListAsync();
    }

    public async Task<SuatChieu> AddAsync(SuatChieu entity)
    {
        _context.SuatChieus.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(SuatChieu entity)
    {
        if (entity.GiuGhes.Count > 0)
        {
            _context.GiuGhes.RemoveRange(entity.GiuGhes);
        }
        _context.SuatChieus.Remove(entity);
        await _context.SaveChangesAsync();
    }
}
