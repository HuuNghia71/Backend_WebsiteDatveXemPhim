using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class ChiTietCombo
{
    public int ComboId { get; set; }

    public int SanPhamId { get; set; }

    public int SoLuong { get; set; }

    public virtual Combo Combo { get; set; } = null!;

    public virtual SanPham SanPham { get; set; } = null!;
}
