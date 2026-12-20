using System.ComponentModel.DataAnnotations;

namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class CreateUpdatePhongChieuDto
{
    [Required(ErrorMessage = "Vui lòng nhập tên phòng chiếu.")]
    [MaxLength(100, ErrorMessage = "Tên phòng chiếu tối đa 100 ký tự.")]
    public string TenPhong { get; set; } = string.Empty;

    [Range(4, 12, ErrorMessage = "Số hàng ghế phải từ 4 đến 12.")]
    public int SoHang { get; set; } = 8;

    [Range(6, 14, ErrorMessage = "Số cột ghế phải từ 6 đến 14.")]
    public int SoCot { get; set; } = 10;

    public bool TrangThai { get; set; } = true;
}

public class UpdateSeatCellDto
{
    [Required]
    public string HangGhe { get; set; } = string.Empty;

    [Range(1, 20)]
    public int CotGhe { get; set; }

    public int LoaiGheId { get; set; }

    public bool TrangThai { get; set; } = true;
}

public class UpdateSeatMapRequestDto
{
    [Range(4, 12, ErrorMessage = "Số hàng ghế phải từ 4 đến 12.")]
    public int SoHang { get; set; }

    [Range(6, 14, ErrorMessage = "Số cột ghế phải từ 6 đến 14.")]
    public int SoCot { get; set; }

    public List<UpdateSeatCellDto> Ghes { get; set; } = new();
}
