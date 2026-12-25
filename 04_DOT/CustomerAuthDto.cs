namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class AuthLoginRequestDto
{
    public string Identifier { get; set; } = string.Empty; // Email hoặc Tên đăng nhập
    public string MatKhau { get; set; } = string.Empty;
    public bool GhiNho { get; set; }
}

public class CustomerRegisterRequestDto
{
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string MatKhau { get; set; } = string.Empty;
}

public class ForgotPasswordRequestDto
{
    public string Email { get; set; } = string.Empty;
}

public class GoogleAuthRequestDto
{
    public string? AccessToken { get; set; }
    public string? IdToken { get; set; }
}

public class GoogleAuthConfigDto
{
    public bool Enabled { get; set; }
    public string ClientId { get; set; } = string.Empty;
}

public class AuthLoginResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int TaiKhoanId { get; set; }
    public int? KhachHangId { get; set; }
    public string TenDangNhap { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string Email { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public bool IsNewAccount { get; set; }
}
