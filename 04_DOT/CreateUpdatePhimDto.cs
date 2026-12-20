using System.ComponentModel.DataAnnotations;

namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class CreateUpdatePhimDto
{
    [Required(ErrorMessage = "Vui lòng nhập tên phim.")]
    [MaxLength(200, ErrorMessage = "Tên phim tối đa 200 ký tự.")]
    public string TenPhim { get; set; } = string.Empty;

    public string? MoTa { get; set; }

    [MaxLength(150, ErrorMessage = "Tên đạo diễn tối đa 150 ký tự.")]
    public string? DaoDien { get; set; }

    [MaxLength(500, ErrorMessage = "Danh sách diễn viên tối đa 500 ký tự.")]
    public string? DienVien { get; set; }

    [Range(1, 600, ErrorMessage = "Thời lượng phim phải từ 1 đến 600 phút.")]
    public int ThoiLuong { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày khởi chiếu.")]
    public DateOnly? NgayKhoiChieu { get; set; }

    public DateOnly? NgayKetThuc { get; set; }

    [Range(0, 21, ErrorMessage = "Giới hạn độ tuổi không hợp lệ.")]
    public int? GioiHanDoTuoi { get; set; }

    [MaxLength(500, ErrorMessage = "Đường dẫn poster tối đa 500 ký tự.")]
    public string? Poster { get; set; }

    [MaxLength(500, ErrorMessage = "Đường dẫn ảnh nền tối đa 500 ký tự.")]
    public string? AnhNen { get; set; }

    [MaxLength(500, ErrorMessage = "Đường dẫn trailer tối đa 500 ký tự.")]
    public string? Trailer { get; set; }

    [MaxLength(50, ErrorMessage = "Ngôn ngữ tối đa 50 ký tự.")]
    public string? NgonNgu { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn trạng thái phim.")]
    public string TrangThai { get; set; } = "Sap chieu";

    public List<int> TheLoaiIds { get; set; } = new();
}
