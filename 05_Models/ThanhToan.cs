using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class ThanhToan
{
    public int ThanhToanId { get; set; }

    public int DonHangId { get; set; }

    public string? MaGiaoDich { get; set; }

    public string PhuongThuc { get; set; } = null!;

    public decimal SoTien { get; set; }

    public DateTime? NgayThanhToan { get; set; }

    public string TrangThai { get; set; } = null!;

    public virtual DonHang DonHang { get; set; } = null!;
}
