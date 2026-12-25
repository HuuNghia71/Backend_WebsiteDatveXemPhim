using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IAuthService
{
    Task<AdminLoginResponseDto> AdminLoginAsync(AdminLoginRequestDto request);
    Task<AdminLoginResponseDto?> GetAdminProfileAsync(int taiKhoanId);
    Task<AuthLoginResponseDto> LoginAsync(AuthLoginRequestDto request);
    Task<AuthLoginResponseDto> RegisterCustomerAsync(CustomerRegisterRequestDto request);
    Task<AuthLoginResponseDto> GoogleAuthAsync(GoogleAuthRequestDto request);
    GoogleAuthConfigDto GetGoogleAuthConfig();
    Task<AuthLoginResponseDto?> GetUserProfileAsync(int taiKhoanId);
    Task<string> RequestPasswordResetAsync(ForgotPasswordRequestDto request);
}
