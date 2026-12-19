using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface ITaiKhoanRepository
{
    Task<TaiKhoan?> GetByTenDangNhapWithVaiTroAsync(string tenDangNhap);
    Task<TaiKhoan?> GetByIdWithVaiTroAsync(int taiKhoanId);
}
