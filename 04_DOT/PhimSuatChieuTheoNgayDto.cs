namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class SuatChieuItemDto
{
    public int SuatChieuId { get; set; }
    public DateTime ThoiGianBatDau { get; set; }
    public DateTime ThoiGianKetThuc { get; set; }
    public decimal GiaVeCoBan { get; set; }
    public int SoGheDaDat { get; set; }
    public int TongSoGhe { get; set; }
    public string TrangThai { get; set; } = string.Empty;
}

public class PhongChieuSuatChieuGroupDto
{
    public int PhongChieuId { get; set; }
    public string TenPhong { get; set; } = string.Empty;
    public int SucChua { get; set; }
    public List<SuatChieuItemDto> SuatChieus { get; set; } = new();
}

public class PhimSuatChieuTheoNgayDto
{
    public int PhimId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public DateOnly NgayChieu { get; set; }
    public DateOnly? NgayKhoiChieu { get; set; }
    public DateOnly? NgayKetThuc { get; set; }
    public int TongSuatTrongNgay { get; set; }
    public int TongPhongTrongNgay { get; set; }
    public int TongVeDaDat { get; set; }
    public List<PhongChieuSuatChieuGroupDto> PhongChieus { get; set; } = new();
}
