using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._06_Data;

public static class DbSeeder
{
    public static async Task SeedAdminAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WebsiteDatVeXemPhimContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        try
        {
            await context.Database.ExecuteSqlRawAsync("""
                IF COL_LENGTH('dbo.SuatChieu', 'GiaVeVip') IS NULL
                BEGIN
                    ALTER TABLE dbo.SuatChieu ADD GiaVeVip DECIMAL(12, 2) NULL CHECK (GiaVeVip >= 0);
                END
                IF COL_LENGTH('dbo.SuatChieu', 'GiaVeDoi') IS NULL
                BEGIN
                    ALTER TABLE dbo.SuatChieu ADD GiaVeDoi DECIMAL(12, 2) NULL CHECK (GiaVeDoi >= 0);
                END
                IF COL_LENGTH('dbo.Phim', 'AnhNen') IS NULL
                BEGIN
                    ALTER TABLE dbo.Phim ADD AnhNen VARCHAR(500) NULL;
                END
                IF EXISTS (
                    SELECT 1 FROM sys.check_constraints
                    WHERE name = 'CK_SanPham_Loai'
                      AND parent_object_id = OBJECT_ID('dbo.SanPham')
                      AND definition NOT LIKE '%Qua uu dai%'
                )
                BEGIN
                    ALTER TABLE dbo.SanPham DROP CONSTRAINT CK_SanPham_Loai;
                    ALTER TABLE dbo.SanPham WITH CHECK ADD CONSTRAINT CK_SanPham_Loai
                        CHECK (LoaiSanPham IN (N'Bap', N'Nuoc', N'Do an', N'Qua uu dai', N'Khac'));
                END
                """);

            var adminRole = await context.VaiTros
                .FirstOrDefaultAsync(v => v.TenVaiTro == "Admin");

            if (adminRole == null)
            {
                adminRole = new VaiTro { TenVaiTro = "Admin" };
                context.VaiTros.Add(adminRole);
                await context.SaveChangesAsync();
            }

            var customerRole = await context.VaiTros
                .FirstOrDefaultAsync(v => v.TenVaiTro == "Customer");

            if (customerRole == null)
            {
                customerRole = new VaiTro { TenVaiTro = "Customer" };
                context.VaiTros.Add(customerRole);
                await context.SaveChangesAsync();
            }

            var existingAdmin = await context.TaiKhoans
                .FirstOrDefaultAsync(t => t.TenDangNhap == "admin");

            if (existingAdmin == null)
            {
                var passwordHasher = new PasswordHasher<TaiKhoan>();
                var adminAccount = new TaiKhoan
                {
                    VaiTroId = adminRole.VaiTroId,
                    TenDangNhap = "admin",
                    Email = "admin@cinemabooking.local",
                    TrangThai = true,
                    NgayTao = DateTime.Now
                };

                adminAccount.MatKhauHash = passwordHasher.HashPassword(adminAccount, "301204");

                context.TaiKhoans.Add(adminAccount);
                await context.SaveChangesAsync();
                logger.LogInformation("Đã tạo tài khoản Admin mặc định (TenDangNhap: admin).");
            }

            // Seed tài khoản & hồ sơ Khách vãng lai mặc định cho luồng giữ ghế / đặt vé không cần đăng nhập
            var guestAccount = await context.TaiKhoans
                .Include(t => t.KhachHang)
                .FirstOrDefaultAsync(t => t.TenDangNhap == "khachvanglai");

            if (guestAccount == null)
            {
                var passwordHasher = new PasswordHasher<TaiKhoan>();
                guestAccount = new TaiKhoan
                {
                    VaiTroId = customerRole.VaiTroId,
                    TenDangNhap = "khachvanglai",
                    Email = "guest@auracinema.local",
                    TrangThai = true,
                    NgayTao = DateTime.Now
                };
                guestAccount.MatKhauHash = passwordHasher.HashPassword(guestAccount, Guid.NewGuid().ToString("N"));
                context.TaiKhoans.Add(guestAccount);
                await context.SaveChangesAsync();
            }

            if (guestAccount.KhachHang == null)
            {
                var hasGuestProfile = await context.KhachHangs
                    .AnyAsync(k => k.TaiKhoanId == guestAccount.TaiKhoanId);
                if (!hasGuestProfile)
                {
                    context.KhachHangs.Add(new KhachHang
                    {
                        TaiKhoanId = guestAccount.TaiKhoanId,
                        HoTen = "Khách vãng lai"
                    });
                    await context.SaveChangesAsync();
                    logger.LogInformation("Đã tạo hồ sơ Khách vãng lai mặc định cho luồng giữ ghế.");
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không thể seed tài khoản Admin mặc định vào CSDL.");
        }
    }
}
