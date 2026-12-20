using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface ISanPhamRepository
{
    // SanPham
    Task<List<SanPham>> GetAllSanPhamsAsync(string? search = null, string? loai = null, bool? trangThai = null);
    Task<SanPham?> GetSanPhamByIdAsync(int id);
    Task<List<SanPham>> GetSanPhamsByIdsAsync(IEnumerable<int> ids);
    Task<bool> ExistsSanPhamNameAsync(string tenSanPham, int? excludeId = null);
    Task<SanPham> AddSanPhamAsync(SanPham entity);
    Task DeleteSanPhamAsync(SanPham entity);

    // Combo
    Task<List<Combo>> GetAllCombosAsync(string? search = null, bool? trangThai = null);
    Task<Combo?> GetComboByIdAsync(int id);
    Task<bool> ExistsComboNameAsync(string tenCombo, int? excludeId = null);
    Task<Combo> AddComboAsync(Combo entity);
    Task ReplaceComboItemsAsync(Combo combo, List<ChiTietCombo> newItems);
    Task DeleteComboAsync(Combo entity);

    Task SaveChangesAsync();
}
