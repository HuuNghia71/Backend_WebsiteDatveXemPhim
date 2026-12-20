using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class SanPhamRepository : ISanPhamRepository
{
    private readonly WebsiteDatVeXemPhimContext _context;

    public SanPhamRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<List<SanPham>> GetAllSanPhamsAsync(
        string? search = null,
        string? loai = null,
        bool? trangThai = null)
    {
        var query = _context.SanPhams
            .Include(s => s.ChiTietCombos)
            .Include(s => s.ChiTietDonHangs)
                .ThenInclude(ct => ct.DonHang)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(s =>
                s.TenSanPham.ToLower().Contains(keyword) ||
                (s.MoTa != null && s.MoTa.ToLower().Contains(keyword)));
        }

        if (!string.IsNullOrWhiteSpace(loai))
        {
            query = query.Where(s => s.LoaiSanPham == loai);
        }

        if (trangThai.HasValue)
        {
            query = query.Where(s => s.TrangThai == trangThai.Value);
        }

        return await query
            .OrderByDescending(s => s.SanPhamId)
            .ToListAsync();
    }

    public async Task<SanPham?> GetSanPhamByIdAsync(int id)
    {
        return await _context.SanPhams
            .Include(s => s.ChiTietCombos)
                .ThenInclude(ct => ct.Combo)
            .Include(s => s.ChiTietDonHangs)
                .ThenInclude(ct => ct.DonHang)
            .FirstOrDefaultAsync(s => s.SanPhamId == id);
    }

    public async Task<List<SanPham>> GetSanPhamsByIdsAsync(IEnumerable<int> ids)
    {
        var idList = ids.Distinct().ToList();
        return await _context.SanPhams
            .Where(s => idList.Contains(s.SanPhamId))
            .ToListAsync();
    }

    public async Task<bool> ExistsSanPhamNameAsync(string tenSanPham, int? excludeId = null)
    {
        var normalized = tenSanPham.Trim().ToLower();
        return await _context.SanPhams.AnyAsync(s =>
            s.TenSanPham.ToLower() == normalized &&
            (!excludeId.HasValue || s.SanPhamId != excludeId.Value));
    }

    public async Task<SanPham> AddSanPhamAsync(SanPham entity)
    {
        _context.SanPhams.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task DeleteSanPhamAsync(SanPham entity)
    {
        _context.SanPhams.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Combo>> GetAllCombosAsync(string? search = null, bool? trangThai = null)
    {
        var query = _context.Combos
            .Include(c => c.ChiTietCombos)
                .ThenInclude(ct => ct.SanPham)
            .Include(c => c.ChiTietDonHangs)
                .ThenInclude(ct => ct.DonHang)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(c =>
                c.TenCombo.ToLower().Contains(keyword) ||
                (c.MoTa != null && c.MoTa.ToLower().Contains(keyword)));
        }

        if (trangThai.HasValue)
        {
            query = query.Where(c => c.TrangThai == trangThai.Value);
        }

        return await query
            .OrderByDescending(c => c.ComboId)
            .ToListAsync();
    }

    public async Task<Combo?> GetComboByIdAsync(int id)
    {
        return await _context.Combos
            .Include(c => c.ChiTietCombos)
                .ThenInclude(ct => ct.SanPham)
            .Include(c => c.ChiTietDonHangs)
                .ThenInclude(ct => ct.DonHang)
            .FirstOrDefaultAsync(c => c.ComboId == id);
    }

    public async Task<bool> ExistsComboNameAsync(string tenCombo, int? excludeId = null)
    {
        var normalized = tenCombo.Trim().ToLower();
        return await _context.Combos.AnyAsync(c =>
            c.TenCombo.ToLower() == normalized &&
            (!excludeId.HasValue || c.ComboId != excludeId.Value));
    }

    public async Task<Combo> AddComboAsync(Combo entity)
    {
        _context.Combos.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task ReplaceComboItemsAsync(Combo combo, List<ChiTietCombo> newItems)
    {
        if (combo.ChiTietCombos.Count > 0)
        {
            _context.ChiTietCombos.RemoveRange(combo.ChiTietCombos);
            await _context.SaveChangesAsync();
        }

        if (newItems.Count > 0)
        {
            _context.ChiTietCombos.AddRange(newItems);
            await _context.SaveChangesAsync();
        }
    }

    public async Task DeleteComboAsync(Combo entity)
    {
        if (entity.ChiTietCombos.Count > 0)
        {
            _context.ChiTietCombos.RemoveRange(entity.ChiTietCombos);
        }
        _context.Combos.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
