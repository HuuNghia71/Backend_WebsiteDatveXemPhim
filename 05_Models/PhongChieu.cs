using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class PhongChieu
{
    public int PhongChieuId { get; set; }

    public string TenPhong { get; set; } = null!;

    public int SoHang { get; set; }

    public int SoCot { get; set; }

    public bool TrangThai { get; set; }

    public virtual ICollection<Ghe> Ghes { get; set; } = new List<Ghe>();

    public virtual ICollection<SuatChieu> SuatChieus { get; set; } = new List<SuatChieu>();
}
