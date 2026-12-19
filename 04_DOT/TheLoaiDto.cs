namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class TheLoaiDto
{
    public int TheLoaiId { get; set; }
    public string TenTheLoai { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public bool TrangThai { get; set; }
    public int SoLuongPhim { get; set; }
    public List<string> Posters { get; set; } = new();
}
