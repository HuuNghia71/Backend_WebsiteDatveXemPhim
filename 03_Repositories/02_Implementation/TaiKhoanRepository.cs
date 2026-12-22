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
            .Include(t => t.KhachHang)
            .FirstOrDefaultAsync(t => t.TenDangNhap == tenDangNhap || t.Email == tenDangNhap);
    }

    public async Task<TaiKhoan?> GetByIdWithVaiTroAsync(int taiKhoanId)
    {
        return await _context.TaiKhoans
            .Include(t => t.VaiTro)
            .Include(t => t.KhachHang)
            .FirstOrDefaultAsync(t => t.TaiKhoanId == taiKhoanId);
    }

    public async Task<bool> ExistsEmailAsync(string email)
    {
        var normalized = email.Trim().ToLower();
        return await _context.TaiKhoans.AnyAsync(t => t.Email.ToLower() == normalized);
    }

    public async Task<bool> ExistsTenDangNhapAsync(string tenDangNhap)
    {
        var normalized = tenDangNhap.Trim().ToLower();
        return await _context.TaiKhoans.AnyAsync(t => t.TenDangNhap.ToLower() == normalized);
    }

    public async Task<TaiKhoan> CreateCustomerAccountAsync(
        string hoTen,
        string email,
        string? soDienThoai,
        string tenDangNhap,
        string matKhauHash)
    {
        var customerRole = await _context.VaiTros
            .FirstOrDefaultAsync(v => v.TenVaiTro == "Customer");

        if (customerRole == null)
        {
            customerRole = new VaiTro { TenVaiTro = "Customer" };
            _context.VaiTros.Add(customerRole);
            await _context.SaveChangesAsync();
        }

        var taiKhoan = new TaiKhoan
        {
            VaiTroId = customerRole.VaiTroId,
            TenDangNhap = tenDangNhap,
            Email = email.Trim(),
            MatKhauHash = matKhauHash,
            TrangThai = true,
            NgayTao = DateTime.Now,
            VaiTro = customerRole
        };

        _context.TaiKhoans.Add(taiKhoan);
        await _context.SaveChangesAsync();

        var khachHang = new KhachHang
        {
            TaiKhoanId = taiKhoan.TaiKhoanId,
            HoTen = hoTen.Trim(),
            SoDienThoai = string.IsNullOrWhiteSpace(soDienThoai) ? null : soDienThoai.Trim()
        };

        _context.KhachHangs.Add(khachHang);
        await _context.SaveChangesAsync();

        taiKhoan.KhachHang = khachHang;
        return taiKhoan;
    }
}
