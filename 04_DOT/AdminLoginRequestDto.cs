using System.ComponentModel.DataAnnotations;

namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class AdminLoginRequestDto
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    public string TenDangNhap { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string MatKhau { get; set; } = string.Empty;
}
