using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class LoaiGhe
{
    public int LoaiGheId { get; set; }

    public string TenLoaiGhe { get; set; } = null!;

    public decimal PhuThu { get; set; }

    public virtual ICollection<Ghe> Ghes { get; set; } = new List<Ghe>();
}
