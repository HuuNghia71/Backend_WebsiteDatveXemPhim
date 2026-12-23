using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class TheLoaiRepository : ITheLoaiRepository
{
    private readonly WebsiteDatVeXemPhimContext _context;

    public TheLoaiRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<List<TheLoai>> GetAllWithPhimsAsync(string? search = null, bool? trangThai = null)
    {
        var query = _context.TheLoais
            .Include(t => t.Phims)
            .AsQueryable();

        if (trangThai.HasValue)
        {
            query = query.Where(t => t.TrangThai == trangThai.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(t =>
                t.TenTheLoai.ToLower().Contains(keyword) ||
                (t.Slug != null && t.Slug.ToLower().Contains(keyword)));
        }

        return await query
            .OrderByDescending(t => t.TheLoaiId)
            .ToListAsync();
    }

    public async Task<TheLoai?> GetByIdWithPhimsAsync(int id)
    {
        return await _context.TheLoais
            .AsSplitQuery()
            .Include(t => t.Phims)
                .ThenInclude(p => p.TheLoais)
            .FirstOrDefaultAsync(t => t.TheLoaiId == id);
    }

    public async Task<bool> ExistsByTenAsync(string tenTheLoai, int? excludeId = null)
    {
        var normalized = tenTheLoai.Trim().ToLower();
        return await _context.TheLoais.AnyAsync(t =>
            t.TenTheLoai.ToLower() == normalized &&
            (!excludeId.HasValue || t.TheLoaiId != excludeId.Value));
    }

    public async Task<bool> ExistsBySlugAsync(string slug, int? excludeId = null)
    {
        var normalized = slug.Trim().ToLower();
        return await _context.TheLoais.AnyAsync(t =>
            t.Slug != null &&
            t.Slug.ToLower() == normalized &&
            (!excludeId.HasValue || t.TheLoaiId != excludeId.Value));
    }

    public async Task<TheLoai> AddAsync(TheLoai entity)
    {
        _context.TheLoais.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(TheLoai entity)
    {
        _context.TheLoais.Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(TheLoai entity)
    {
        _context.TheLoais.Remove(entity);
        await _context.SaveChangesAsync();
    }
}
