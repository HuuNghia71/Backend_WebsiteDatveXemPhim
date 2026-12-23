using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IKhuyenMaiAdminService
{
    Task<KhuyenMaiAdminOverviewDto> GetOverviewAsync();
    Task<KhuyenMaiAdminItemDto?> GetByIdAsync(int id);
    Task<KhuyenMaiAdminItemDto> CreateAsync(CreateUpdateKhuyenMaiDto request);
    Task<KhuyenMaiAdminItemDto> UpdateAsync(int id, CreateUpdateKhuyenMaiDto request);
    Task<KhuyenMaiAdminItemDto> ToggleStatusAsync(int id, bool trangThai);
    Task DeleteAsync(int id);
}
