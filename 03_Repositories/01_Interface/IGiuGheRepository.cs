using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IGiuGheRepository
{
    Task<GiuGheResponseDto> HoldSeatsAsync(
        int suatChieuId,
        List<int> gheIds,
        int? taiKhoanId,
        int? existingDonHangId,
        int holdMinutes);

    Task<GiuGheStatusDto?> GetHoldStatusAsync(int donHangId);

    Task<ReleaseGiuGheResponseDto> ReleaseHoldAsync(int donHangId);

    Task<CleanupExpiredHoldsResultDto> CleanupExpiredHoldsAsync(int? suatChieuId = null);
}
