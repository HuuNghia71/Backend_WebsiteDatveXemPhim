using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface ITaiKhoanRepository
{
    Task<TaiKhoan?> GetByTenDangNhapWithVaiTroAsync(string tenDangNhap);
    Task<TaiKhoan?> GetByIdWithVaiTroAsync(int taiKhoanId);
    Task<bool> ExistsEmailAsync(string email);
    Task<bool> ExistsTenDangNhapAsync(string tenDangNhap);
    Task<TaiKhoan> CreateCustomerAccountAsync(string hoTen, string email, string? soDienThoai, string tenDangNhap, string matKhauHash);
}
