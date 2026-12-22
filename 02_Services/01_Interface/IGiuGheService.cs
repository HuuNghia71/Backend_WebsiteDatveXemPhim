using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IGiuGheService
{
    Task<GiuGheResponseDto> HoldSeatsAsync(CreateGiuGheRequestDto request, int? taiKhoanId = null);
    Task<GiuGheStatusDto?> GetHoldStatusAsync(int donHangId);
    Task<ReleaseGiuGheResponseDto> ReleaseHoldAsync(int donHangId);
    Task<CleanupExpiredHoldsResultDto> CleanupExpiredHoldsAsync(int? suatChieuId = null);
}
