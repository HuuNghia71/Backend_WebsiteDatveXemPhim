namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class AdminDonDatVeSummaryDto
{
    public int TongDonHomNay { get; set; }
    public string MaDonMoiNhat { get; set; } = string.Empty;
    public int TongDon { get; set; }
    public int DaThanhToan { get; set; }
    public double TyLeDaThanhToan { get; set; }
    public int ChoThanhToan { get; set; }
    public int DaHuy { get; set; }
    public int DaSoatVe { get; set; }
}

public class AdminDonDatVeTicketDto
{
    public int VeId { get; set; }
    public string MaVe { get; set; } = string.Empty;
    public string MaQr { get; set; } = string.Empty;
    public string TenGhe { get; set; } = string.Empty;
    public string TenLoaiGhe { get; set; } = string.Empty;
    public decimal GiaVe { get; set; }
    public string TrangThai { get; set; } = string.Empty; // "Con hieu luc" | "Da su dung" | "Da huy" | "Dang giu"
}

public class AdminDonDatVeConcessionDto
{
    public string TenMon { get; set; } = string.Empty;
    public string Loai { get; set; } = string.Empty; // "Combo" | "SanPham"
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien { get; set; }
}

public class AdminDonDatVeItemDto
{
    public int DonHangId { get; set; }
    public string MaDonHang { get; set; } = string.Empty;
    public DateTime NgayDat { get; set; }
    public string TrangThaiDon { get; set; } = string.Empty; // "Da thanh toan" | "Cho thanh toan" | "Da huy"

    public string HoTenKhach { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool LaKhachVangLai { get; set; }

    public int SuatChieuId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? Poster { get; set; }
    public string GioiHanDoTuoi { get; set; } = "P";
    public string TenPhong { get; set; } = string.Empty;
    public DateTime? ThoiGianBatDau { get; set; }
    public DateTime? ThoiGianKetThuc { get; set; }
    public string TrangThaiSuatChieu { get; set; } = string.Empty;

    public decimal TongTienVe { get; set; }
    public decimal TongTienSanPham { get; set; }
    public decimal TienGiam { get; set; }
    public decimal TongThanhToan { get; set; }

    public string PhuongThucThanhToan { get; set; } = string.Empty;
    public string MaGiaoDich { get; set; } = string.Empty;
    public string TrangThaiThanhToan { get; set; } = string.Empty;
    public DateTime? NgayThanhToan { get; set; }

    /// <summary>
    /// Tổng hợp trạng thái vé của đơn: "Con hieu luc" | "Da soat mot phan" | "Da su dung" | "Het han" | "Da huy" | "Cho thanh toan"
    /// </summary>
    public string TrangThaiVeTongHop { get; set; } = string.Empty;
    public int TongSoVe { get; set; }
    public int SoVeConHieuLuc { get; set; }
    public int SoVeDaSuDung { get; set; }

    /// <summary>
    /// Trạng thái kiểm tra điều kiện soát vé tại thời điểm hiện tại:
    /// READY | WARN_TOO_EARLY | WARN_LATE | BLOCKED_WRONG_DATE | BLOCKED_EXPIRED | BLOCKED_CANCELLED_SHOWTIME | NOT_APPLICABLE
    /// </summary>
    public string TrangThaiSoatVe { get; set; } = "NOT_APPLICABLE";
    public string? CanhBaoSoatVe { get; set; }
    public bool CoTheHuyDon { get; set; }
    public string? LyDoKhongTheHuy { get; set; }

    public List<AdminDonDatVeTicketDto> Ves { get; set; } = new();
    public List<AdminDonDatVeConcessionDto> Concessions { get; set; } = new();
}

public class AdminDonDatVeListResponseDto
{
    public AdminDonDatVeSummaryDto Summary { get; set; } = new();
    public List<AdminDonDatVeItemDto> Items { get; set; } = new();
}

public class AdminCheckInRequestDto
{
    public int? VeId { get; set; }
    public bool ForceOverride { get; set; }
}
