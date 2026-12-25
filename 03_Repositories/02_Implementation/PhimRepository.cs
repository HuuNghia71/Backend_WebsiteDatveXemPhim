using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class PhimRepository : IPhimRepository
{
    private readonly WebsiteDatVeXemPhimContext _context;

    public PhimRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<(List<Phim> Items, int TotalCount, int TotalAllCount)> GetPagedWithDetailsAsync(
        string? search = null,
        string? trangThai = null,
        int? theLoaiId = null,
        int page = 1,
        int pageSize = 9)
    {
        var totalAllCount = await _context.Phims.CountAsync();

        var query = _context.Phims
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.TheLoais)
            .Include(p => p.DanhGia)
            .Include(p => p.SuatChieus)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            query = query.Where(p => p.TrangThai == trangThai);
        }

        if (theLoaiId.HasValue)
        {
            query = query.Where(p => p.TheLoais.Any(t => t.TheLoaiId == theLoaiId.Value));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLower();
            query = query.Where(p =>
                p.TenPhim.ToLower().Contains(kw) ||
                (p.DaoDien != null && p.DaoDien.ToLower().Contains(kw)) ||
                (p.DienVien != null && p.DienVien.ToLower().Contains(kw)) ||
                p.TheLoais.Any(t => t.TenTheLoai.ToLower().Contains(kw)));
        }

        var totalCount = await query.CountAsync();

        var safePageSize = pageSize <= 0 ? 9 : Math.Min(pageSize, 100);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)safePageSize));
        var safePage = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(p => p.PhimId)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync();

        return (items, totalCount, totalAllCount);
    }

    public async Task<Phim?> GetByIdWithDetailsAsync(int id)
    {
        return await _context.Phims
            .AsSplitQuery()
            .Include(p => p.TheLoais)
            .Include(p => p.DanhGia)
            .Include(p => p.SuatChieus)
                .ThenInclude(s => s.Ves)
            .Include(p => p.SuatChieus)
                .ThenInclude(s => s.GiuGhes)
            .FirstOrDefaultAsync(p => p.PhimId == id);
    }

    public async Task<List<Phim>> GetFeaturedCandidatesAsync()
    {
        return await _context.Phims
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.TheLoais)
            .Include(p => p.DanhGia)
            .Include(p => p.SuatChieus)
                .ThenInclude(s => s.Ves)
            .OrderBy(p => p.PhimId)
            .ToListAsync();
    }

    public async Task<List<SuatChieu>> GetSuatChieusByPhimAndDateAsync(int phimId, DateOnly ngay)
    {
        var startOfDay = ngay.ToDateTime(TimeOnly.MinValue);
        var nextDay = ngay.AddDays(1).ToDateTime(TimeOnly.MinValue);

        return await _context.SuatChieus
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.PhongChieu)
                .ThenInclude(pc => pc.Ghes)
            .Include(s => s.Ves)
            .Include(s => s.GiuGhes)
            .Where(s =>
                s.PhimId == phimId &&
                s.ThoiGianBatDau >= startOfDay &&
                s.ThoiGianBatDau < nextDay)
            .OrderBy(s => s.PhongChieu.TenPhong)
            .ThenBy(s => s.ThoiGianBatDau)
            .ToListAsync();
    }

    public async Task<List<DanhGium>> GetDanhGiasByPhimIdAsync(int phimId)
    {
        return await _context.DanhGia
            .Include(d => d.KhachHang)
            .Where(d => d.PhimId == phimId && d.TrangThai)
            .OrderByDescending(d => d.NgayDanhGia)
            .ToListAsync();
    }

    public async Task<List<TheLoai>> GetTheLoaisByIdsAsync(List<int> ids)
    {
        if (ids.Count == 0)
        {
            return new List<TheLoai>();
        }

        return await _context.TheLoais
            .Where(t => ids.Contains(t.TheLoaiId))
            .ToListAsync();
    }

    public async Task<Phim> AddAsync(Phim entity)
    {
        _context.Phims.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(Phim entity)
    {
        _context.Phims.Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Phim entity)
    {
        entity.TheLoais.Clear();
        _context.Phims.Remove(entity);
        await _context.SaveChangesAsync();
    }
}
