using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IKhachHangAdminService
{
    Task<KhachHangAdminOverviewDto> GetOverviewAsync();
    Task<KhachHangAdminDetailDto?> GetDetailByIdAsync(int khachHangId);
    Task<KhachHangAdminItemDto> UpdateAsync(int khachHangId, UpdateKhachHangAdminRequestDto request);
    Task<KhachHangAdminItemDto> ToggleStatusAsync(int khachHangId, bool trangThai);
    Task ResetPasswordAsync(int khachHangId, ResetKhachHangPasswordDto request);
}
