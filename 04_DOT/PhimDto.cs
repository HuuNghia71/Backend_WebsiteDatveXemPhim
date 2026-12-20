namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class PhimTheLoaiItemDto
{
    public int TheLoaiId { get; set; }
    public string TenTheLoai { get; set; } = string.Empty;
}

public class PhimDto
{
    public int PhimId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? DaoDien { get; set; }
    public string? DienVien { get; set; }
    public int ThoiLuong { get; set; }
    public DateOnly? NgayKhoiChieu { get; set; }
    public DateOnly? NgayKetThuc { get; set; }
    public int? GioiHanDoTuoi { get; set; }
    public string? Poster { get; set; }
    public string? AnhNen { get; set; }
    public string? Trailer { get; set; }
    public string? NgonNgu { get; set; }
    public string TrangThai { get; set; } = "Sap chieu";
    public List<PhimTheLoaiItemDto> TheLoais { get; set; } = new();
    public double DiemTrungBinh { get; set; }
    public int SoLuotDanhGia { get; set; }
    public int TongSuatChieu { get; set; }
    public int SoVeDaDat { get; set; }
}
