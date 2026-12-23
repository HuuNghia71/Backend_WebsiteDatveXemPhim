namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class KhuyenMaiAdminOverviewDto
{
    public KhuyenMaiAdminSummaryDto Summary { get; set; } = new();
    public List<KhuyenMaiAdminItemDto> Items { get; set; } = new();
}

public class KhuyenMaiAdminSummaryDto
{
    public int TongChuongTrinh { get; set; }
    public int DangHoatDong { get; set; }
    public int SapDienRa { get; set; }
    public int HetHanHoacHetLuot { get; set; }
    public int TamNgung { get; set; }
    public int TongLuotDaDung { get; set; }
    public decimal TongTienDaGiam { get; set; }
}

public class KhuyenMaiAdminItemDto
{
    public int KhuyenMaiId { get; set; }
    public string MaKhuyenMai { get; set; } = string.Empty;
    public string TenKhuyenMai { get; set; } = string.Empty;
    public string LoaiGiamGia { get; set; } = "PERCENT"; // PERCENT | FIXED
    public decimal GiaTriGiam { get; set; }
    public decimal DonHangToiThieu { get; set; }
    public decimal? GiamToiDa { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public int? SoLuong { get; set; }
    public bool TrangThai { get; set; }

    // Trạng thái thực tế tại thời điểm hiện tại
    // DangHoatDong | SapDienRa | HetHan | HetLuot | TamNgung
    public string TrangThaiHienThi { get; set; } = "DangHoatDong";
    public string NhanTrangThai { get; set; } = string.Empty;

    // Thống kê đối soát thực tế từ bảng DonHang
    public int SoLuotDaDung { get; set; }
    public int TongDonLienKet { get; set; }
    public decimal TongTienDaGiam { get; set; }
    public decimal TongDoanhThuTuMa { get; set; }
    public bool CoTheXoa { get; set; }
}

public class CreateUpdateKhuyenMaiDto
{
    public string MaKhuyenMai { get; set; } = string.Empty;
    public string TenKhuyenMai { get; set; } = string.Empty;
    public string LoaiGiamGia { get; set; } = "PERCENT"; // PERCENT | FIXED
    public decimal GiaTriGiam { get; set; }
    public decimal DonHangToiThieu { get; set; }
    public decimal? GiamToiDa { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public int? SoLuong { get; set; }
    public bool TrangThai { get; set; } = true;
}

public class ToggleKhuyenMaiStatusDto
{
    public bool TrangThai { get; set; }
}
