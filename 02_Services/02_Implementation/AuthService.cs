using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class AuthService : IAuthService
{
    private readonly ITaiKhoanRepository _taiKhoanRepository;
    private readonly IConfiguration _configuration;
    private readonly PasswordHasher<TaiKhoan> _passwordHasher = new();

    public AuthService(ITaiKhoanRepository taiKhoanRepository, IConfiguration configuration)
    {
        _taiKhoanRepository = taiKhoanRepository;
        _configuration = configuration;
    }

    public async Task<AdminLoginResponseDto> AdminLoginAsync(AdminLoginRequestDto request)
    {
        var tenDangNhap = request.TenDangNhap.Trim();
        var taiKhoan = await _taiKhoanRepository.GetByTenDangNhapWithVaiTroAsync(tenDangNhap);

        if (taiKhoan == null)
        {
            throw new UnauthorizedAccessException("Tên đăng nhập hoặc mật khẩu không đúng.");
        }

        if (!taiKhoan.TrangThai)
        {
            throw new UnauthorizedAccessException("Tài khoản đã bị khóa.");
        }

        if (!string.Equals(taiKhoan.VaiTro.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Tài khoản không có quyền quản trị (Admin).");
        }

        var verifyResult = _passwordHasher.VerifyHashedPassword(
            taiKhoan,
            taiKhoan.MatKhauHash,
            request.MatKhau
        );

        if (verifyResult == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException("Tên đăng nhập hoặc mật khẩu không đúng.");
        }

        var expiresAt = DateTime.UtcNow.AddHours(24);
        var token = GenerateJwtToken(taiKhoan, expiresAt);

        return new AdminLoginResponseDto
        {
            AccessToken = token,
            ExpiresAt = expiresAt,
            TaiKhoanId = taiKhoan.TaiKhoanId,
            TenDangNhap = taiKhoan.TenDangNhap,
            Email = taiKhoan.Email,
            VaiTro = taiKhoan.VaiTro.TenVaiTro
        };
    }

    public async Task<AdminLoginResponseDto?> GetAdminProfileAsync(int taiKhoanId)
    {
        var taiKhoan = await _taiKhoanRepository.GetByIdWithVaiTroAsync(taiKhoanId);
        if (taiKhoan == null)
        {
            return null;
        }

        return new AdminLoginResponseDto
        {
            TaiKhoanId = taiKhoan.TaiKhoanId,
            TenDangNhap = taiKhoan.TenDangNhap,
            Email = taiKhoan.Email,
            VaiTro = taiKhoan.VaiTro.TenVaiTro
        };
    }

    private string GenerateJwtToken(TaiKhoan taiKhoan, DateTime expiresAt)
    {
        var jwtKey = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Chưa cấu hình 'Jwt:Key' trong appsettings.json.");
        var issuer = _configuration["Jwt:Issuer"];
        var audience = _configuration["Jwt:Audience"];

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, taiKhoan.TaiKhoanId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, taiKhoan.TaiKhoanId.ToString()),
            new(ClaimTypes.Name, taiKhoan.TenDangNhap),
            new(ClaimTypes.Email, taiKhoan.Email),
            new(ClaimTypes.Role, taiKhoan.VaiTro.TenVaiTro),
            new("VaiTroId", taiKhoan.VaiTroId.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
