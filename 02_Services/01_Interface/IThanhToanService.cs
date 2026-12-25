using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IThanhToanService
{
    Task<InitPaymentResponseDto> InitPaymentAsync(InitPaymentRequestDto request, bool isAuthenticatedCustomer = false);

    Task<(BookingReceiptDto Receipt, int SuatChieuId)> ConfirmMockPaymentAsync(ConfirmMockPaymentRequestDto request);

    Task<(MoMoVerifyResultDto Result, int? BroadcastSuatChieuId)> VerifyMoMoCallbackAsync(MoMoCallbackRequestDto callback);

    Task<BookingReceiptDto?> GetReceiptByMaDonHangAsync(string maDonHang);
}
