using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class ChiTietDonHang
{
    public int ChiTietDonHangId { get; set; }

    public int DonHangId { get; set; }

    public int? SanPhamId { get; set; }

    public int? ComboId { get; set; }

    public int SoLuong { get; set; }

    public decimal DonGia { get; set; }

    public decimal ThanhTien { get; set; }

    public virtual Combo? Combo { get; set; }

    public virtual DonHang DonHang { get; set; } = null!;

    public virtual SanPham? SanPham { get; set; }
}
