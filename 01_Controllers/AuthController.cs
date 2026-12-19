using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("admin/login")]
    public async Task<IActionResult> AdminLogin([FromBody] AdminLoginRequestDto request)
    {
        try
        {
            var result = await _authService.AdminLoginAsync(request);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/me")]
    public async Task<IActionResult> GetAdminProfile()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var taiKhoanId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }

        var profile = await _authService.GetAdminProfileAsync(taiKhoanId);
        if (profile == null)
        {
            return NotFound(new { message = "Không tìm thấy tài khoản." });
        }

        return Ok(new
        {
            profile.TaiKhoanId,
            profile.TenDangNhap,
            profile.Email,
            profile.VaiTro
        });
    }
}
