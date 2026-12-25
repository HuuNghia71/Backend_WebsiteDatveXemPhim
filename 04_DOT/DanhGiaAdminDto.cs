namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class DanhGiaAdminOverviewDto
{
    public DanhGiaAdminKpiDto Kpi { get; set; } = new();
    public List<DanhGiaStarBucketDto> PhanBoSao { get; set; } = new();
    public List<DanhGiaMovieSummaryDto> TopPhims { get; set; } = new();
    public List<DanhGiaAdminItemDto> Items { get; set; } = new();
}

public class DanhGiaAdminKpiDto
{
    public int TongDanhGia { get; set; }
    public double DiemTrungBinh { get; set; }
    public int DangHienThi { get; set; }
    public int DaAn { get; set; }
    public int DanhGiaTichCuc { get; set; }
    public int DanhGiaTieuCuc { get; set; }
    public int DaPhanHoi { get; set; }
    public int ChuaPhanHoi { get; set; }
}

public class DanhGiaStarBucketDto
{
    public int SoSao { get; set; }
    public int SoLuong { get; set; }
    public double TyLe { get; set; }
}

public class DanhGiaMovieSummaryDto
{
    public int PhimId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? Poster { get; set; }
    public string TrangThaiPhim { get; set; } = string.Empty;
    public int SoLuotDanhGia { get; set; }
    public int SoLuotHienThi { get; set; }
    public double DiemTrungBinh { get; set; }
    public int SoDanhGiaTieuCuc { get; set; }
}

public class DanhGiaAdminItemDto
{
    public int DanhGiaId { get; set; }
    public int PhimId { get; set; }
    public string TenPhim { get; set; } = string.Empty;
    public string? PosterPhim { get; set; }
    public string TrangThaiPhim { get; set; } = string.Empty;

    public int KhachHangId { get; set; }
    public string MaThanhVien { get; set; } = string.Empty;
    public string TenKhachHang { get; set; } = string.Empty;
    public string EmailKhachHang { get; set; } = string.Empty;
    public bool TrangThaiTaiKhoan { get; set; }

    public int SoSao { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public DateTime NgayDanhGia { get; set; }
    public bool TrangThai { get; set; }
    public string? PhanHoiAdmin { get; set; }
    public DateTime? NgayPhanHoi { get; set; }
    public bool DaXacThucMuaVe { get; set; }
}

public class ToggleDanhGiaStatusDto
{
    public bool TrangThai { get; set; }
}

public class ReplyDanhGiaRequestDto
{
    public string? PhanHoiAdmin { get; set; }
}
