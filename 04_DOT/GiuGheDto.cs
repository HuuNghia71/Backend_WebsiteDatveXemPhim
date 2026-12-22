namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class CreateGiuGheRequestDto
{
    public int SuatChieuId { get; set; }
    public List<int> GheIds { get; set; } = new();
    public int? ExistingDonHangId { get; set; }
}

public class GiuGheResponseDto
{
    public int DonHangId { get; set; }
    public string MaDonHang { get; set; } = string.Empty;
    public int SuatChieuId { get; set; }
    public List<int> GheIds { get; set; } = new();
    public List<string> TenGhes { get; set; } = new();
    public decimal TongTienVe { get; set; }
    public DateTime ThoiGianGiu { get; set; }
    public DateTime ThoiGianHetHan { get; set; }
    public int SoGiayConLai { get; set; }
    public string TrangThai { get; set; } = "Cho thanh toan";
}

public class GiuGheStatusDto
{
    public int DonHangId { get; set; }
    public string MaDonHang { get; set; } = string.Empty;
    public int SuatChieuId { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public bool ConHieuLuc { get; set; }
    public DateTime? ThoiGianHetHan { get; set; }
    public int SoGiayConLai { get; set; }
    public List<int> GheIds { get; set; } = new();
    public List<string> TenGhes { get; set; } = new();
    public decimal TongTienVe { get; set; }
}

public class ReleaseGiuGheResponseDto
{
    public int DonHangId { get; set; }
    public int SuatChieuId { get; set; }
    public int SoGheDaNha { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class CleanupExpiredHoldsResultDto
{
    public int SoGheDaDonDep { get; set; }
    public List<int> AffectedSuatChieuIds { get; set; } = new();
}
