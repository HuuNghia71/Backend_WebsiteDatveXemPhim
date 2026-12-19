using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class TheLoai
{
    public int TheLoaiId { get; set; }

    public string TenTheLoai { get; set; } = null!;

    public string? Slug { get; set; }

    public string? MoTa { get; set; }

    public bool TrangThai { get; set; } = true;

    public virtual ICollection<Phim> Phims { get; set; } = new List<Phim>();
}
