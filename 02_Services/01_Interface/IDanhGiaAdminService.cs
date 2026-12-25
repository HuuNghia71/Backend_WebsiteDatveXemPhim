using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IDanhGiaAdminService
{
    Task<DanhGiaAdminOverviewDto> GetOverviewAsync();
    Task<DanhGiaAdminItemDto> ToggleStatusAsync(int danhGiaId, bool trangThai);
    Task<DanhGiaAdminItemDto> ReplyAsync(int danhGiaId, ReplyDanhGiaRequestDto request);
    Task DeleteAsync(int danhGiaId);
}
