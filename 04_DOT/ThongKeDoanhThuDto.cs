namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class ThongKeDoanhThuOverviewDto
{
    public string Period { get; set; } = "30d";
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }
    public string GroupBy { get; set; } = "day"; // "day" | "month"
    public string NhanKy { get; set; } = string.Empty;

    public ThongKeKpiDto Kpi { get; set; } = new();
    public List<ThongKeTimePointDto> BieuDoDoanhThu { get; set; } = new();
    public List<ThongKePhuongThucDto> PhuongThucThanhToan { get; set; } = new();
    public List<ThongKePhimDoanhThuDto> TopPhims { get; set; } = new();
    public List<ThongKePhongSeatMapDto> BaoCaoPhongChieu { get; set; } = new();
    public List<ThongKeDonGanDayDto> DonHangGanDay { get; set; } = new();
}

public class ThongKeKpiDto
{
    public decimal TongThucThu { get; set; }
    public decimal KyTruocThucThu { get; set; }
    public double? TangTruongThucThu { get; set; }

    public decimal DoanhThuVe { get; set; }
    public decimal DoanhThuSanPham { get; set; }
    public decimal TongGiamGia { get; set; }
    public double TyTrongVe { get; set; }
    public double TyTrongSanPham { get; set; }

    public int TongDonThanhCong { get; set; }
    public int KyTruocDonThanhCong { get; set; }
    public double? TangTruongDon { get; set; }

    public int TongVeDaBan { get; set; }
    public int KyTruocVeDaBan { get; set; }
    public double? TangTruongVe { get; set; }

    public decimal GiaTriTrungBinhDon { get; set; }
    public double TyLeKemBapNuoc { get; set; }
    public int SoDonCoBapNuoc { get; set; }

    public int SoDonHuyHoan { get; set; }
    public decimal GiaTriHuyHoan { get; set; }

    public double TyLeLapDayTrungBinh { get; set; }
    public int TongSuatChieuTrongKy { get; set; }
}

public class ThongKeTimePointDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string FullLabel { get; set; } = string.Empty;
    public decimal DoanhThuVe { get; set; }
    public decimal DoanhThuSanPham { get; set; }
    public decimal TienGiam { get; set; }
    public decimal ThucThu { get; set; }
    public int SoDon { get; set; }
    public int SoVe { get; set; }
}

public class ThongKePhuongThucDto
{
    public string MaPhuongThuc { get; set; } = string.Empty;
    public string TenPhuongThuc { get; set; } = string.Empty;
    public int SoGiaoDich { get; set; }
    public decimal TongTien { get; set; }
    public double TyLe { get; set; }
}

public class ThongKePhimDoanhThuDto
{
    public int PhimId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? Poster { get; set; }
    public string? AnhNen { get; set; }
    public int ThoiLuong { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public int SoVeDaBan { get; set; }
    public int SoDon { get; set; }
    public int SoSuatChieu { get; set; }
    public decimal DoanhThuVe { get; set; }
    public decimal DoanhThuSanPham { get; set; }
    public decimal TongDoanhThu { get; set; }
    public double TyTrongDoanhThu { get; set; }
    public double TyLeLapDay { get; set; }
}

public class ThongKePhongSeatMapDto
{
    public int PhongChieuId { get; set; }
    public string TenPhong { get; set; } = string.Empty;
    public int SoHang { get; set; }
    public int SoCot { get; set; }

    public int? SuatChieuId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? Poster { get; set; }
    public int ThoiLuong { get; set; }
    public DateTime? ThoiGianBatDau { get; set; }
    public DateTime? ThoiGianKetThuc { get; set; }
    public bool LaSuatSapChieu { get; set; }

    public int TongSoGhe { get; set; }
    public int SoGheDaBan { get; set; }
    public int SoGheDangGiu { get; set; }
    public int SoGheTrong { get; set; }
    public double TyLeLapDay { get; set; }
    public decimal DoanhThuSuat { get; set; }

    public List<ThongKeSeatCellDto> GheList { get; set; } = new();
}

public class ThongKeSeatCellDto
{
    public string TenGhe { get; set; } = string.Empty;
    public string HangGhe { get; set; } = string.Empty;
    public int CotGhe { get; set; }
    public string LoaiGhe { get; set; } = "Thuong";
    public string TrangThai { get; set; } = "empty"; // "sold" | "holding" | "empty" | "disabled"
}

public class ThongKeDonGanDayDto
{
    public int DonHangId { get; set; }
    public string MaDonHang { get; set; } = string.Empty;
    public string TenKhachHang { get; set; } = string.Empty;
    public string TenPhim { get; set; } = string.Empty;
    public int SoVe { get; set; }
    public string PhuongThuc { get; set; } = string.Empty;
    public decimal TongThanhToan { get; set; }
    public DateTime ThoiGianThanhToan { get; set; }
}
