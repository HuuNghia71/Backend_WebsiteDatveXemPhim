using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IKhachHangAdminRepository
{
    Task<KhachHangAdminOverviewDto> GetOverviewAsync();
    Task<KhachHangAdminDetailDto?> GetDetailByIdAsync(int khachHangId);
    Task<KhachHangAdminItemDto> UpdateAsync(int khachHangId, UpdateKhachHangAdminRequestDto request);
    Task<KhachHangAdminItemDto> ToggleStatusAsync(int khachHangId, bool trangThai);
    Task ResetPasswordAsync(int khachHangId, string matKhauMoi);
}
