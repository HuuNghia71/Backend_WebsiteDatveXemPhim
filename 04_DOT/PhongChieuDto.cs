namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class LoaiGheDto
{
    public int LoaiGheId { get; set; }
    public string TenLoaiGhe { get; set; } = string.Empty;
    public decimal PhuThu { get; set; }
}

public class PhongChieuDto
{
    public int PhongChieuId { get; set; }
    public string TenPhong { get; set; } = string.Empty;
    public int SoHang { get; set; }
    public int SoCot { get; set; }
    public bool TrangThai { get; set; }
    public int TongSoGhe { get; set; }
    public int SoGheThuong { get; set; }
    public int SoGheVip { get; set; }
    public int SoGheDoi { get; set; }
    public int SoSuatChieu { get; set; }
}

public class GheDto
{
    public int GheId { get; set; }
    public int PhongChieuId { get; set; }
    public int LoaiGheId { get; set; }
    public string TenLoaiGhe { get; set; } = string.Empty;
    public decimal PhuThu { get; set; }
    public string TenGhe { get; set; } = string.Empty;
    public string HangGhe { get; set; } = string.Empty;
    public int CotGhe { get; set; }
    public bool TrangThai { get; set; }
}

public class PhongChieuSeatMapDto
{
    public PhongChieuDto PhongChieu { get; set; } = null!;
    public List<GheDto> Ghes { get; set; } = new();
}
