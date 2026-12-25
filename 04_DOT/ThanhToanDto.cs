namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class CheckoutConcessionItemDto
{
    public string Kind { get; set; } = string.Empty; // "combo" | "product"
    public int Id { get; set; }
    public int SoLuong { get; set; }
}

public class InitPaymentRequestDto
{
    public int DonHangId { get; set; }
    public string HoTenNguoiNhan { get; set; } = string.Empty;
    public string SoDienThoaiNguoiNhan { get; set; } = string.Empty;
    public string EmailNguoiNhan { get; set; } = string.Empty;
    public string PhuongThuc { get; set; } = "momo"; // "momo" | "zalopay" | "atm" | "card"
    public bool UseMoMoSandbox { get; set; } = true;
    public string? MaKhuyenMai { get; set; }
    public List<CheckoutConcessionItemDto> Concessions { get; set; } = new();
}

public class InitPaymentResponseDto
{
    public int DonHangId { get; set; }
    public string MaDonHang { get; set; } = string.Empty;
    public string MaGiaoDich { get; set; } = string.Empty;
    public string PhuongThuc { get; set; } = string.Empty;
    public decimal TongTienVe { get; set; }
    public decimal TongTienSanPham { get; set; }
    public decimal TienGiam { get; set; }
    public string? MaKhuyenMai { get; set; }
    public decimal TongThanhToan { get; set; }
    public int SoGiayConLai { get; set; }

    /// <summary>
    /// "momo_redirect" nếu nhảy sang trang test-payment.momo.vn,
    /// "embedded_gateway" nếu hiển thị QR / Form thẻ ngay trong Modal.
    /// </summary>
    public string Mode { get; set; } = "embedded_gateway";
    public string? PayUrl { get; set; }
    public string? QrCodeUrl { get; set; }
    public string? WarningMessage { get; set; }
}

public class ConfirmMockPaymentRequestDto
{
    public int DonHangId { get; set; }
    public string MaGiaoDich { get; set; } = string.Empty;
    public string PhuongThuc { get; set; } = string.Empty;
    public bool IsSuccess { get; set; } = true;
    public string? FailureReason { get; set; }
}

public class MoMoCallbackRequestDto
{
    public string PartnerCode { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string OrderInfo { get; set; } = string.Empty;
    public string OrderType { get; set; } = string.Empty;
    public long TransId { get; set; }
    public int ResultCode { get; set; }
    public string Message { get; set; } = string.Empty;
    public string PayType { get; set; } = string.Empty;
    public long ResponseTime { get; set; }
    public string ExtraData { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
}

public class MoMoVerifyResultDto
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? DonHangId { get; set; }
    public int? SuatChieuId { get; set; }
    public int? PhimId { get; set; }
    public string? MaDonHang { get; set; }
    public BookingReceiptDto? Receipt { get; set; }
}

public class TicketOutputDto
{
    public int VeId { get; set; }
    public string MaVe { get; set; } = string.Empty;
    public string MaQr { get; set; } = string.Empty;
    public string TenGhe { get; set; } = string.Empty;
    public string TenLoaiGhe { get; set; } = string.Empty;
    public decimal GiaVe { get; set; }
}

public class OrderConcessionOutputDto
{
    public string TenMon { get; set; } = string.Empty;
    public string Loai { get; set; } = string.Empty; // "Combo" | "SanPham"
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien { get; set; }
}

public class BookingReceiptDto
{
    public int DonHangId { get; set; }
    public string MaDonHang { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;
    public DateTime NgayDat { get; set; }
    public DateTime? NgayThanhToan { get; set; }

    public string HoTenNguoiNhan { get; set; } = string.Empty;
    public string SoDienThoaiNguoiNhan { get; set; } = string.Empty;
    public string EmailNguoiNhan { get; set; } = string.Empty;

    public string PhuongThuc { get; set; } = string.Empty;
    public string MaGiaoDich { get; set; } = string.Empty;
    public string TrangThaiThanhToan { get; set; } = string.Empty;

    public int SuatChieuId { get; set; }
    public int PhimId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? Poster { get; set; }
    public string TenPhong { get; set; } = string.Empty;
    public DateTime ThoiGianBatDau { get; set; }

    public decimal TongTienVe { get; set; }
    public decimal TongTienSanPham { get; set; }
    public decimal TienGiam { get; set; }
    public decimal TongThanhToan { get; set; }

    public List<TicketOutputDto> Ves { get; set; } = new();
    public List<OrderConcessionOutputDto> Concessions { get; set; } = new();
}

public class PreparedPaymentRecord
{
    public int DonHangId { get; set; }
    public string MaDonHang { get; set; } = string.Empty;
    public string MaGiaoDich { get; set; } = string.Empty;
    public string PhuongThuc { get; set; } = string.Empty;
    public decimal TongTienVe { get; set; }
    public decimal TongTienSanPham { get; set; }
    public decimal TienGiam { get; set; }
    public string? MaKhuyenMai { get; set; }
    public decimal TongThanhToan { get; set; }
    public int SoGiayConLai { get; set; }
    public string TenPhim { get; set; } = string.Empty;
}
