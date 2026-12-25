using System.ComponentModel.DataAnnotations;

namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class SanPhamDto
{
    public int SanPhamId { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public string LoaiSanPham { get; set; } = "Bap"; // Bap, Nuoc, Do an, Khac
    public string? MoTa { get; set; }
    public string? HinhAnh { get; set; }
    public decimal DonGia { get; set; }
    public int SoLuongTon { get; set; }
    public bool TrangThai { get; set; }
    public int SoLuongDaBan { get; set; }
    public decimal TongDoanhThu { get; set; }
    public int SoDonHang { get; set; }
    public int SoComboSuDung { get; set; }
}

public class CreateUpdateSanPhamDto
{
    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm.")]
    [MaxLength(150, ErrorMessage = "Tên sản phẩm tối đa 150 ký tự.")]
    public string TenSanPham { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn loại sản phẩm.")]
    public string LoaiSanPham { get; set; } = "Bap";

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    [MaxLength(500, ErrorMessage = "Đường dẫn hình ảnh tối đa 500 ký tự.")]
    public string? HinhAnh { get; set; }

    [Range(0, 10000000, ErrorMessage = "Đơn giá phải lớn hơn hoặc bằng 0.")]
    public decimal DonGia { get; set; }

    [Range(0, 1000000, ErrorMessage = "Số lượng tồn phải lớn hơn hoặc bằng 0.")]
    public int SoLuongTon { get; set; }

    public bool TrangThai { get; set; } = true;
}

public class UpdateTrangThaiDto
{
    public bool TrangThai { get; set; }
}

public class ComboThanhPhanDto
{
    public int SanPhamId { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public string LoaiSanPham { get; set; } = string.Empty;
    public decimal DonGia { get; set; }
    public int SoLuong { get; set; }
    public string? HinhAnh { get; set; }
}

public class ComboDto
{
    public int ComboId { get; set; }
    public string TenCombo { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? HinhAnh { get; set; }
    public decimal GiaCombo { get; set; }
    public decimal GiaGoc { get; set; }
    public bool TrangThai { get; set; }
    public int SoLuongDaBan { get; set; }
    public decimal TongDoanhThu { get; set; }
    public int SoDonHang { get; set; }
    public List<ComboThanhPhanDto> ChiTietCombos { get; set; } = new();
}

public class ComboThanhPhanInputDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Sản phẩm không hợp lệ.")]
    public int SanPhamId { get; set; }

    [Range(1, 50, ErrorMessage = "Số lượng sản phẩm trong combo phải từ 1 đến 50.")]
    public int SoLuong { get; set; } = 1;
}

public class CreateUpdateComboDto
{
    [Required(ErrorMessage = "Vui lòng nhập tên combo.")]
    [MaxLength(150, ErrorMessage = "Tên combo tối đa 150 ký tự.")]
    public string TenCombo { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    [MaxLength(500, ErrorMessage = "Đường dẫn hình ảnh tối đa 500 ký tự.")]
    public string? HinhAnh { get; set; }

    [Range(0, 10000000, ErrorMessage = "Giá combo phải lớn hơn hoặc bằng 0.")]
    public decimal GiaCombo { get; set; }

    public bool TrangThai { get; set; } = true;

    [Required(ErrorMessage = "Vui lòng chọn ít nhất 1 sản phẩm cho combo.")]
    public List<ComboThanhPhanInputDto> ChiTietCombos { get; set; } = new();
}
