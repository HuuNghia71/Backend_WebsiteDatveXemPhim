using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim.Models;

public partial class WebsiteDatVeXemPhimContext : DbContext
{
    public WebsiteDatVeXemPhimContext()
    {
    }

    public WebsiteDatVeXemPhimContext(DbContextOptions<WebsiteDatVeXemPhimContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ChiTietCombo> ChiTietCombos { get; set; }

    public virtual DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }

    public virtual DbSet<Combo> Combos { get; set; }

    public virtual DbSet<DanhGium> DanhGia { get; set; }

    public virtual DbSet<DonHang> DonHangs { get; set; }

    public virtual DbSet<Ghe> Ghes { get; set; }

    public virtual DbSet<GiuGhe> GiuGhes { get; set; }

    public virtual DbSet<KhachHang> KhachHangs { get; set; }

    public virtual DbSet<KhuyenMai> KhuyenMais { get; set; }

    public virtual DbSet<LoaiGhe> LoaiGhes { get; set; }

    public virtual DbSet<Phim> Phims { get; set; }

    public virtual DbSet<PhongChieu> PhongChieus { get; set; }

    public virtual DbSet<SanPham> SanPhams { get; set; }

    public virtual DbSet<SuatChieu> SuatChieus { get; set; }

    public virtual DbSet<TaiKhoan> TaiKhoans { get; set; }

    public virtual DbSet<ThanhToan> ThanhToans { get; set; }

    public virtual DbSet<TheLoai> TheLoais { get; set; }

    public virtual DbSet<VaiTro> VaiTros { get; set; }

