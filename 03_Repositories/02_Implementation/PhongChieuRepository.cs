using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class PhongChieuRepository : IPhongChieuRepository
{
    private readonly WebsiteDatVeXemPhimContext _context;

    public PhongChieuRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<List<PhongChieu>> GetAllWithDetailsAsync(string? search = null, bool? trangThai = null)
    {
        var query = _context.PhongChieus
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.Ghes)
                .ThenInclude(g => g.LoaiGhe)
            .Include(p => p.SuatChieus)
            .AsQueryable();

        if (trangThai.HasValue)
        {
            query = query.Where(p => p.TrangThai == trangThai.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLower();
            query = query.Where(p => p.TenPhong.ToLower().Contains(kw));
        }

        return await query
            .OrderBy(p => p.PhongChieuId)
            .ToListAsync();
    }

    public async Task<PhongChieu?> GetByIdWithSeatsAsync(int id)
    {
        return await _context.PhongChieus
            .AsSplitQuery()
            .Include(p => p.Ghes)
                .ThenInclude(g => g.LoaiGhe)
            .Include(p => p.Ghes)
                .ThenInclude(g => g.Ves)
                    .ThenInclude(v => v.SuatChieu)
            .Include(p => p.Ghes)
                .ThenInclude(g => g.GiuGhes)
                    .ThenInclude(h => h.SuatChieu)
            .Include(p => p.SuatChieus)
            .FirstOrDefaultAsync(p => p.PhongChieuId == id);
    }

    public async Task<bool> ExistsByTenPhongAsync(string tenPhong, int? excludeId = null)
    {
        var normalized = tenPhong.Trim().ToLower();
        return await _context.PhongChieus.AnyAsync(p =>
            p.TenPhong.ToLower() == normalized &&
            (!excludeId.HasValue || p.PhongChieuId != excludeId.Value));
    }

    public async Task<List<LoaiGhe>> EnsureAndGetLoaiGhesAsync()
    {
        var existing = await _context.LoaiGhes.OrderBy(l => l.LoaiGheId).ToListAsync();
        if (existing.Count > 0)
        {
            return existing;
        }

        var defaults = new List<LoaiGhe>
        {
            new() { TenLoaiGhe = "Thuong", PhuThu = 0 },
            new() { TenLoaiGhe = "VIP", PhuThu = 20000 },
            new() { TenLoaiGhe = "Doi", PhuThu = 50000 }
        };

        _context.LoaiGhes.AddRange(defaults);
        await _context.SaveChangesAsync();
        return defaults;
    }

    public async Task<PhongChieu> AddAsync(PhongChieu entity)
    {
        _context.PhongChieus.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public void RemoveSeats(IEnumerable<Ghe> seats)
    {
        _context.Ghes.RemoveRange(seats);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task ExecuteInTransactionAsync(Func<Task> action)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();
        await action();
        await tx.CommitAsync();
    }

    public async Task DeleteWithSeatsAsync(PhongChieu entity)
    {
        if (entity.Ghes.Count > 0)
        {
            _context.Ghes.RemoveRange(entity.Ghes);
        }

        _context.PhongChieus.Remove(entity);
        await _context.SaveChangesAsync();
    }
}
