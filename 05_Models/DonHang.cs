using System;
using System.Collections.Generic;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class DonHang
{
    public int DonHangId { get; set; }

    public int KhachHangId { get; set; }

    public int? KhuyenMaiId { get; set; }

    public string MaDonHang { get; set; } = null!;

    public DateTime NgayDat { get; set; }

    public decimal TongTienVe { get; set; }

    public decimal TongTienSanPham { get; set; }

    public decimal TienGiam { get; set; }

    public decimal TongThanhToan { get; set; }

    public string TrangThai { get; set; } = null!;

    public string? HoTenNguoiNhan { get; set; }

    public string? SoDienThoaiNguoiNhan { get; set; }

    public string? EmailNguoiNhan { get; set; }

    public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();

    public virtual ICollection<GiuGhe> GiuGhes { get; set; } = new List<GiuGhe>();

    public virtual KhachHang KhachHang { get; set; } = null!;

    public virtual KhuyenMai? KhuyenMai { get; set; }

    public virtual ICollection<ThanhToan> ThanhToans { get; set; } = new List<ThanhToan>();

    public virtual ICollection<Ve> Ves { get; set; } = new List<Ve>();
}
