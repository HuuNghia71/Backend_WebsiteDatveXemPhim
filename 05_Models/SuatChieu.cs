using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class SuatChieu
{
    public int SuatChieuId { get; set; }

    public int PhimId { get; set; }

    public int PhongChieuId { get; set; }

    public DateTime ThoiGianBatDau { get; set; }

    public DateTime ThoiGianKetThuc { get; set; }

    public decimal GiaVeCoBan { get; set; }

    public decimal? GiaVeVip { get; set; }

    public decimal? GiaVeDoi { get; set; }

    public string TrangThai { get; set; } = null!;

    public virtual ICollection<GiuGhe> GiuGhes { get; set; } = new List<GiuGhe>();

    public virtual Phim Phim { get; set; } = null!;

    public virtual PhongChieu PhongChieu { get; set; } = null!;

    public virtual ICollection<Ve> Ves { get; set; } = new List<Ve>();
}
