namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class AdminPaymentChannelBreakdownDto
{
    public string PhuongThuc { get; set; } = string.Empty;
    public int SoGiaoDichThanhCong { get; set; }
    public decimal TongThuThanhCong { get; set; }
    public int SoGiaoDichHoanTien { get; set; }
    public decimal TongHoanTien { get; set; }
    public double TyTrongPhanTram { get; set; }
}

public class AdminThanhToanSummaryDto
{
    public int TongGiaoDich { get; set; }
    public int SoGiaoDichHomNay { get; set; }
    public decimal DoanhThuHomNay { get; set; }

    public int SoGiaoDichThanhCong { get; set; }
    public int SoGiaoDichHoanTien { get; set; }
    public int SoGiaoDichChoXuLy { get; set; }
    public int SoGiaoDichThatBai { get; set; }
    public int SoGiaoDichLech { get; set; }

    /// <summary>
    /// Tổng tiền thực thu từ các giao dịch "Thanh cong" (đã tự động trừ các giao dịch đã chuyển sang "Hoan tien").
    /// </summary>
    public decimal TongThuThucTe { get; set; }
    public decimal TongTienVeThucThu { get; set; }
    public decimal TongTienBapNuocThucThu { get; set; }
    public decimal TongTienGiamGia { get; set; }
    public decimal TongHoanTien { get; set; }
}

public class AdminThanhToanItemDto
{
    public int ThanhToanId { get; set; }
    public string MaGiaoDich { get; set; } = string.Empty;
    public string PhuongThuc { get; set; } = string.Empty;
    public decimal SoTienGiaoDich { get; set; }
    public string TrangThaiGiaoDich { get; set; } = string.Empty; // Thanh cong | Hoan tien | Cho thanh toan | That bai
    public DateTime? NgayThanhToan { get; set; }

    // Thông tin đơn đặt vé để đối soát chéo
    public int DonHangId { get; set; }
    public string MaDonHang { get; set; } = string.Empty;
    public DateTime NgayDat { get; set; }
    public string TrangThaiDonHang { get; set; } = string.Empty;
    public string HoTenKhach { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public string TenPhim { get; set; } = string.Empty;
    public string TenPhong { get; set; } = string.Empty;
    public DateTime? ThoiGianBatDau { get; set; }
    public string DanhSachGhe { get; set; } = string.Empty;
    public int SoLuongVe { get; set; }
    public string ConcessionsSummary { get; set; } = string.Empty;

    // Bảng tính toán & kiểm toán 3 chiều
    public decimal TongTienVe { get; set; }
    public decimal TongTienVeTheoVe { get; set; }
    public decimal TongTienSanPham { get; set; }
    public decimal TongTienSanPhamTheoChiTiet { get; set; }
    public decimal TienGiam { get; set; }
    public decimal TongDonHangTinhToan { get; set; }
    public decimal TongThanhToanDonHang { get; set; }
    public decimal ChenhLech { get; set; }

    /// <summary>
    /// KHOP | LECH_TIEN | LECH_TRANG_THAI
    /// </summary>
    public string TrangThaiDoiSoat { get; set; } = "KHOP";
    public string GhiChuDoiSoat { get; set; } = string.Empty;
}

public class AdminThanhToanResponseDto
{
    public AdminThanhToanSummaryDto Summary { get; set; } = new();
    public List<AdminPaymentChannelBreakdownDto> ChannelBreakdowns { get; set; } = new();
    public List<AdminThanhToanItemDto> Items { get; set; } = new();
}