    public virtual DbSet<Ve> Ves { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer("Data Source=nghia;Initial Catalog=WebsiteDatVeXemPhim;Integrated Security=True;TrustServerCertificate=True;Encrypt=False");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ChiTietCombo>(entity =>
        {
            entity.HasKey(e => new { e.ComboId, e.SanPhamId }).HasName("PK__ChiTietC__8D13D8F186B73F28");

            entity.ToTable("ChiTietCombo");

            entity.Property(e => e.ComboId).HasColumnName("ComboID");
            entity.Property(e => e.SanPhamId).HasColumnName("SanPhamID");

            entity.HasOne(d => d.Combo).WithMany(p => p.ChiTietCombos)
                .HasForeignKey(d => d.ComboId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietCo__Combo__29221CFB");

            entity.HasOne(d => d.SanPham).WithMany(p => p.ChiTietCombos)
                .HasForeignKey(d => d.SanPhamId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietCo__SanPh__2A164134");
        });

        modelBuilder.Entity<ChiTietDonHang>(entity =>
        {
            entity.HasKey(e => e.ChiTietDonHangId).HasName("PK__ChiTietD__45B33F833FFC460D");

            entity.ToTable("ChiTietDonHang");

            entity.Property(e => e.ChiTietDonHangId).HasColumnName("ChiTietDonHangID");
            entity.Property(e => e.ComboId).HasColumnName("ComboID");
            entity.Property(e => e.DonGia).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.DonHangId).HasColumnName("DonHangID");
            entity.Property(e => e.SanPhamId).HasColumnName("SanPhamID");
            entity.Property(e => e.ThanhTien).HasColumnType("decimal(12, 2)");

            entity.HasOne(d => d.Combo).WithMany(p => p.ChiTietDonHangs)
                .HasForeignKey(d => d.ComboId)
                .HasConstraintName("FK__ChiTietDo__Combo__31B762FC");

            entity.HasOne(d => d.DonHang).WithMany(p => p.ChiTietDonHangs)
                .HasForeignKey(d => d.DonHangId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChiTietDo__DonHa__2FCF1A8A");

            entity.HasOne(d => d.SanPham).WithMany(p => p.ChiTietDonHangs)
                .HasForeignKey(d => d.SanPhamId)
                .HasConstraintName("FK__ChiTietDo__SanPh__30C33EC3");
        });

        modelBuilder.Entity<Combo>(entity =>
        {
            entity.HasKey(e => e.ComboId).HasName("PK__Combo__DD42580EF12B1385");

            entity.ToTable("Combo");

            entity.Property(e => e.ComboId).HasColumnName("ComboID");
            entity.Property(e => e.GiaCombo).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.HinhAnh)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.MoTa).HasMaxLength(500);
            entity.Property(e => e.TenCombo).HasMaxLength(150);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
        });

        modelBuilder.Entity<DanhGium>(entity =>
        {
            entity.HasKey(e => e.DanhGiaId).HasName("PK__DanhGia__52C0CA25A040BCED");

            entity.HasIndex(e => new { e.KhachHangId, e.PhimId }, "UQ_DanhGia_KhachHang_Phim").IsUnique();

            entity.Property(e => e.DanhGiaId).HasColumnName("DanhGiaID");
            entity.Property(e => e.KhachHangId).HasColumnName("KhachHangID");
            entity.Property(e => e.NgayDanhGia).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.NoiDung).HasMaxLength(1000);
            entity.Property(e => e.PhimId).HasColumnName("PhimID");
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
            entity.Property(e => e.PhanHoiAdmin).HasMaxLength(1000);

            entity.HasOne(d => d.KhachHang).WithMany(p => p.DanhGia)
                .HasForeignKey(d => d.KhachHangId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DanhGia__KhachHa__3E1D39E1");

            entity.HasOne(d => d.Phim).WithMany(p => p.DanhGia)
                .HasForeignKey(d => d.PhimId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DanhGia__PhimID__3F115E1A");
        });

        modelBuilder.Entity<DonHang>(entity =>
        {
            entity.HasKey(e => e.DonHangId).HasName("PK__DonHang__D159F4DE6DAE4FE3");

            entity.ToTable("DonHang");

            entity.HasIndex(e => e.MaDonHang, "UQ__DonHang__129584AC64692508").IsUnique();

            entity.Property(e => e.DonHangId).HasColumnName("DonHangID");
            entity.Property(e => e.KhachHangId).HasColumnName("KhachHangID");
            entity.Property(e => e.KhuyenMaiId).HasColumnName("KhuyenMaiID");
            entity.Property(e => e.MaDonHang)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.NgayDat).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.TienGiam).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.TongThanhToan).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.TongTienSanPham).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.TongTienVe).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValue("Cho thanh toan");
            entity.Property(e => e.HoTenNguoiNhan)
                .HasMaxLength(100);
            entity.Property(e => e.SoDienThoaiNguoiNhan)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.EmailNguoiNhan)
                .HasMaxLength(150)
                .IsUnicode(false);

            entity.HasOne(d => d.KhachHang).WithMany(p => p.DonHangs)
                .HasForeignKey(d => d.KhachHangId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__DonHang__KhachHa__06CD04F7");

            entity.HasOne(d => d.KhuyenMai).WithMany(p => p.DonHangs)
                .HasForeignKey(d => d.KhuyenMaiId)
                .HasConstraintName("FK__DonHang__KhuyenM__07C12930");
        });

        modelBuilder.Entity<Ghe>(entity =>
        {
            entity.HasKey(e => e.GheId).HasName("PK__Ghe__3EB515B4B0C19ED2");

            entity.ToTable("Ghe");

            entity.HasIndex(e => new { e.PhongChieuId, e.TenGhe }, "UQ_Ghe_Phong_Ten").IsUnique();

            entity.HasIndex(e => new { e.PhongChieuId, e.HangGhe, e.CotGhe }, "UQ_Ghe_Phong_ViTri").IsUnique();

            entity.Property(e => e.GheId).HasColumnName("GheID");
            entity.Property(e => e.HangGhe)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.LoaiGheId).HasColumnName("LoaiGheID");
            entity.Property(e => e.PhongChieuId).HasColumnName("PhongChieuID");
            entity.Property(e => e.TenGhe)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);

            entity.HasOne(d => d.LoaiGhe).WithMany(p => p.Ghes)
                .HasForeignKey(d => d.LoaiGheId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Ghe__LoaiGheID__6C190EBB");

            entity.HasOne(d => d.PhongChieu).WithMany(p => p.Ghes)
                .HasForeignKey(d => d.PhongChieuId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Ghe__PhongChieuI__6B24EA82");
        });

        modelBuilder.Entity<GiuGhe>(entity =>
        {
            entity.HasKey(e => e.GiuGheId).HasName("PK__GiuGhe__E0FF665BCCE59E5D");

            entity.ToTable("GiuGhe");

            entity.HasIndex(e => new { e.SuatChieuId, e.GheId }, "UQ_GiuGhe_Suat_Ghe").IsUnique();

            entity.Property(e => e.GiuGheId).HasColumnName("GiuGheID");
            entity.Property(e => e.DonHangId).HasColumnName("DonHangID");
            entity.Property(e => e.GheId).HasColumnName("GheID");
            entity.Property(e => e.SuatChieuId).HasColumnName("SuatChieuID");
            entity.Property(e => e.ThoiGianGiu).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.DonHang).WithMany(p => p.GiuGhes)
                .HasForeignKey(d => d.DonHangId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__GiuGhe__DonHangI__0F624AF8");

            entity.HasOne(d => d.Ghe).WithMany(p => p.GiuGhes)
                .HasForeignKey(d => d.GheId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__GiuGhe__GheID__0E6E26BF");

            entity.HasOne(d => d.SuatChieu).WithMany(p => p.GiuGhes)
                .HasForeignKey(d => d.SuatChieuId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__GiuGhe__SuatChie__0D7A0286");
        });

        modelBuilder.Entity<KhachHang>(entity =>
        {
            entity.HasKey(e => e.KhachHangId).HasName("PK__KhachHan__880F211B4E2B32B6");

            entity.ToTable("KhachHang");

            entity.HasIndex(e => e.TaiKhoanId, "UQ__KhachHan__9A124B64848F5FA7").IsUnique();

            entity.Property(e => e.KhachHangId).HasColumnName("KhachHangID");
            entity.Property(e => e.DiaChi).HasMaxLength(255);
            entity.Property(e => e.GioiTinh).HasMaxLength(10);
            entity.Property(e => e.HoTen).HasMaxLength(100);
            entity.Property(e => e.SoDienThoai)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.TaiKhoanId).HasColumnName("TaiKhoanID");

            entity.HasOne(d => d.TaiKhoan).WithOne(p => p.KhachHang)
                .HasForeignKey<KhachHang>(d => d.TaiKhoanId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__KhachHang__TaiKh__4CA06362");
        });

        modelBuilder.Entity<KhuyenMai>(entity =>
        {
            entity.HasKey(e => e.KhuyenMaiId).HasName("PK__KhuyenMa__820D747752DF258B");

            entity.ToTable("KhuyenMai");

            entity.HasIndex(e => e.MaKhuyenMai, "UQ__KhuyenMa__6F56B3BC984A48D6").IsUnique();

            entity.Property(e => e.KhuyenMaiId).HasColumnName("KhuyenMaiID");
            entity.Property(e => e.DonHangToiThieu).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.GiaTriGiam).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.GiamToiDa).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.LoaiGiamGia)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.MaKhuyenMai)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.TenKhuyenMai).HasMaxLength(150);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
            entity.Property(e => e.ChiDanhChoThanhVien).HasDefaultValue(false);
            entity.Property(e => e.ThuApDung)
                .HasMaxLength(30)
                .IsUnicode(false);
        });

        modelBuilder.Entity<LoaiGhe>(entity =>
        {
            entity.HasKey(e => e.LoaiGheId).HasName("PK__LoaiGhe__CB960F03E3D19276");

            entity.ToTable("LoaiGhe");

            entity.HasIndex(e => e.TenLoaiGhe, "UQ__LoaiGhe__9BA686F7E092BEF9").IsUnique();

            entity.Property(e => e.LoaiGheId).HasColumnName("LoaiGheID");
            entity.Property(e => e.PhuThu).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.TenLoaiGhe).HasMaxLength(50);
        });

        modelBuilder.Entity<Phim>(entity =>
        {
            entity.HasKey(e => e.PhimId).HasName("PK__Phim__587830C532C08BAA");

            entity.ToTable("Phim");

            entity.Property(e => e.PhimId).HasColumnName("PhimID");
            entity.Property(e => e.DaoDien).HasMaxLength(150);
            entity.Property(e => e.DienVien).HasMaxLength(500);
            entity.Property(e => e.NgonNgu).HasMaxLength(50);
            entity.Property(e => e.Poster)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.AnhNen)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.TenPhim).HasMaxLength(200);
            entity.Property(e => e.Trailer)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValue("Sap chieu");

            entity.HasMany(d => d.TheLoais).WithMany(p => p.Phims)
                .UsingEntity<Dictionary<string, object>>(
                    "PhimTheLoai",
                    r => r.HasOne<TheLoai>().WithMany()
                        .HasForeignKey("TheLoaiId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__Phim_TheL__TheLo__59FA5E80"),
                    l => l.HasOne<Phim>().WithMany()
                        .HasForeignKey("PhimId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__Phim_TheL__PhimI__59063A47"),
                    j =>
                    {
                        j.HasKey("PhimId", "TheLoaiId").HasName("PK__Phim_The__EA39F37653B856B1");
                        j.ToTable("Phim_TheLoai");
                        j.IndexerProperty<int>("PhimId").HasColumnName("PhimID");
                        j.IndexerProperty<int>("TheLoaiId").HasColumnName("TheLoaiID");
                    });
        });

        modelBuilder.Entity<PhongChieu>(entity =>
        {
            entity.HasKey(e => e.PhongChieuId).HasName("PK__PhongChi__B8D91C84008A8147");

            entity.ToTable("PhongChieu");

            entity.HasIndex(e => e.TenPhong, "UQ__PhongChi__AE382B29B3217AB0").IsUnique();

            entity.Property(e => e.PhongChieuId).HasColumnName("PhongChieuID");
            entity.Property(e => e.TenPhong).HasMaxLength(100);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
        });

        modelBuilder.Entity<SanPham>(entity =>
        {
            entity.HasKey(e => e.SanPhamId).HasName("PK__SanPham__05180FF4DE684B83");

            entity.ToTable("SanPham");

            entity.Property(e => e.SanPhamId).HasColumnName("SanPhamID");
            entity.Property(e => e.DonGia).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.HinhAnh)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.LoaiSanPham).HasMaxLength(30);
            entity.Property(e => e.MoTa).HasMaxLength(500);
            entity.Property(e => e.TenSanPham).HasMaxLength(150);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
        });

        modelBuilder.Entity<SuatChieu>(entity =>
        {
            entity.HasKey(e => e.SuatChieuId).HasName("PK__SuatChie__39812535D691A4AC");

            entity.ToTable("SuatChieu");

            entity.HasIndex(e => new { e.PhimId, e.ThoiGianBatDau }, "IX_SuatChieu_Phim_ThoiGian");

            entity.Property(e => e.SuatChieuId).HasColumnName("SuatChieuID");
            entity.Property(e => e.GiaVeCoBan).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.GiaVeVip).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.GiaVeDoi).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.PhimId).HasColumnName("PhimID");
            entity.Property(e => e.PhongChieuId).HasColumnName("PhongChieuID");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValue("Dang mo ban");

            entity.HasOne(d => d.Phim).WithMany(p => p.SuatChieus)
                .HasForeignKey(d => d.PhimId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__SuatChieu__PhimI__72C60C4A");

            entity.HasOne(d => d.PhongChieu).WithMany(p => p.SuatChieus)
                .HasForeignKey(d => d.PhongChieuId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__SuatChieu__Phong__73BA3083");
        });

        modelBuilder.Entity<TaiKhoan>(entity =>
        {
            entity.HasKey(e => e.TaiKhoanId).HasName("PK__TaiKhoan__9A124B65E3F6FDBE");

            entity.ToTable("TaiKhoan");

            entity.HasIndex(e => e.TenDangNhap, "UQ__TaiKhoan__55F68FC025E08B25").IsUnique();

            entity.HasIndex(e => e.Email, "UQ__TaiKhoan__A9D105341431606D").IsUnique();

            entity.Property(e => e.TaiKhoanId).HasColumnName("TaiKhoanID");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.MatKhauHash)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.TenDangNhap)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
            entity.Property(e => e.VaiTroId).HasColumnName("VaiTroID");

            entity.HasOne(d => d.VaiTro).WithMany(p => p.TaiKhoans)
                .HasForeignKey(d => d.VaiTroId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TaiKhoan__VaiTro__48CFD27E");
        });

        modelBuilder.Entity<ThanhToan>(entity =>
        {
            entity.HasKey(e => e.ThanhToanId).HasName("PK__ThanhToa__24A8D68423A04E56");

            entity.ToTable("ThanhToan");

            entity.HasIndex(e => e.MaGiaoDich, "UQ__ThanhToa__0A2A24EAA3F76102").IsUnique();

            entity.Property(e => e.ThanhToanId).HasColumnName("ThanhToanID");
            entity.Property(e => e.DonHangId).HasColumnName("DonHangID");
            entity.Property(e => e.MaGiaoDich)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.PhuongThuc).HasMaxLength(50);
            entity.Property(e => e.SoTien).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValue("Cho thanh toan");

            entity.HasOne(d => d.DonHang).WithMany(p => p.ThanhToans)
                .HasForeignKey(d => d.DonHangId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ThanhToan__DonHa__3864608B");
        });

        modelBuilder.Entity<TheLoai>(entity =>
        {
            entity.HasKey(e => e.TheLoaiId).HasName("PK__TheLoai__241C3B3ABD91E2FB");

            entity.ToTable("TheLoai");

            entity.HasIndex(e => e.TenTheLoai, "UQ__TheLoai__327F958F6DDF10B9").IsUnique();

            entity.Property(e => e.TheLoaiId).HasColumnName("TheLoaiID");
            entity.Property(e => e.TenTheLoai).HasMaxLength(100);
            entity.Property(e => e.Slug)
                .HasMaxLength(120)
                .IsUnicode(false);
            entity.Property(e => e.MoTa).HasMaxLength(500);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
        });

        modelBuilder.Entity<VaiTro>(entity =>
        {
            entity.HasKey(e => e.VaiTroId).HasName("PK__VaiTro__47758136D46BAFC7");

            entity.ToTable("VaiTro");

            entity.HasIndex(e => e.TenVaiTro, "UQ__VaiTro__1DA55814288CAF25").IsUnique();

            entity.Property(e => e.VaiTroId).HasColumnName("VaiTroID");
            entity.Property(e => e.TenVaiTro).HasMaxLength(50);
        });

        modelBuilder.Entity<Ve>(entity =>
        {
            entity.HasKey(e => e.VeId).HasName("PK__Ve__B1C600393CABB9C2");

            entity.ToTable("Ve");

            entity.HasIndex(e => new { e.SuatChieuId, e.GheId }, "UQ_Ve_Suat_Ghe").IsUnique();

            entity.HasIndex(e => e.MaVe, "UQ__Ve__2725100ED12A8AC9").IsUnique();

            entity.HasIndex(e => e.MaQr, "UQ__Ve__2725F85D4F8B329D").IsUnique();

            entity.Property(e => e.VeId).HasColumnName("VeID");
            entity.Property(e => e.DonHangId).HasColumnName("DonHangID");
            entity.Property(e => e.GheId).HasColumnName("GheID");
            entity.Property(e => e.GiaVe).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.MaQr)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("MaQR");
            entity.Property(e => e.MaVe)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.SuatChieuId).HasColumnName("SuatChieuID");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValue("Con hieu luc");

            entity.HasOne(d => d.DonHang).WithMany(p => p.Ves)
                .HasForeignKey(d => d.DonHangId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Ve__DonHangID__18EBB532");

            entity.HasOne(d => d.Ghe).WithMany(p => p.Ves)
                .HasForeignKey(d => d.GheId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Ve__GheID__1AD3FDA4");

            entity.HasOne(d => d.SuatChieu).WithMany(p => p.Ves)
                .HasForeignKey(d => d.SuatChieuId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Ve__SuatChieuID__19DFD96B");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
