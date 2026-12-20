using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class TaiKhoanRepository : ITaiKhoanRepository
{
    private readonly WebsiteDatVeXemPhimContext _context;

    public TaiKhoanRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<TaiKhoan?> GetByTenDangNhapWithVaiTroAsync(string tenDangNhap)
    {
        return await _context.TaiKhoans
            .Include(t => t.VaiTro)
            .FirstOrDefaultAsync(t => t.TenDangNhap == tenDangNhap || t.Email == tenDangNhap);
    }

    public async Task<TaiKhoan?> GetByIdWithVaiTroAsync(int taiKhoanId)
    {
        return await _context.TaiKhoans
            .Include(t => t.VaiTro)
            .FirstOrDefaultAsync(t => t.TaiKhoanId == taiKhoanId);
    }
}
