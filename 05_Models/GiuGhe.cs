using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class GiuGhe
{
    public int GiuGheId { get; set; }

    public int SuatChieuId { get; set; }

    public int GheId { get; set; }

    public int DonHangId { get; set; }

    public DateTime ThoiGianGiu { get; set; }

    public DateTime ThoiGianHetHan { get; set; }

    public virtual DonHang DonHang { get; set; } = null!;

    public virtual Ghe Ghe { get; set; } = null!;

    public virtual SuatChieu SuatChieu { get; set; } = null!;
}
