namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class PhimDanhGiaDto
{
    public int DanhGiaId { get; set; }
    public string TenKhachHang { get; set; } = string.Empty;
    public int SoSao { get; set; }
    public string? NoiDung { get; set; }
    public DateTime NgayDanhGia { get; set; }
    public string? PhanHoiAdmin { get; set; }
    public DateTime? NgayPhanHoi { get; set; }
}
