using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class Phim
{
    public int PhimId { get; set; }

    public string TenPhim { get; set; } = null!;

    public string? MoTa { get; set; }

    public string? DaoDien { get; set; }

    public string? DienVien { get; set; }

    public int ThoiLuong { get; set; }

    public DateOnly? NgayKhoiChieu { get; set; }

    public DateOnly? NgayKetThuc { get; set; }

    public int? GioiHanDoTuoi { get; set; }

    public string? Poster { get; set; }

    public string? AnhNen { get; set; }

    public string? Trailer { get; set; }

    public string? NgonNgu { get; set; }

    public string TrangThai { get; set; } = null!;

    public virtual ICollection<DanhGium> DanhGia { get; set; } = new List<DanhGium>();

    public virtual ICollection<SuatChieu> SuatChieus { get; set; } = new List<SuatChieu>();

    public virtual ICollection<TheLoai> TheLoais { get; set; } = new List<TheLoai>();
}
