using System.Text.RegularExpressions;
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
    private readonly GoogleTokenVerifierService _googleVerifier;
    private readonly PasswordHasher<TaiKhoan> _passwordHasher = new();

    public AuthService(
        ITaiKhoanRepository taiKhoanRepository,
        IConfiguration configuration,
        GoogleTokenVerifierService googleVerifier)
    {
        _taiKhoanRepository = taiKhoanRepository;
        _configuration = configuration;
        _googleVerifier = googleVerifier;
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

    public async Task<AuthLoginResponseDto> LoginAsync(AuthLoginRequestDto request)
    {
        var identifier = (request.Identifier ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(request.MatKhau))
        {
            throw new UnauthorizedAccessException("Vui lòng nhập đầy đủ email/tên đăng nhập và mật khẩu.");
        }

        var taiKhoan = await _taiKhoanRepository.GetByTenDangNhapWithVaiTroAsync(identifier);
        if (taiKhoan == null)
        {
            throw new UnauthorizedAccessException("Email hoặc mật khẩu không chính xác.");
        }

        if (!taiKhoan.TrangThai)
        {
            throw new UnauthorizedAccessException("Tài khoản hiện đang bị khóa. Vui lòng liên hệ rạp.");
        }

        var verifyResult = _passwordHasher.VerifyHashedPassword(
            taiKhoan,
            taiKhoan.MatKhauHash,
            request.MatKhau);

        if (verifyResult == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException("Email hoặc mật khẩu không chính xác.");
        }

        var expiresAt = request.GhiNho ? DateTime.UtcNow.AddDays(7) : DateTime.UtcNow.AddHours(24);
        var token = GenerateJwtToken(taiKhoan, expiresAt);

        return MapAuthResponse(taiKhoan, token, expiresAt);
    }

    public async Task<AuthLoginResponseDto> RegisterCustomerAsync(CustomerRegisterRequestDto request)
    {
        var hoTen = (request.HoTen ?? string.Empty).Trim();
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var phone = string.IsNullOrWhiteSpace(request.SoDienThoai)
            ? null
            : Regex.Replace(request.SoDienThoai.Trim(), @"[\s.\-]", "");
        var matKhau = request.MatKhau ?? string.Empty;

        if (hoTen.Length < 2)
        {
            throw new ArgumentException("Vui lòng nhập họ và tên tối thiểu 2 ký tự.");
        }

        if (!Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$"))
        {
            throw new ArgumentException("Địa chỉ email không hợp lệ.");
        }

        if (!string.IsNullOrWhiteSpace(phone) && !Regex.IsMatch(phone, @"^(0|\+84)[35789]\d{8}$"))
        {
            throw new ArgumentException("Số điện thoại không hợp lệ (VD: 0901234567).");
        }

        if (matKhau.Length < 6)
        {
            throw new ArgumentException("Mật khẩu phải có ít nhất 6 ký tự.");
        }

        if (await _taiKhoanRepository.ExistsEmailAsync(email))
        {
            throw new InvalidOperationException("Email này đã được đăng ký tài khoản. Vui lòng đăng nhập.");
        }

        // Tạo TenDangNhap duy nhất từ phần đầu email
        var rawPrefix = email.Split('@')[0];
        var cleanPrefix = Regex.Replace(rawPrefix, @"[^a-zA-Z0-9._]", "");
        if (cleanPrefix.Length < 3) cleanPrefix = "aura" + cleanPrefix;
        if (cleanPrefix.Length > 36) cleanPrefix = cleanPrefix[..36];

        var tenDangNhap = cleanPrefix;
        while (await _taiKhoanRepository.ExistsTenDangNhapAsync(tenDangNhap))
        {
            tenDangNhap = $"{cleanPrefix}{Random.Shared.Next(100, 9999)}";
        }

        var tempAccount = new TaiKhoan { TenDangNhap = tenDangNhap, Email = email };
        var hash = _passwordHasher.HashPassword(tempAccount, matKhau);

        var created = await _taiKhoanRepository.CreateCustomerAccountAsync(
            hoTen,
            email,
            phone,
            tenDangNhap,
            hash);

        var expiresAt = DateTime.UtcNow.AddDays(7);
        var token = GenerateJwtToken(created, expiresAt);
        return MapAuthResponse(created, token, expiresAt, isNewAccount: true);
    }

    public GoogleAuthConfigDto GetGoogleAuthConfig()
    {
        var clientId = (_configuration["GoogleAuth:ClientId"] ?? string.Empty).Trim();
        var isPlaceholder = clientId.Contains("YOUR_GOOGLE_CLIENT_ID", StringComparison.OrdinalIgnoreCase);
        var enabled = !string.IsNullOrWhiteSpace(clientId) && !isPlaceholder;

        return new GoogleAuthConfigDto
        {
            Enabled = enabled,
            ClientId = enabled ? clientId : string.Empty
        };
    }

    public async Task<AuthLoginResponseDto> GoogleAuthAsync(GoogleAuthRequestDto request)
    {
        var config = GetGoogleAuthConfig();
        if (!config.Enabled)
        {
            throw new InvalidOperationException(
                "Chưa cấu hình GoogleAuth:ClientId trong appsettings.json của Backend.");
        }

        var googleUser = await _googleVerifier.VerifyAsync(request, config.ClientId);
        var email = googleUser.Email.Trim().ToLowerInvariant();

        if (string.Equals(email, "guest@auracinema.local", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Email này thuộc tài khoản hệ thống, không thể sử dụng.");
        }

        // Nếu email đã có tài khoản -> đăng nhập thẳng (kiểm tra khóa tài khoản)
        var existing = await _taiKhoanRepository.GetByTenDangNhapWithVaiTroAsync(email);
        if (existing != null)
        {
            if (!existing.TrangThai)
            {
                throw new UnauthorizedAccessException("Tài khoản hiện đang bị khóa. Vui lòng liên hệ rạp.");
            }

            var expiresAtExisting = DateTime.UtcNow.AddDays(7);
            var tokenExisting = GenerateJwtToken(existing, expiresAtExisting);
            return MapAuthResponse(existing, tokenExisting, expiresAtExisting, isNewAccount: false);
        }

        // Nếu chưa có tài khoản -> tự động đăng ký thành viên Customer mới từ thông tin Google
        var hoTen = googleUser.FullName.Trim();
        if (hoTen.Length > 100) hoTen = hoTen[..100];
        if (hoTen.Length < 2) hoTen = "Thành viên Aura";

        var tenDangNhap = await GenerateUniqueUsernameAsync(email);
        var tempAccount = new TaiKhoan { TenDangNhap = tenDangNhap, Email = email };
        var randomSecret = $"{Guid.NewGuid():N}!Aa1";
        var hash = _passwordHasher.HashPassword(tempAccount, randomSecret);

        var created = await _taiKhoanRepository.CreateCustomerAccountAsync(
            hoTen,
            email,
            soDienThoai: null,
            tenDangNhap,
            hash);

        var expiresAtNew = DateTime.UtcNow.AddDays(7);
        var tokenNew = GenerateJwtToken(created, expiresAtNew);
        return MapAuthResponse(created, tokenNew, expiresAtNew, isNewAccount: true);
    }

    private async Task<string> GenerateUniqueUsernameAsync(string email)
    {
        var rawPrefix = email.Split('@')[0];
        var cleanPrefix = Regex.Replace(rawPrefix, @"[^a-zA-Z0-9._]", "");
        if (cleanPrefix.Length < 3) cleanPrefix = "aura" + cleanPrefix;
        if (cleanPrefix.Length > 36) cleanPrefix = cleanPrefix[..36];

        var tenDangNhap = cleanPrefix;
        while (await _taiKhoanRepository.ExistsTenDangNhapAsync(tenDangNhap))
        {
            tenDangNhap = $"{cleanPrefix}{Random.Shared.Next(100, 9999)}";
        }
        return tenDangNhap;
    }

    public async Task<AuthLoginResponseDto?> GetUserProfileAsync(int taiKhoanId)
    {
        var taiKhoan = await _taiKhoanRepository.GetByIdWithVaiTroAsync(taiKhoanId);
        return taiKhoan == null ? null : MapAuthResponse(taiKhoan, string.Empty, DateTime.UtcNow);
    }

    public async Task<string> RequestPasswordResetAsync(ForgotPasswordRequestDto request)
    {
        var email = (request.Email ?? string.Empty).Trim();
        if (!Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$"))
        {
            throw new ArgumentException("Vui lòng nhập địa chỉ email hợp lệ.");
        }

        var exists = await _taiKhoanRepository.ExistsEmailAsync(email);
        return exists
            ? $"Liên kết đặt lại mật khẩu đã được gửi tới {email}. Vui lòng kiểm tra hộp thư (kể cả mục Spam)."
            : $"Nếu địa chỉ {email} đã đăng ký tại Aura Cinema, hệ thống sẽ gửi hướng dẫn đặt lại mật khẩu trong ít phút.";
    }

    private static AuthLoginResponseDto MapAuthResponse(
        TaiKhoan taiKhoan,
        string token,
        DateTime expiresAt,
        bool isNewAccount = false)
    {
        return new AuthLoginResponseDto
        {
            AccessToken = token,
            ExpiresAt = expiresAt,
            TaiKhoanId = taiKhoan.TaiKhoanId,
            KhachHangId = taiKhoan.KhachHang?.KhachHangId,
            TenDangNhap = taiKhoan.TenDangNhap,
            HoTen = taiKhoan.KhachHang?.HoTen ?? taiKhoan.TenDangNhap,
            SoDienThoai = taiKhoan.KhachHang?.SoDienThoai,
            Email = taiKhoan.Email,
            VaiTro = taiKhoan.VaiTro.TenVaiTro,
            IsNewAccount = isNewAccount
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
