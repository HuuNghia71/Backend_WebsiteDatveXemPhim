using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IAuthService
{
    Task<AdminLoginResponseDto> AdminLoginAsync(AdminLoginRequestDto request);
    Task<AdminLoginResponseDto?> GetAdminProfileAsync(int taiKhoanId);
}
