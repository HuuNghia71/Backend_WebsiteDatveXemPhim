using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class Ghe
{
    public int GheId { get; set; }

    public int PhongChieuId { get; set; }

    public int LoaiGheId { get; set; }

    public string TenGhe { get; set; } = null!;

    public string HangGhe { get; set; } = null!;

    public int CotGhe { get; set; }

    public bool TrangThai { get; set; }

    public virtual ICollection<GiuGhe> GiuGhes { get; set; } = new List<GiuGhe>();

    public virtual LoaiGhe LoaiGhe { get; set; } = null!;

    public virtual PhongChieu PhongChieu { get; set; } = null!;

    public virtual ICollection<Ve> Ves { get; set; } = new List<Ve>();
}
