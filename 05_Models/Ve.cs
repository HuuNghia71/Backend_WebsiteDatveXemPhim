using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class Ve
{
    public int VeId { get; set; }

    public int DonHangId { get; set; }

    public int SuatChieuId { get; set; }

    public int GheId { get; set; }

    public string MaVe { get; set; } = null!;

    public string MaQr { get; set; } = null!;

    public decimal GiaVe { get; set; }

    public DateTime NgayTao { get; set; }

    public string TrangThai { get; set; } = null!;

    public virtual DonHang DonHang { get; set; } = null!;

    public virtual Ghe Ghe { get; set; } = null!;

    public virtual SuatChieu SuatChieu { get; set; } = null!;
}
