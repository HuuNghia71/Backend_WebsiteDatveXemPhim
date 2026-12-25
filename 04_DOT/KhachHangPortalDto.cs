namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class KhachHangProfileDto
{
    public int TaiKhoanId { get; set; }
    public int KhachHangId { get; set; }
    public string MaThanhVien { get; set; } = string.Empty;
    public string TenDangNhap { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public DateOnly? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string? DiaChi { get; set; }
    public bool TrangThai { get; set; }
    public DateTime NgayTao { get; set; }

    // Thống kê hạng thành viên & điểm tích lũy (tính động từ đơn đã thanh toán)
    public int DiemTichLuy { get; set; }
    public string HangThanhVien { get; set; } = "Thành viên";
    public string? HangTiepTheo { get; set; }
    public int DiemMucTieu { get; set; }
    public int DiemConThieu { get; set; }
    public int TienTrinhPhanTram { get; set; }
    public int SoPhimDaXem { get; set; }
    public decimal TongChiTieu { get; set; }
    public int SoUuDaiMo { get; set; }
}

public class KhachHangTicketItemDto
{
    public int VeId { get; set; }
    public string MaVe { get; set; } = string.Empty;
    public string MaQr { get; set; } = string.Empty;
    public string TenGhe { get; set; } = string.Empty;
    public string TenLoaiGhe { get; set; } = string.Empty;
    public decimal GiaVe { get; set; }
    public string TrangThai { get; set; } = string.Empty;
}

public class KhachHangOrderItemDto
{
    public int DonHangId { get; set; }
    public string MaDonHang { get; set; } = string.Empty;
    public DateTime NgayDat { get; set; }
    public string TrangThaiDon { get; set; } = string.Empty;
    public string StatusGroup { get; set; } = "upcoming"; // upcoming | watched | cancelled
    public string StatusLabel { get; set; } = string.Empty;

    public int PhimId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? Poster { get; set; }
    public string TenPhong { get; set; } = string.Empty;
    public DateTime? ThoiGianBatDau { get; set; }
    public DateTime? ThoiGianKetThuc { get; set; }

    public string PhuongThucThanhToan { get; set; } = string.Empty;
    public string MaGiaoDich { get; set; } = string.Empty;
    public decimal TongTienVe { get; set; }
    public decimal TongTienSanPham { get; set; }
    public decimal TienGiam { get; set; }
    public decimal TongThanhToan { get; set; }
    public string ConcessionsText { get; set; } = string.Empty;

    public bool CanCancel { get; set; }
    public string? CancelBlockReason { get; set; }
    public bool CanRate { get; set; }
    public bool DaDanhGia { get; set; }

    public List<KhachHangTicketItemDto> Ves { get; set; } = new();
}

public class KhachHangReviewItemDto
{
    public int DanhGiaId { get; set; }
    public int PhimId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? Poster { get; set; }
    public int SoSao { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public DateTime NgayDanhGia { get; set; }
}

public class KhachHangPromoItemDto
{
    public int KhuyenMaiId { get; set; }
    public string MaKhuyenMai { get; set; } = string.Empty;
    public string TenKhuyenMai { get; set; } = string.Empty;
    public string LoaiGiamGia { get; set; } = string.Empty;
    public decimal GiaTriGiam { get; set; }
    public decimal DonHangToiThieu { get; set; }
    public decimal? GiamToiDa { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public int? SoLuong { get; set; }
    public string MoTaDieuKien { get; set; } = string.Empty;
    public bool ChiDanhChoThanhVien { get; set; }
    public string? ThuApDung { get; set; }
    public string? NhanThuApDung { get; set; }
    public DateOnly? NgayApDungDacBiet { get; set; }
    public bool CoTheSaoChep { get; set; } = true;
    public string? LoaiKhoa { get; set; }
    public string? LyDoKhoa { get; set; }
}

public class KhachHangOverviewDto
{
    public KhachHangProfileDto Profile { get; set; } = new();
    public List<KhachHangOrderItemDto> Orders { get; set; } = new();
    public List<KhachHangReviewItemDto> Reviews { get; set; } = new();
    public List<KhachHangPromoItemDto> Promos { get; set; } = new();
}

public class UpdateKhachHangProfileRequestDto
{
    public string HoTen { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public DateOnly? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string? DiaChi { get; set; }
}

public class ChangePasswordRequestDto
{
    public string MatKhauCu { get; set; } = string.Empty;
    public string MatKhauMoi { get; set; } = string.Empty;
    public string XacNhanMatKhauMoi { get; set; } = string.Empty;
}

public class UpsertDanhGiaRequestDto
{
    public int PhimId { get; set; }
    public int SoSao { get; set; }
    public string NoiDung { get; set; } = string.Empty;
}
