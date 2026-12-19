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
            var adminRole = await context.VaiTros
                .FirstOrDefaultAsync(v => v.TenVaiTro == "Admin");

            if (adminRole == null)
            {
                adminRole = new VaiTro { TenVaiTro = "Admin" };
                context.VaiTros.Add(adminRole);
                await context.SaveChangesAsync();
            }

            var hasCustomerRole = await context.VaiTros
                .AnyAsync(v => v.TenVaiTro == "Customer");

            if (!hasCustomerRole)
            {
                context.VaiTros.Add(new VaiTro { TenVaiTro = "Customer" });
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
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không thể seed tài khoản Admin mặc định vào CSDL.");
        }
    }
}
