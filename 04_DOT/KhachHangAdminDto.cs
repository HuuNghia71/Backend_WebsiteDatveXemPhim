namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class KhachHangAdminOverviewDto
{
    public KhachHangAdminKpiDto Kpi { get; set; } = new();
    public List<KhachHangAdminItemDto> Items { get; set; } = new();
}

public class KhachHangAdminKpiDto
{
    public int TongKhachHang { get; set; }
    public int DangHoatDong { get; set; }
    public int DaKhoa { get; set; }
    public int KhachMoi30Ngay { get; set; }
    public decimal TongChiTieuThanhVien { get; set; }
    public int KhachVipCount { get; set; }
    public int SoHangKimCuong { get; set; }
    public int SoHangVang { get; set; }
    public int SoHangBac { get; set; }
    public int SoHangThanhVien { get; set; }
}

public class KhachHangAdminItemDto
{
    public int KhachHangId { get; set; }
    public int TaiKhoanId { get; set; }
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
    public bool LaKhachVangLai { get; set; }

    public int DiemTichLuy { get; set; }
    public string HangThanhVien { get; set; } = "Thành viên";
    public string HangCode { get; set; } = "member";
    public decimal TongChiTieu { get; set; }
    public int SoDonThanhCong { get; set; }
    public int SoDonDaHuy { get; set; }
    public int TongSoVe { get; set; }
    public int SoVeSapChieu { get; set; }
    public int SoDanhGia { get; set; }
    public DateTime? LanDatGanNhat { get; set; }
}

public class KhachHangAdminDetailDto : KhachHangAdminItemDto
{
    public List<KhachHangAdminOrderDto> DonHangs { get; set; } = new();
    public List<KhachHangAdminReviewDto> DanhGias { get; set; } = new();
}

public class KhachHangAdminOrderDto
{
    public int DonHangId { get; set; }
    public string MaDonHang { get; set; } = string.Empty;
    public DateTime NgayDat { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string TenPhim { get; set; } = string.Empty;
    public string TenPhong { get; set; } = string.Empty;
    public DateTime? ThoiGianBatDau { get; set; }
    public List<string> DanhSachGhe { get; set; } = new();
    public string PhuongThucThanhToan { get; set; } = string.Empty;
    public decimal TongTienVe { get; set; }
    public decimal TongTienSanPham { get; set; }
    public decimal TienGiam { get; set; }
    public decimal TongThanhToan { get; set; }
}

public class KhachHangAdminReviewDto
{
    public int DanhGiaId { get; set; }
    public int PhimId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? Poster { get; set; }
    public int SoSao { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public DateTime NgayDanhGia { get; set; }
    public bool TrangThai { get; set; }
    public string? PhanHoiAdmin { get; set; }
}

public class UpdateKhachHangAdminRequestDto
{
    public string HoTen { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public DateOnly? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string? DiaChi { get; set; }
}

public class ToggleKhachHangStatusDto
{
    public bool TrangThai { get; set; }
}

public class ResetKhachHangPasswordDto
{
    public string MatKhauMoi { get; set; } = string.Empty;
}
