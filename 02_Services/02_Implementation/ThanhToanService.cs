using System.Text.RegularExpressions;
using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class ThanhToanService : IThanhToanService
{
    private readonly IThanhToanRepository _thanhToanRepository;
    private readonly MoMoGatewayService _momoGateway;

    public ThanhToanService(
        IThanhToanRepository thanhToanRepository,
        MoMoGatewayService momoGateway)
    {
        _thanhToanRepository = thanhToanRepository;
        _momoGateway = momoGateway;
    }

    public async Task<InitPaymentResponseDto> InitPaymentAsync(
        InitPaymentRequestDto request,
        bool isAuthenticatedCustomer = false)
    {
        if (request.DonHangId <= 0)
        {
            throw new ArgumentException("Thiếu mã phiên giữ ghế (DonHangId). Vui lòng chọn lại ghế.");
        }

        var name = (request.HoTenNguoiNhan ?? string.Empty).Trim();
        var phone = Regex.Replace(request.SoDienThoaiNguoiNhan ?? string.Empty, @"[\s.\-]", "");
        var email = (request.EmailNguoiNhan ?? string.Empty).Trim();

        if (name.Length < 2)
        {
            throw new ArgumentException("Vui lòng nhập họ và tên người nhận vé.");
        }

        if (!Regex.IsMatch(phone, @"^(0|\+84)[35789]\d{8}$"))
        {
            throw new ArgumentException("Số điện thoại không hợp lệ (VD: 0901234567).");
        }

        if (!Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$"))
        {
            throw new ArgumentException("Địa chỉ email không hợp lệ.");
        }

        request.HoTenNguoiNhan = name;
        request.SoDienThoaiNguoiNhan = phone;
        request.EmailNguoiNhan = email;

        var prepared = await _thanhToanRepository.PreparePendingPaymentAsync(request, isAuthenticatedCustomer);

        var response = new InitPaymentResponseDto
        {
            DonHangId = prepared.DonHangId,
            MaDonHang = prepared.MaDonHang,
            MaGiaoDich = prepared.MaGiaoDich,
            PhuongThuc = prepared.PhuongThuc,
            TongTienVe = prepared.TongTienVe,
            TongTienSanPham = prepared.TongTienSanPham,
            TienGiam = prepared.TienGiam,
            MaKhuyenMai = prepared.MaKhuyenMai,
            TongThanhToan = prepared.TongThanhToan,
            SoGiayConLai = prepared.SoGiayConLai,
            Mode = "embedded_gateway"
        };

        // Nếu chọn MoMo và bật chế độ Sandbox thật -> gọi test-payment.momo.vn v2
        var isMoMo = string.Equals(request.PhuongThuc, "momo", StringComparison.OrdinalIgnoreCase);
        if (isMoMo && request.UseMoMoSandbox)
        {
            var amountLong = (long)Math.Round(prepared.TongThanhToan, MidpointRounding.AwayFromZero);
            var momoRes = await _momoGateway.CreatePaymentAsync(
                prepared.DonHangId,
                prepared.MaDonHang,
                prepared.MaGiaoDich,
                amountLong,
                prepared.TenPhim);

            if (momoRes.Success && !string.IsNullOrWhiteSpace(momoRes.PayUrl))
            {
                response.Mode = "momo_redirect";
                response.PayUrl = momoRes.PayUrl;
                response.QrCodeUrl = momoRes.QrCodeUrl;
            }
            else
            {
                response.Mode = "embedded_gateway";
                response.WarningMessage =
                    "Cổng MoMo Sandbox tạm thời không phản hồi — đã tự động chuyển sang cổng QR MoMo tích hợp.";
            }
        }

        return response;
    }

    public async Task<(BookingReceiptDto Receipt, int SuatChieuId)> ConfirmMockPaymentAsync(
        ConfirmMockPaymentRequestDto request)
    {
        if (request.DonHangId <= 0)
        {
            throw new ArgumentException("Mã đơn hàng không hợp lệ.");
        }

        if (!request.IsSuccess)
        {
            await _thanhToanRepository.MarkPaymentFailedAsync(request.DonHangId, request.MaGiaoDich);
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(request.FailureReason)
                    ? "Giao dịch bị từ chối hoặc chưa hoàn tất. Ghế vẫn đang được giữ, bạn có thể thử thanh toán lại."
                    : request.FailureReason);
        }

        return await _thanhToanRepository.FinalizePaymentSuccessAsync(
            request.DonHangId,
            request.MaGiaoDich);
    }

    public async Task<(MoMoVerifyResultDto Result, int? BroadcastSuatChieuId)> VerifyMoMoCallbackAsync(
        MoMoCallbackRequestDto callback)
    {
        // 1. Xác thực chữ ký HMAC-SHA256 từ MoMo
        if (!_momoGateway.VerifyCallbackSignature(callback))
        {
            return (new MoMoVerifyResultDto
            {
                IsSuccess = false,
                Message = "Chữ ký xác thực MoMo không hợp lệ (Signature mismatch)."
            }, null);
        }

        // 2. Xác định DonHangId từ extraData hoặc MaGiaoDich (orderId)
        var (extraDonHangId, extraMaDonHang) = MoMoGatewayService.TryParseExtraData(callback.ExtraData);
        var donHangId = extraDonHangId
            ?? await _thanhToanRepository.ResolveDonHangIdByTransactionAsync(callback.OrderId, extraMaDonHang);

        if (!donHangId.HasValue || donHangId.Value <= 0)
        {
            return (new MoMoVerifyResultDto
            {
                IsSuccess = false,
                Message = "Không tìm thấy đơn hàng tương ứng với giao dịch MoMo này."
            }, null);
        }

        // 3. Nếu MoMo báo thanh toán thành công (resultCode == 0)
        if (callback.ResultCode == 0)
        {
            try
            {
                var externalTx = callback.TransId > 0 ? $"MOMO-{callback.TransId}" : callback.OrderId;
                var (receipt, suatChieuId) = await _thanhToanRepository.FinalizePaymentSuccessAsync(
                    donHangId.Value,
                    callback.OrderId,
                    externalTx);

                return (new MoMoVerifyResultDto
                {
                    IsSuccess = true,
                    Message = "Thanh toán MoMo thành công! Vé điện tử của bạn đã sẵn sàng.",
                    DonHangId = receipt.DonHangId,
                    SuatChieuId = receipt.SuatChieuId,
                    PhimId = receipt.PhimId,
                    MaDonHang = receipt.MaDonHang,
                    Receipt = receipt
                }, suatChieuId);
            }
            catch (Exception ex)
            {
                return (new MoMoVerifyResultDto
                {
                    IsSuccess = false,
                    Message = ex.Message,
                    DonHangId = donHangId.Value,
                    MaDonHang = extraMaDonHang
                }, null);
            }
        }

        // 4. Nếu khách hủy hoặc giao dịch MoMo thất bại -> ghi nhận thất bại nhưng vẫn giữ ghế nếu còn hạn
        var failedInfo = await _thanhToanRepository.MarkPaymentFailedAsync(donHangId.Value, callback.OrderId);
        return (new MoMoVerifyResultDto
        {
            IsSuccess = false,
            Message = string.IsNullOrWhiteSpace(callback.Message)
                ? "Giao dịch MoMo chưa hoàn tất hoặc đã bị hủy."
                : $"MoMo: {callback.Message}",
            DonHangId = failedInfo.DonHangId ?? donHangId.Value,
            SuatChieuId = failedInfo.SuatChieuId,
            PhimId = failedInfo.PhimId,
            MaDonHang = failedInfo.MaDonHang ?? extraMaDonHang
        }, null);
    }

    public Task<BookingReceiptDto?> GetReceiptByMaDonHangAsync(string maDonHang)
    {
        return _thanhToanRepository.GetReceiptByMaDonHangAsync(maDonHang);
    }
}
