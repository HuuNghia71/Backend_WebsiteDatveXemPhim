using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IDonDatVeAdminRepository
{
    Task<AdminDonDatVeListResponseDto> GetAllAsync(string? search, string? trangThai, DateOnly? ngay);
    Task<AdminDonDatVeItemDto?> GetByIdAsync(int donHangId);
    Task<AdminDonDatVeItemDto> CheckInAsync(int donHangId, int? veId, bool forceOverride = false);
    Task<(AdminDonDatVeItemDto Order, int? BroadcastSuatChieuId)> CancelOrderAsync(int donHangId);
}
