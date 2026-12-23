using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IKhachHangPortalRepository
{
    Task<KhachHangOverviewDto> GetOverviewAsync(int taiKhoanId);
    Task<KhachHangProfileDto> UpdateProfileAsync(int taiKhoanId, UpdateKhachHangProfileRequestDto request);
    Task ChangePasswordAsync(int taiKhoanId, string oldPassword, string newPassword);
    Task<(KhachHangOrderItemDto Order, int? BroadcastSuatChieuId)> CancelOwnOrderAsync(int taiKhoanId, int donHangId);
    Task<KhachHangReviewItemDto> UpsertReviewAsync(int taiKhoanId, UpsertDanhGiaRequestDto request);
    Task DeleteReviewAsync(int taiKhoanId, int danhGiaId);
}
