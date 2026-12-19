using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface ITheLoaiRepository
{
    Task<List<TheLoai>> GetAllWithPhimsAsync(string? search = null, bool? trangThai = null);
    Task<TheLoai?> GetByIdWithPhimsAsync(int id);
    Task<bool> ExistsByTenAsync(string tenTheLoai, int? excludeId = null);
    Task<bool> ExistsBySlugAsync(string slug, int? excludeId = null);
    Task<TheLoai> AddAsync(TheLoai entity);
    Task UpdateAsync(TheLoai entity);
    Task DeleteAsync(TheLoai entity);
}
