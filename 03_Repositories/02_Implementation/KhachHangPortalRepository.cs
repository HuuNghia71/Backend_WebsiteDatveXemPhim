using System.Data;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class KhachHangPortalRepository : IKhachHangPortalRepository
{
    private const int MinCancelMinutesBeforeShowtime = 60;
    private readonly WebsiteDatVeXemPhimContext _context;
    private readonly PasswordHasher<TaiKhoan> _passwordHasher = new();

    public KhachHangPortalRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<KhachHangOverviewDto> GetOverviewAsync(int taiKhoanId)
    {
        var now = DateTime.Now;
        var (taiKhoan, khachHang) = await EnsureCustomerProfileAsync(taiKhoanId);

        var rawOrders = await _context.DonHangs
            .AsNoTracking()
            .AsSplitQuery()
            .Where(d => d.KhachHangId == khachHang.KhachHangId)
            .Include(d => d.Ves)
                .ThenInclude(v => v.SuatChieu)
                    .ThenInclude(sc => sc.Phim)
            .Include(d => d.Ves)
                .ThenInclude(v => v.SuatChieu)
                    .ThenInclude(sc => sc.PhongChieu)
            .Include(d => d.Ves)
                .ThenInclude(v => v.Ghe)
                    .ThenInclude(g => g.LoaiGhe)
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.SanPham)
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.Combo)
            .Include(d => d.ThanhToans)
            .OrderByDescending(d => d.NgayDat)
            .ThenByDescending(d => d.DonHangId)
            .ToListAsync();

        var validOrders = rawOrders
            .Where(d =>
                d.Ves.Count > 0 &&
                (string.Equals(d.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(d.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var rawReviews = await _context.DanhGia
            .AsNoTracking()
            .Where(r => r.KhachHangId == khachHang.KhachHangId)
            .Include(r => r.Phim)
            .OrderByDescending(r => r.NgayDanhGia)
            .ThenByDescending(r => r.DanhGiaId)
            .ToListAsync();

        var reviewedPhimIds = rawReviews.Select(r => r.PhimId).ToHashSet();

        var mappedOrders = validOrders
            .Select(d => MapOrder(d, now, reviewedPhimIds))
            .ToList();

        var mappedReviews = rawReviews
            .Select(r => new KhachHangReviewItemDto
            {
                DanhGiaId = r.DanhGiaId,
                PhimId = r.PhimId,
                TenPhim = r.Phim?.TenPhim ?? "Phim Aura Cinema",
                Poster = r.Phim?.Poster,
                SoSao = r.SoSao,
                NoiDung = r.NoiDung ?? string.Empty,
                NgayDanhGia = r.NgayDanhGia
            })
            .ToList();

        var activePromos = await _context.KhuyenMais
            .AsNoTracking()
            .Where(km =>
                km.TrangThai &&
                km.NgayKetThuc >= now &&
                (!km.SoLuong.HasValue || km.SoLuong.Value > 0))
            .OrderBy(km => km.NgayKetThuc)
            .ToListAsync();

        var mappedPromos = activePromos
            .Select(km => MapPromo(km, now))
            .OrderBy(p => p.CoTheSaoChep ? 0 : 1)
            .ThenBy(p => p.NgayKetThuc)
            .ToList();

        var copyableCount = mappedPromos.Count(p => p.CoTheSaoChep);
        var profile = BuildProfileDto(taiKhoan, khachHang, mappedOrders, copyableCount);

        return new KhachHangOverviewDto
        {
            Profile = profile,
            Orders = mappedOrders,
            Reviews = mappedReviews,
            Promos = mappedPromos
        };
    }

    public async Task<KhachHangProfileDto> UpdateProfileAsync(int taiKhoanId, UpdateKhachHangProfileRequestDto request)
    {
        var (taiKhoan, khachHang) = await EnsureCustomerProfileAsync(taiKhoanId);

        khachHang.HoTen = request.HoTen.Trim();
        khachHang.SoDienThoai = string.IsNullOrWhiteSpace(request.SoDienThoai) ? null : request.SoDienThoai.Trim();
        khachHang.NgaySinh = request.NgaySinh;
        khachHang.GioiTinh = string.IsNullOrWhiteSpace(request.GioiTinh) ? null : request.GioiTinh.Trim();
        khachHang.DiaChi = string.IsNullOrWhiteSpace(request.DiaChi) ? null : request.DiaChi.Trim();

        await _context.SaveChangesAsync();

        var overview = await GetOverviewAsync(taiKhoanId);
        return overview.Profile;
    }

    public async Task ChangePasswordAsync(int taiKhoanId, string oldPassword, string newPassword)
    {
        var taiKhoan = await _context.TaiKhoans
            .FirstOrDefaultAsync(t => t.TaiKhoanId == taiKhoanId)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");

        var verify = _passwordHasher.VerifyHashedPassword(taiKhoan, taiKhoan.MatKhauHash, oldPassword);
        if (verify == PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException("Mật khẩu hiện tại không chính xác.");
        }

        taiKhoan.MatKhauHash = _passwordHasher.HashPassword(taiKhoan, newPassword);
        await _context.SaveChangesAsync();
    }

    public async Task<(KhachHangOrderItemDto Order, int? BroadcastSuatChieuId)> CancelOwnOrderAsync(
        int taiKhoanId,
        int donHangId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var now = DateTime.Now;
            var (_, khachHang) = await EnsureCustomerProfileAsync(taiKhoanId);

            var donHang = await _context.DonHangs
                .AsSplitQuery()
                .Include(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
                        .ThenInclude(sc => sc.Phim)
                .Include(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
                        .ThenInclude(sc => sc.PhongChieu)
                .Include(d => d.Ves)
                    .ThenInclude(v => v.Ghe)
                        .ThenInclude(g => g.LoaiGhe)
                .Include(d => d.GiuGhes)
                .Include(d => d.ThanhToans)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.Combo)
                        .ThenInclude(c => c!.ChiTietCombos)
                            .ThenInclude(ctc => ctc.SanPham)
                .FirstOrDefaultAsync(d => d.DonHangId == donHangId && d.KhachHangId == khachHang.KhachHangId)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn đặt vé thuộc tài khoản của bạn.");

            if (!string.Equals(donHang.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase) ||
                donHang.Ves.Count == 0)
            {
                throw new InvalidOperationException("Chỉ có thể hủy các đơn đặt vé đã thanh toán.");
            }

            if (donHang.Ves.Any(v => string.Equals(v.TrangThai, "Da su dung", StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("Không thể hủy vé đã được soát / check-in vào rạp.");
            }

            var suatChieu = donHang.Ves.FirstOrDefault()?.SuatChieu;
            var isShowtimeCancelled = IsShowtimeCancelled(suatChieu?.TrangThai);
            if (suatChieu != null && !isShowtimeCancelled)
            {
                if (now >= suatChieu.ThoiGianBatDau)
                {
                    throw new InvalidOperationException("Suất chiếu đã bắt đầu hoặc đã kết thúc nên không thể hủy vé.");
                }

                if (suatChieu.ThoiGianBatDau < now.AddMinutes(MinCancelMinutesBeforeShowtime))
                {
                    throw new InvalidOperationException(
                        $"Chỉ có thể tự hủy vé trước giờ chiếu tối thiểu {MinCancelMinutesBeforeShowtime} phút.");
                }
            }

            int? affectedSuatChieuId = suatChieu?.SuatChieuId;

            foreach (var ve in donHang.Ves)
            {
                ve.TrangThai = "Da huy";
            }

            if (donHang.GiuGhes.Count > 0)
            {
                _context.GiuGhes.RemoveRange(donHang.GiuGhes);
            }

            // Hoàn lại tồn kho bắp nước / combo
            foreach (var ct in donHang.ChiTietDonHangs)
            {
                if (ct.SanPham != null)
                {
                    ct.SanPham.SoLuongTon += ct.SoLuong;
                }
                else if (ct.Combo != null && ct.Combo.ChiTietCombos.Count > 0)
                {
                    foreach (var comp in ct.Combo.ChiTietCombos)
                    {
                        if (comp.SanPham != null)
                        {
                            comp.SanPham.SoLuongTon += comp.SoLuong * ct.SoLuong;
                        }
                    }
                }
            }

            foreach (var tx in donHang.ThanhToans)
            {
                if (string.Equals(tx.TrangThai, "Thanh cong", StringComparison.OrdinalIgnoreCase))
                {
                    tx.TrangThai = "Hoan tien";
                }
            }

            donHang.TrangThai = "Da huy";
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var reviewedPhimIdList = await _context.DanhGia
                .AsNoTracking()
                .Where(r => r.KhachHangId == khachHang.KhachHangId)
                .Select(r => r.PhimId)
                .ToListAsync();
            var reviewedPhimIds = reviewedPhimIdList.ToHashSet();

            var dto = MapOrder(donHang, DateTime.Now, reviewedPhimIds);
            return (dto, affectedSuatChieuId);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<KhachHangReviewItemDto> UpsertReviewAsync(int taiKhoanId, UpsertDanhGiaRequestDto request)
    {
        var now = DateTime.Now;
        var (_, khachHang) = await EnsureCustomerProfileAsync(taiKhoanId);

        var phim = await _context.Phims
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PhimId == request.PhimId)
            ?? throw new KeyNotFoundException("Không tìm thấy phim để đánh giá.");

        // Kiểm tra khách hàng thực sự đã mua vé (đã soát hoặc đã qua giờ chiếu) cho phim này
        var hasWatchedMovie = await _context.Ves
            .AsNoTracking()
            .Include(v => v.DonHang)
            .Include(v => v.SuatChieu)
            .AnyAsync(v =>
                v.DonHang.KhachHangId == khachHang.KhachHangId &&
                v.DonHang.TrangThai == "Da thanh toan" &&
                v.SuatChieu.PhimId == request.PhimId &&
                (v.TrangThai == "Da su dung" || v.SuatChieu.ThoiGianKetThuc < now));

        if (!hasWatchedMovie)
        {
            throw new InvalidOperationException(
                "Bạn chỉ có thể đánh giá những bộ phim bạn đã xem (đã soát vé hoặc đã hoàn tất suất chiếu).");
        }

        var existing = await _context.DanhGia
            .FirstOrDefaultAsync(r => r.KhachHangId == khachHang.KhachHangId && r.PhimId == request.PhimId);

        if (existing != null)
        {
            existing.SoSao = request.SoSao;
            existing.NoiDung = request.NoiDung.Trim();
            existing.NgayDanhGia = now;
        }
        else
        {
            existing = new DanhGium
            {
                KhachHangId = khachHang.KhachHangId,
                PhimId = request.PhimId,
                SoSao = request.SoSao,
                NoiDung = request.NoiDung.Trim(),
                NgayDanhGia = now
            };
            _context.DanhGia.Add(existing);
        }

        await _context.SaveChangesAsync();

        return new KhachHangReviewItemDto
        {
            DanhGiaId = existing.DanhGiaId,
            PhimId = existing.PhimId,
            TenPhim = phim.TenPhim,
            Poster = phim.Poster,
            SoSao = existing.SoSao,
            NoiDung = existing.NoiDung ?? string.Empty,
            NgayDanhGia = existing.NgayDanhGia
        };
    }

    public async Task DeleteReviewAsync(int taiKhoanId, int danhGiaId)
    {
        var (_, khachHang) = await EnsureCustomerProfileAsync(taiKhoanId);

        var target = await _context.DanhGia
            .FirstOrDefaultAsync(r => r.DanhGiaId == danhGiaId && r.KhachHangId == khachHang.KhachHangId)
            ?? throw new KeyNotFoundException("Không tìm thấy đánh giá cần xóa.");

        _context.DanhGia.Remove(target);
        await _context.SaveChangesAsync();
    }

    // ==================== PRIVATE HELPERS ====================

    private async Task<(TaiKhoan TaiKhoan, KhachHang KhachHang)> EnsureCustomerProfileAsync(int taiKhoanId)
    {
        var taiKhoan = await _context.TaiKhoans
            .Include(t => t.KhachHang)
            .FirstOrDefaultAsync(t => t.TaiKhoanId == taiKhoanId)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản người dùng.");

        if (taiKhoan.KhachHang != null)
        {
            return (taiKhoan, taiKhoan.KhachHang);
        }

        var createdProfile = new KhachHang
        {
            TaiKhoanId = taiKhoan.TaiKhoanId,
            HoTen = taiKhoan.TenDangNhap
        };
        _context.KhachHangs.Add(createdProfile);
        await _context.SaveChangesAsync();
        return (taiKhoan, createdProfile);
    }

    private static KhachHangProfileDto BuildProfileDto(
        TaiKhoan taiKhoan,
        KhachHang khachHang,
        List<KhachHangOrderItemDto> orders,
        int activePromoCount)
    {
        var paidOrders = orders
            .Where(o => string.Equals(o.TrangThaiDon, "Da thanh toan", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var totalSpent = paidOrders.Sum(o => o.TongThanhToan);
        var points = (int)Math.Floor(totalSpent / 10000m);

        var watchedMoviesCount = paidOrders
            .Where(o => o.StatusGroup == "watched")
            .Select(o => o.PhimId)
            .Where(id => id > 0)
            .Distinct()
            .Count();

        string tier;
        string? nextTier;
        int targetPoints;
        int minTierPoints;

        if (points >= 300)
        {
            tier = "Hạng Kim Cương";
            nextTier = null;
            minTierPoints = 300;
            targetPoints = 300;
        }
        else if (points >= 150)
        {
            tier = "Hạng Vàng";
            nextTier = "Kim Cương";
            minTierPoints = 150;
            targetPoints = 300;
        }
        else if (points >= 50)
        {
            tier = "Hạng Bạc";
            nextTier = "Vàng";
            minTierPoints = 50;
            targetPoints = 150;
        }
        else
        {
            tier = "Thành viên";
            nextTier = "Bạc";
            minTierPoints = 0;
            targetPoints = 50;
        }

        var missing = nextTier == null ? 0 : Math.Max(0, targetPoints - points);
        var progress = nextTier == null
            ? 100
            : Math.Clamp((int)Math.Round((points - minTierPoints) * 100.0 / Math.Max(1, targetPoints - minTierPoints)), 0, 100);

        return new KhachHangProfileDto
        {
            TaiKhoanId = taiKhoan.TaiKhoanId,
            KhachHangId = khachHang.KhachHangId,
            MaThanhVien = $"#KH-{khachHang.KhachHangId:D4}",
            TenDangNhap = taiKhoan.TenDangNhap,
            Email = taiKhoan.Email,
            HoTen = khachHang.HoTen,
            SoDienThoai = khachHang.SoDienThoai,
            NgaySinh = khachHang.NgaySinh,
            GioiTinh = khachHang.GioiTinh,
            DiaChi = khachHang.DiaChi,
            TrangThai = taiKhoan.TrangThai,
            NgayTao = taiKhoan.NgayTao,
            DiemTichLuy = points,
            HangThanhVien = tier,
            HangTiepTheo = nextTier,
            DiemMucTieu = targetPoints,
            DiemConThieu = missing,
            TienTrinhPhanTram = progress,
            SoPhimDaXem = watchedMoviesCount,
            TongChiTieu = totalSpent,
            SoUuDaiMo = activePromoCount
        };
    }

    private static KhachHangOrderItemDto MapOrder(
        DonHang d,
        DateTime now,
        HashSet<int> reviewedPhimIds)
    {
        var suatChieu = d.Ves.FirstOrDefault()?.SuatChieu;
        var phim = suatChieu?.Phim;
        var isCancelled = string.Equals(d.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase);
        var usedCount = d.Ves.Count(v => string.Equals(v.TrangThai, "Da su dung", StringComparison.OrdinalIgnoreCase));
        var isShowtimeEnded = suatChieu != null && now > suatChieu.ThoiGianKetThuc;
        var isShowtimeCancelled = IsShowtimeCancelled(suatChieu?.TrangThai);

        string statusGroup;
        string statusLabel;
        bool canCancel = false;
        string? cancelBlockReason = null;
        bool canRate = false;

        if (isCancelled)
        {
            statusGroup = "cancelled";
            statusLabel = "Đã hủy • Đã hoàn ghế & tồn kho";
        }
        else if (usedCount > 0 || isShowtimeEnded)
        {
            statusGroup = "watched";
            statusLabel = usedCount > 0 ? "Đã soát vé • Đã xem" : "Đã qua giờ chiếu";
            canRate = phim != null;
        }
        else
        {
            statusGroup = "upcoming";
            statusLabel = isShowtimeCancelled
                ? "Suất chiếu bị hủy • Có thể hủy vé"
                : "Đã thanh toán • Chưa soát vé";

            if (suatChieu == null || isShowtimeCancelled || suatChieu.ThoiGianBatDau >= now.AddMinutes(MinCancelMinutesBeforeShowtime))
            {
                canCancel = true;
            }
            else if (now >= suatChieu.ThoiGianBatDau)
            {
                cancelBlockReason = "Suất chiếu đang diễn ra, không thể tự hủy vé.";
            }
            else
            {
                cancelBlockReason = $"Chỉ được tự hủy vé trước giờ chiếu tối thiểu {MinCancelMinutesBeforeShowtime} phút.";
            }
        }

        var latestPayment = d.ThanhToans
            .OrderByDescending(t => string.Equals(t.TrangThai, "Thanh cong", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(t => t.ThanhToanId)
            .FirstOrDefault();

        var concessionsParts = d.ChiTietDonHangs
            .Select(ct => $"{ct.Combo?.TenCombo ?? ct.SanPham?.TenSanPham ?? "Bắp nước"} ×{ct.SoLuong}")
            .ToList();

        var ticketList = d.Ves
            .OrderBy(v => v.Ghe?.HangGhe)
            .ThenBy(v => v.Ghe?.CotGhe)
            .Select(v => new KhachHangTicketItemDto
            {
                VeId = v.VeId,
                MaVe = v.MaVe,
                MaQr = v.MaQr,
                TenGhe = v.Ghe?.TenGhe ?? "",
                TenLoaiGhe = NormalizeSeatType(v.Ghe?.LoaiGhe?.TenLoaiGhe),
                GiaVe = v.GiaVe,
                TrangThai = v.TrangThai
            })
            .ToList();

        return new KhachHangOrderItemDto
        {
            DonHangId = d.DonHangId,
            MaDonHang = d.MaDonHang,
            NgayDat = d.NgayDat,
            TrangThaiDon = d.TrangThai,
            StatusGroup = statusGroup,
            StatusLabel = statusLabel,
            PhimId = phim?.PhimId ?? 0,
            TenPhim = phim?.TenPhim ?? "Phim Aura Cinema",
            Poster = phim?.Poster,
            TenPhong = suatChieu?.PhongChieu?.TenPhong ?? "—",
            ThoiGianBatDau = suatChieu?.ThoiGianBatDau,
            ThoiGianKetThuc = suatChieu?.ThoiGianKetThuc,
            PhuongThucThanhToan = latestPayment?.PhuongThuc ?? "Trực tuyến",
            MaGiaoDich = latestPayment?.MaGiaoDich ?? "—",
            TongTienVe = d.TongTienVe,
            TongTienSanPham = d.TongTienSanPham,
            TienGiam = d.TienGiam,
            TongThanhToan = d.TongThanhToan,
            ConcessionsText = concessionsParts.Count > 0 ? string.Join(", ", concessionsParts) : "Không kèm bắp nước",
            CanCancel = canCancel,
            CancelBlockReason = cancelBlockReason,
            CanRate = canRate,
            DaDanhGia = phim != null && reviewedPhimIds.Contains(phim.PhimId),
            Ves = ticketList
        };
    }

    private static KhachHangPromoItemDto MapPromo(KhuyenMai km, DateTime now)
    {
        var isPercent = string.Equals(km.LoaiGiamGia, "PERCENT", StringComparison.OrdinalIgnoreCase) ||
                        km.LoaiGiamGia.Contains("phan", StringComparison.OrdinalIgnoreCase) ||
                        km.LoaiGiamGia.Contains("%", StringComparison.OrdinalIgnoreCase);

        var condParts = new List<string>();
        if (km.DonHangToiThieu > 0)
        {
            condParts.Add($"Đơn tối thiểu {km.DonHangToiThieu:N0}đ");
        }
        else
        {
            condParts.Add("Áp dụng cho mọi đơn đặt vé");
        }

        if (isPercent && km.GiamToiDa.HasValue && km.GiamToiDa.Value > 0)
        {
            condParts.Add($"Giảm tối đa {km.GiamToiDa.Value:N0}đ");
        }

        var today = DateOnly.FromDateTime(now);
        var todayDow = (int)now.DayOfWeek;
        var allowedDays = ParseWeekdays(km.ThuApDung);
        var weekdayLabel = FormatWeekdayList(allowedDays);

        // Thành viên trong /tai-khoan đã đăng nhập nên các mã ChiDanhChoThanhVien được mở khóa;
        // vẫn kiểm tra chặt ngày mở, ngày đặc biệt và thứ trong tuần.
        var canCopy = true;
        string? lockType = null;
        string? lockReason = null;

        if (km.NgayBatDau > now)
        {
            canCopy = false;
            lockType = "UPCOMING";
            lockReason = $"Mã sẽ mở sao chép từ ngày {km.NgayBatDau:dd/MM/yyyy}.";
        }
        else if (km.NgayApDungDacBiet.HasValue && km.NgayApDungDacBiet.Value != today)
        {
            canCopy = false;
            lockType = "SPECIAL_DATE";
            lockReason = $"Mã ngày đặc biệt — chỉ được sao chép vào đúng ngày {km.NgayApDungDacBiet.Value:dd/MM/yyyy}.";
        }
        else if (allowedDays.Count > 0 && !allowedDays.Contains(todayDow))
        {
            canCopy = false;
            lockType = "WEEKDAY";
            lockReason = $"Hôm nay là {FormatSingleWeekday(todayDow)} — mã chỉ cho phép sao chép vào {weekdayLabel}.";
        }

        var displayCode = canCopy ? km.MaKhuyenMai : MaskPromoCode(km.MaKhuyenMai);

        return new KhachHangPromoItemDto
        {
            KhuyenMaiId = km.KhuyenMaiId,
            MaKhuyenMai = displayCode,
            TenKhuyenMai = km.TenKhuyenMai,
            LoaiGiamGia = isPercent ? "PERCENT" : "FIXED",
            GiaTriGiam = km.GiaTriGiam,
            DonHangToiThieu = km.DonHangToiThieu,
            GiamToiDa = km.GiamToiDa,
            NgayBatDau = km.NgayBatDau,
            NgayKetThuc = km.NgayKetThuc,
            SoLuong = km.SoLuong,
            MoTaDieuKien = string.Join(" • ", condParts),
            ChiDanhChoThanhVien = km.ChiDanhChoThanhVien,
            ThuApDung = km.ThuApDung,
            NhanThuApDung = weekdayLabel,
            NgayApDungDacBiet = km.NgayApDungDacBiet,
            CoTheSaoChep = canCopy,
            LoaiKhoa = lockType,
            LyDoKhoa = lockReason
        };
    }

    private static List<int> ParseWeekdays(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new List<int>();
        return raw
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var d) ? d : -1)
            .Where(d => d >= 0 && d <= 6)
            .Distinct()
            .OrderBy(d => d == 0 ? 7 : d)
            .ToList();
    }

    private static string FormatSingleWeekday(int dow) => dow switch
    {
        0 => "Chủ Nhật",
        1 => "Thứ 2",
        2 => "Thứ 3",
        3 => "Thứ 4",
        4 => "Thứ 5",
        5 => "Thứ 6",
        6 => "Thứ 7",
        _ => ""
    };

    private static string? FormatWeekdayList(List<int> days)
    {
        if (days.Count == 0 || days.Count >= 7) return null;
        return string.Join(", ", days.Select(FormatSingleWeekday));
    }

    private static string MaskPromoCode(string code)
    {
        if (string.IsNullOrEmpty(code) || code.Length <= 3) return "••••";
        return $"{code[..2]}{new string('•', Math.Min(5, Math.Max(3, code.Length - 3)))}{code[^1]}";
    }

    private static bool IsShowtimeCancelled(string? trangThai)
    {
        if (string.IsNullOrWhiteSpace(trangThai)) return false;
        var lower = trangThai.Trim().ToLowerInvariant();
        return lower.Contains("huy") || lower.Contains("hủy") || lower.Contains("ngung") || lower.Contains("ngừng");
    }

    private static string NormalizeSeatType(string? raw)
    {
        var lower = (raw ?? "Thuong").ToLowerInvariant();
        if (lower.Contains("vip")) return "VIP";
        if (lower.Contains("doi") || lower.Contains("đôi") || lower.Contains("sweet")) return "Ghế Đôi";
        return "Thường";
    }
}
