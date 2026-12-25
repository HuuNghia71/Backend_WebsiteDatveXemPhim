using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IThanhToanRepository
{
    Task<PreparedPaymentRecord> PreparePendingPaymentAsync(InitPaymentRequestDto request, bool isAuthenticatedCustomer = false);

    Task<(BookingReceiptDto Receipt, int SuatChieuId)> FinalizePaymentSuccessAsync(
        int donHangId,
        string maGiaoDich,
        string? externalTransactionId = null);

    Task<(int? DonHangId, int? SuatChieuId, int? PhimId, string? MaDonHang)> MarkPaymentFailedAsync(
        int donHangId,
        string maGiaoDich);

    Task<int?> ResolveDonHangIdByTransactionAsync(string? maGiaoDich, string? maDonHang);

    Task<BookingReceiptDto?> GetReceiptByMaDonHangAsync(string maDonHang);

    Task<BookingReceiptDto?> GetReceiptByDonHangIdAsync(int donHangId);
}
