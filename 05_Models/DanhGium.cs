using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class DanhGium
{
    public int DanhGiaId { get; set; }

    public int KhachHangId { get; set; }

    public int PhimId { get; set; }

    public int SoSao { get; set; }

    public string? NoiDung { get; set; }

    public DateTime NgayDanhGia { get; set; }

    public bool TrangThai { get; set; } = true;

    public string? PhanHoiAdmin { get; set; }

    public DateTime? NgayPhanHoi { get; set; }

    public virtual KhachHang KhachHang { get; set; } = null!;

    public virtual Phim Phim { get; set; } = null!;
}
