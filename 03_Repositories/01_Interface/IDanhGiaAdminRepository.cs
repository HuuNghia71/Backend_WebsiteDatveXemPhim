using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IDanhGiaAdminRepository
{
    Task<DanhGiaAdminOverviewDto> GetOverviewAsync();
    Task<DanhGiaAdminItemDto> ToggleStatusAsync(int danhGiaId, bool trangThai);
    Task<DanhGiaAdminItemDto> ReplyAsync(int danhGiaId, string? phanHoiAdmin);
    Task DeleteAsync(int danhGiaId);
}
