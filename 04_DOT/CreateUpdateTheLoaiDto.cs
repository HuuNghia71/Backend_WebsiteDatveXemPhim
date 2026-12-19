using System.ComponentModel.DataAnnotations;

namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class CreateUpdateTheLoaiDto
{
    [Required(ErrorMessage = "Vui lòng nhập tên thể loại.")]
    [MaxLength(100, ErrorMessage = "Tên thể loại tối đa 100 ký tự.")]
    public string TenTheLoai { get; set; } = string.Empty;

    [MaxLength(120, ErrorMessage = "Slug tối đa 120 ký tự.")]
    public string? Slug { get; set; }

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    public bool TrangThai { get; set; } = true;
}
