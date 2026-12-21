using System.ComponentModel.DataAnnotations;

namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class SuatChieuDetailDto
{
    public int SuatChieuId { get; set; }
    public int PhimId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? Poster { get; set; }
    public int ThoiLuong { get; set; }
    public int? GioiHanDoTuoi { get; set; }
    public int PhongChieuId { get; set; }
    public string TenPhong { get; set; } = string.Empty;
    public DateTime ThoiGianBatDau { get; set; }
    public DateTime ThoiGianKetThuc { get; set; }
    public decimal GiaVeCoBan { get; set; }
    public decimal GiaVeThuong { get; set; }
    public decimal GiaVeVip { get; set; }
    public decimal GiaVeDoi { get; set; }
    public int SoGheDaDat { get; set; }
    public int TongSoGhe { get; set; }
    public string TrangThai { get; set; } = "Dang mo ban";
}

public class CreateUpdateSuatChieuDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn phim.")]
    public int PhimId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn phòng chiếu.")]
    public int PhongChieuId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn thời gian bắt đầu.")]
    public DateTime ThoiGianBatDau { get; set; }

    [Range(0, 10000000, ErrorMessage = "Giá vé cơ bản phải lớn hơn hoặc bằng 0.")]
    public decimal GiaVeCoBan { get; set; }

    [Range(0, 10000000, ErrorMessage = "Giá ghế VIP phải lớn hơn hoặc bằng 0.")]
    public decimal? GiaVeVip { get; set; }

    [Range(0, 10000000, ErrorMessage = "Giá ghế Đôi phải lớn hơn hoặc bằng 0.")]
    public decimal? GiaVeDoi { get; set; }

    public string TrangThai { get; set; } = "Dang mo ban";
}

public class CheckSuatChieuConflictRequestDto
{
    public int? ExcludeSuatChieuId { get; set; }
    public int PhimId { get; set; }
    public int PhongChieuId { get; set; }
    public DateTime ThoiGianBatDau { get; set; }
}

public class CheckSuatChieuConflictResponseDto
{
    public bool HasConflict { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime ThoiGianKetThuc { get; set; }
    public DateTime ThoiGianKetThucDonPhong { get; set; }
    public string? ConflictTenPhim { get; set; }
    public DateTime? ConflictBatDau { get; set; }
    public DateTime? ConflictKetThuc { get; set; }
}

public class SuatChieuSeatItemDto
{
    public int GheId { get; set; }
    public string TenGhe { get; set; } = string.Empty;
    public string HangGhe { get; set; } = string.Empty;
    public int CotGhe { get; set; }
    public int LoaiGheId { get; set; }
    public string TenLoaiGhe { get; set; } = "Thuong";
    public bool TrangThai { get; set; }
    /// <summary>
    /// "trong" | "tam-giu" | "da-dat"
    /// </summary>
    public string TrangThaiDat { get; set; } = "trong";
    public decimal GiaVe { get; set; }
}

public class SuatChieuSeatMapDto
{
    public SuatChieuDetailDto SuatChieu { get; set; } = new();
    public int SoHang { get; set; }
    public int SoCot { get; set; }
    public List<SuatChieuSeatItemDto> Ghes { get; set; } = new();
}
