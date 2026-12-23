using System.Data;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class DonDatVeAdminRepository : IDonDatVeAdminRepository
{
    private const decimal DefaultVipSurcharge = 25000m;
    private const decimal DefaultDoiExtra = 10000m;
    private const int EarlyCheckInWindowMinutes = 60;
    private readonly WebsiteDatVeXemPhimContext _context;

    public DonDatVeAdminRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<AdminDonDatVeListResponseDto> GetAllAsync(string? search, string? trangThai, DateOnly? ngay)
    {
        var now = DateTime.Now;
        var allOrders = await LoadOrdersQuery()
            .OrderByDescending(d => d.NgayDat)
            .ThenByDescending(d => d.DonHangId)
            .ToListAsync();

        // Chỉ giữ các đơn hợp lệ:
        // - Đã thanh toán: luôn hiển thị
        // - Chờ thanh toán: chỉ hiển thị khi đang còn ghế giữ chưa hết hạn
        // - Đã hủy: CHỈ hiển thị các đơn đã từng thanh toán/xuất vé (Ves.Count > 0) rồi mới bị khách hoặc Admin hủy
        var validOrders = allOrders.Where(d =>
        {
            if (string.Equals(d.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (string.Equals(d.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase))
            {
                return d.GiuGhes.Any(h => h.ThoiGianHetHan > now);
            }
            if (string.Equals(d.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase))
            {
                return d.Ves.Count > 0;
            }
            return false;
        }).ToList();

        var mappedAll = validOrders.Select(d => MapOrder(d, now)).ToList();

        // Tính KPI tổng quan (theo toàn bộ đơn hoặc hôm nay)
        var today = DateTime.Today;
        var todayOrders = mappedAll.Where(x => x.NgayDat.Date == today).ToList();
        var totalCount = mappedAll.Count;
        var paidCount = mappedAll.Count(x => string.Equals(x.TrangThaiDon, "Da thanh toan", StringComparison.OrdinalIgnoreCase));
        var pendingCount = mappedAll.Count(x => string.Equals(x.TrangThaiDon, "Cho thanh toan", StringComparison.OrdinalIgnoreCase));
        var cancelledCount = mappedAll.Count(x => string.Equals(x.TrangThaiDon, "Da huy", StringComparison.OrdinalIgnoreCase));
        var checkedInCount = mappedAll.Count(x => x.SoVeDaSuDung > 0);

        var summary = new AdminDonDatVeSummaryDto
        {
            TongDonHomNay = todayOrders.Count,
            MaDonMoiNhat = mappedAll.FirstOrDefault()?.MaDonHang ?? string.Empty,
            TongDon = totalCount,
            DaThanhToan = paidCount,
            TyLeDaThanhToan = totalCount > 0 ? Math.Round(paidCount * 100.0 / totalCount, 1) : 0,
            ChoThanhToan = pendingCount,
            DaHuy = cancelledCount,
            DaSoatVe = checkedInCount
        };

        // Lọc danh sách theo yêu cầu
        IEnumerable<AdminDonDatVeItemDto> filtered = mappedAll;

        if (!string.IsNullOrWhiteSpace(trangThai) && !string.Equals(trangThai, "all", StringComparison.OrdinalIgnoreCase))
        {
            var normalized = trangThai.Trim().ToLowerInvariant();
            filtered = normalized switch
            {
                "paid" or "da thanh toan" => filtered.Where(x => string.Equals(x.TrangThaiDon, "Da thanh toan", StringComparison.OrdinalIgnoreCase)),
                "pending" or "cho thanh toan" => filtered.Where(x => string.Equals(x.TrangThaiDon, "Cho thanh toan", StringComparison.OrdinalIgnoreCase)),
                "cancelled" or "da huy" => filtered.Where(x => string.Equals(x.TrangThaiDon, "Da huy", StringComparison.OrdinalIgnoreCase)),
                _ => filtered
            };
        }

        if (ngay.HasValue)
        {
            var targetDate = ngay.Value.ToDateTime(TimeOnly.MinValue).Date;
            filtered = filtered.Where(x => x.NgayDat.Date == targetDate);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().TrimStart('#').ToLowerInvariant();
            filtered = filtered.Where(x =>
                x.MaDonHang.ToLowerInvariant().Contains(q) ||
                x.HoTenKhach.ToLowerInvariant().Contains(q) ||
                x.SoDienThoai.ToLowerInvariant().Contains(q) ||
                x.Email.ToLowerInvariant().Contains(q) ||
                x.TenPhim.ToLowerInvariant().Contains(q) ||
                x.MaGiaoDich.ToLowerInvariant().Contains(q) ||
                x.Ves.Any(v => v.MaVe.ToLowerInvariant().Contains(q) || v.TenGhe.ToLowerInvariant().Contains(q)));
        }

        return new AdminDonDatVeListResponseDto
        {
            Summary = summary,
            Items = filtered.ToList()
        };
    }

    public async Task<AdminDonDatVeItemDto?> GetByIdAsync(int donHangId)
    {
        var order = await LoadOrdersQuery().FirstOrDefaultAsync(d => d.DonHangId == donHangId);
        return order == null ? null : MapOrder(order, DateTime.Now);
    }

    public async Task<AdminDonDatVeItemDto> CheckInAsync(int donHangId, int? veId, bool forceOverride = false)
    {
        var now = DateTime.Now;
        var donHang = await _context.DonHangs
            .Include(d => d.Ves)
                .ThenInclude(v => v.SuatChieu)
            .FirstOrDefaultAsync(d => d.DonHangId == donHangId)
            ?? throw new KeyNotFoundException("Không tìm thấy đơn đặt vé.");

        if (!string.Equals(donHang.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Chỉ có thể soát vé / check-in cho đơn hàng đã thanh toán.");
        }

        if (donHang.Ves.Count == 0)
        {
            throw new InvalidOperationException("Đơn hàng này không có vé hợp lệ để soát.");
        }

        var suatChieu = donHang.Ves.FirstOrDefault()?.SuatChieu;
        var (checkInState, warningMessage) = EvaluateCheckInEligibility(suatChieu, now);

        // Chặn cứng: suất chiếu đã hủy, vé đã quá giờ kết thúc, hoặc khác ngày chiếu (vé ngày mai/tương lai)
        if (checkInState is "BLOCKED_CANCELLED_SHOWTIME" or "BLOCKED_EXPIRED" or "BLOCKED_WRONG_DATE")
        {
            throw new InvalidOperationException(warningMessage ?? "Vé không đủ điều kiện soát vé tại thời điểm này.");
        }

        // Cảnh báo mềm: quá sớm (> 60 phút trong cùng ngày) hoặc vào trễ khi phim đang chiếu -> yêu cầu xác nhận đặc cách
        if ((checkInState is "WARN_TOO_EARLY" or "WARN_LATE") && !forceOverride)
        {
            throw new InvalidOperationException(
                $"{warningMessage} Vui lòng xác nhận đặc cách để tiếp tục soát vé.");
        }

        if (veId.HasValue && veId.Value > 0)
        {
            var targetTicket = donHang.Ves.FirstOrDefault(v => v.VeId == veId.Value)
                ?? throw new KeyNotFoundException("Không tìm thấy vé trong đơn hàng này.");

            if (string.Equals(targetTicket.TrangThai, "Da su dung", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Vé {targetTicket.MaVe} đã được soát trước đó.");
            }
            if (!string.Equals(targetTicket.TrangThai, "Con hieu luc", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Vé {targetTicket.MaVe} không còn hiệu lực.");
            }

            targetTicket.TrangThai = "Da su dung";
        }
        else
        {
            var validTickets = donHang.Ves
                .Where(v => string.Equals(v.TrangThai, "Con hieu luc", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (validTickets.Count == 0)
            {
                throw new InvalidOperationException("Tất cả vé trong đơn này đã được soát hoặc đã hủy.");
            }

            foreach (var ticket in validTickets)
            {
                ticket.TrangThai = "Da su dung";
            }
        }

        await _context.SaveChangesAsync();

        var refreshed = await GetByIdAsync(donHangId);
        return refreshed!;
    }

    public async Task<(AdminDonDatVeItemDto Order, int? BroadcastSuatChieuId)> CancelOrderAsync(int donHangId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var now = DateTime.Now;
            var donHang = await _context.DonHangs
                .AsSplitQuery()
                .Include(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
                .Include(d => d.GiuGhes)
                .Include(d => d.ThanhToans)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.Combo)
                        .ThenInclude(c => c!.ChiTietCombos)
                            .ThenInclude(ctc => ctc.SanPham)
                .FirstOrDefaultAsync(d => d.DonHangId == donHangId)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn đặt vé.");

            if (!string.Equals(donHang.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase) ||
                donHang.Ves.Count == 0)
            {
                throw new InvalidOperationException(
                    "Chỉ hủy và lưu trạng thái Đã hủy đối với đơn đã thanh toán xong.");
            }

            if (donHang.Ves.Any(v => string.Equals(v.TrangThai, "Da su dung", StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("Không thể hủy đơn hàng đã soát vé / check-in vào rạp.");
            }

            var suatChieu = donHang.Ves.FirstOrDefault()?.SuatChieu;
            var isShowtimeCancelled = IsShowtimeCancelled(suatChieu?.TrangThai);
            if (suatChieu != null && !isShowtimeCancelled && suatChieu.ThoiGianBatDau <= now)
            {
                if (now > suatChieu.ThoiGianKetThuc)
                {
                    throw new InvalidOperationException(
                        $"Suất chiếu đã kết thúc lúc {suatChieu.ThoiGianKetThuc:HH:mm dd/MM/yyyy}, không thể hủy đơn và hoàn tồn kho.");
                }
                throw new InvalidOperationException(
                    $"Suất chiếu đã bắt đầu lúc {suatChieu.ThoiGianBatDau:HH:mm dd/MM/yyyy}, không thể hủy đơn đặt vé.");
            }

            var wasPaid = true;
            int? affectedSuatChieuId =
                donHang.Ves.FirstOrDefault()?.SuatChieuId
                ?? donHang.GiuGhes.FirstOrDefault()?.SuatChieuId;

            // 1. Đổi trạng thái các vé sang "Da huy"
            foreach (var ve in donHang.Ves)
            {
                ve.TrangThai = "Da huy";
            }

            // 2. Xóa các bản ghi GiuGhe nếu đơn đang ở trạng thái chờ thanh toán
            if (donHang.GiuGhes.Count > 0)
            {
                _context.GiuGhes.RemoveRange(donHang.GiuGhes);
            }

            // 3. Hoàn lại tồn kho sản phẩm nếu đơn trước đó đã thanh toán (đã trừ tồn kho)
            if (wasPaid)
            {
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
            }

            // 4. Cập nhật trạng thái thanh toán & đơn hàng
            foreach (var tx in donHang.ThanhToans)
            {
                if (string.Equals(tx.TrangThai, "Thanh cong", StringComparison.OrdinalIgnoreCase))
                {
                    tx.TrangThai = "Hoan tien";
                }
                else if (string.Equals(tx.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase))
                {
                    tx.TrangThai = "That bai";
                }
            }

            donHang.TrangThai = "Da huy";
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var refreshed = await GetByIdAsync(donHangId);
            return (refreshed!, affectedSuatChieuId);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // ==================== PRIVATE HELPERS ====================

    private IQueryable<DonHang> LoadOrdersQuery()
    {
        return _context.DonHangs
            .AsNoTracking()
            .AsSplitQuery()
            .Include(d => d.KhachHang)
                .ThenInclude(k => k.TaiKhoan)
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
                .ThenInclude(h => h.SuatChieu)
                    .ThenInclude(sc => sc.Phim)
            .Include(d => d.GiuGhes)
                .ThenInclude(h => h.SuatChieu)
                    .ThenInclude(sc => sc.PhongChieu)
            .Include(d => d.GiuGhes)
                .ThenInclude(h => h.Ghe)
                    .ThenInclude(g => g.LoaiGhe)
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.SanPham)
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.Combo)
            .Include(d => d.ThanhToans);
    }

    private static AdminDonDatVeItemDto MapOrder(DonHang d, DateTime now)
    {
        var isGuestAccount = string.Equals(d.KhachHang?.TaiKhoan?.TenDangNhap, "khachvanglai", StringComparison.OrdinalIgnoreCase);

        var customerName = !string.IsNullOrWhiteSpace(d.HoTenNguoiNhan)
            ? d.HoTenNguoiNhan
            : (d.KhachHang?.HoTen ?? "Khách vãng lai");
        var customerPhone = !string.IsNullOrWhiteSpace(d.SoDienThoaiNguoiNhan)
            ? d.SoDienThoaiNguoiNhan
            : (d.KhachHang?.SoDienThoai ?? "—");
        var customerEmail = !string.IsNullOrWhiteSpace(d.EmailNguoiNhan)
            ? d.EmailNguoiNhan
            : (isGuestAccount ? "Chưa nhập email" : (d.KhachHang?.TaiKhoan?.Email ?? "—"));

        var suatChieu = d.Ves.FirstOrDefault()?.SuatChieu ?? d.GiuGhes.FirstOrDefault()?.SuatChieu;
        var isPaidOrder = string.Equals(d.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase);
        var isShowtimeCancelled = IsShowtimeCancelled(suatChieu?.TrangThai);
        var isShowtimeEnded = suatChieu != null && now > suatChieu.ThoiGianKetThuc;

        var latestPayment = d.ThanhToans
            .OrderByDescending(t => string.Equals(t.TrangThai, "Thanh cong", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(t => t.ThanhToanId)
            .FirstOrDefault();

        // Danh sách vé thật (hoặc ghế đang tạm giữ nếu đơn vẫn "Cho thanh toan")
        List<AdminDonDatVeTicketDto> ticketList;
        if (d.Ves.Count > 0)
        {
            ticketList = d.Ves
                .OrderBy(v => v.Ghe?.HangGhe)
                .ThenBy(v => v.Ghe?.CotGhe)
                .Select(v =>
                {
                    var effectiveStatus = v.TrangThai;
                    if (isPaidOrder &&
                        isShowtimeEnded &&
                        string.Equals(v.TrangThai, "Con hieu luc", StringComparison.OrdinalIgnoreCase))
                    {
                        effectiveStatus = "Het han";
                    }

                    return new AdminDonDatVeTicketDto
                    {
                        VeId = v.VeId,
                        MaVe = v.MaVe,
                        MaQr = v.MaQr,
                        TenGhe = v.Ghe?.TenGhe ?? "",
                        TenLoaiGhe = NormalizeSeatType(v.Ghe?.LoaiGhe?.TenLoaiGhe),
                        GiaVe = v.GiaVe,
                        TrangThai = effectiveStatus
                    };
                })
                .ToList();
        }
        else if (d.GiuGhes.Count > 0)
        {
            var giaThuong = suatChieu?.GiaVeCoBan ?? 0m;
            var giaVip = suatChieu?.GiaVeVip ?? (giaThuong + DefaultVipSurcharge);
            var giaDoi = suatChieu?.GiaVeDoi ?? (giaThuong * 2m + DefaultDoiExtra);

            ticketList = d.GiuGhes
                .OrderBy(h => h.Ghe?.HangGhe)
                .ThenBy(h => h.Ghe?.CotGhe)
                .Select(h => new AdminDonDatVeTicketDto
                {
                    VeId = 0,
                    MaVe = "Đang tạm giữ",
                    MaQr = "",
                    TenGhe = h.Ghe?.TenGhe ?? "",
                    TenLoaiGhe = NormalizeSeatType(h.Ghe?.LoaiGhe?.TenLoaiGhe),
                    GiaVe = ResolveSeatPrice(h.Ghe?.LoaiGhe?.TenLoaiGhe, giaThuong, giaVip, giaDoi),
                    TrangThai = "Dang giu"
                })
                .ToList();
        }
        else
        {
            ticketList = new List<AdminDonDatVeTicketDto>();
        }

        var concessions = d.ChiTietDonHangs
            .Select(ct => new AdminDonDatVeConcessionDto
            {
                TenMon = ct.Combo?.TenCombo ?? ct.SanPham?.TenSanPham ?? "Bắp nước",
                Loai = ct.ComboId.HasValue ? "Combo" : "SanPham",
                SoLuong = ct.SoLuong,
                DonGia = ct.DonGia,
                ThanhTien = ct.ThanhTien
            })
            .ToList();

        var totalTickets = ticketList.Count;
        var validCount = ticketList.Count(t => string.Equals(t.TrangThai, "Con hieu luc", StringComparison.OrdinalIgnoreCase));
        var usedCount = ticketList.Count(t => string.Equals(t.TrangThai, "Da su dung", StringComparison.OrdinalIgnoreCase));
        var expiredCount = ticketList.Count(t => string.Equals(t.TrangThai, "Het han", StringComparison.OrdinalIgnoreCase));

        string ticketSummaryStatus;
        if (string.Equals(d.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase))
        {
            ticketSummaryStatus = "Da huy";
        }
        else if (string.Equals(d.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase))
        {
            ticketSummaryStatus = "Cho thanh toan";
        }
        else if (usedCount > 0 && validCount == 0 && expiredCount == 0)
        {
            ticketSummaryStatus = "Da su dung";
        }
        else if (usedCount > 0 && (validCount > 0 || expiredCount > 0))
        {
            ticketSummaryStatus = "Da soat mot phan";
        }
        else if (expiredCount > 0 && validCount == 0)
        {
            ticketSummaryStatus = "Het han";
        }
        else if (validCount > 0)
        {
            ticketSummaryStatus = "Con hieu luc";
        }
        else
        {
            ticketSummaryStatus = "Da huy";
        }

        // Đánh giá điều kiện soát vé tại thời điểm hiện tại
        string checkInState = "NOT_APPLICABLE";
        string? checkInWarning = null;
        if (isPaidOrder && validCount > 0)
        {
            (checkInState, checkInWarning) = EvaluateCheckInEligibility(suatChieu, now);
        }
        else if (isPaidOrder && expiredCount > 0 && usedCount == 0)
        {
            checkInState = "BLOCKED_EXPIRED";
            checkInWarning = suatChieu != null
                ? $"Suất chiếu đã kết thúc lúc {suatChieu.ThoiGianKetThuc:HH:mm dd/MM/yyyy} — vé đã hết hiệu lực, không thể soát vé."
                : "Suất chiếu đã kết thúc — vé đã hết hiệu lực.";
        }

        // Đánh giá điều kiện hủy đơn
        bool canCancel = false;
        string? cancelBlockReason = null;
        if (!isPaidOrder || d.Ves.Count == 0)
        {
            cancelBlockReason = "Chỉ áp dụng hủy đơn đối với đơn đã thanh toán.";
        }
        else if (usedCount > 0)
        {
            cancelBlockReason = "Đơn đã có vé soát vào rạp nên không thể hủy.";
        }
        else if (suatChieu != null && !isShowtimeCancelled && suatChieu.ThoiGianBatDau <= now)
        {
            cancelBlockReason = isShowtimeEnded
                ? $"Suất chiếu đã kết thúc lúc {suatChieu.ThoiGianKetThuc:HH:mm dd/MM/yyyy}, không thể hủy đơn."
                : $"Suất chiếu đang diễn ra (từ {suatChieu.ThoiGianBatDau:HH:mm}), không thể hủy đơn.";
        }
        else
        {
            canCancel = true;
        }

        return new AdminDonDatVeItemDto
        {
            DonHangId = d.DonHangId,
            MaDonHang = d.MaDonHang,
            NgayDat = d.NgayDat,
            TrangThaiDon = d.TrangThai,
            HoTenKhach = customerName,
            SoDienThoai = customerPhone,
            Email = customerEmail,
            LaKhachVangLai = isGuestAccount,
            SuatChieuId = suatChieu?.SuatChieuId ?? 0,
            TenPhim = suatChieu?.Phim?.TenPhim ?? "Chưa xác định phim",
            Poster = suatChieu?.Phim?.Poster,
            GioiHanDoTuoi = FormatAgeRating(suatChieu?.Phim?.GioiHanDoTuoi),
            TenPhong = suatChieu?.PhongChieu?.TenPhong ?? "—",
            ThoiGianBatDau = suatChieu?.ThoiGianBatDau,
            ThoiGianKetThuc = suatChieu?.ThoiGianKetThuc,
            TrangThaiSuatChieu = suatChieu?.TrangThai ?? string.Empty,
            TongTienVe = d.TongTienVe,
            TongTienSanPham = d.TongTienSanPham,
            TienGiam = d.TienGiam,
            TongThanhToan = d.TongThanhToan,
            PhuongThucThanhToan = latestPayment?.PhuongThuc ?? "Chưa chọn",
            MaGiaoDich = latestPayment?.MaGiaoDich ?? "—",
            TrangThaiThanhToan = latestPayment?.TrangThai ?? d.TrangThai,
            NgayThanhToan = latestPayment?.NgayThanhToan,
            TrangThaiVeTongHop = ticketSummaryStatus,
            TongSoVe = totalTickets,
            SoVeConHieuLuc = validCount,
            SoVeDaSuDung = usedCount,
            TrangThaiSoatVe = checkInState,
            CanhBaoSoatVe = checkInWarning,
            CoTheHuyDon = canCancel,
            LyDoKhongTheHuy = cancelBlockReason,
            Ves = ticketList,
            Concessions = concessions
        };
    }

    private static (string State, string? Message) EvaluateCheckInEligibility(SuatChieu? suatChieu, DateTime now)
    {
        if (suatChieu == null)
        {
            return ("NOT_APPLICABLE", "Không tìm thấy thông tin suất chiếu của đơn hàng.");
        }

        if (IsShowtimeCancelled(suatChieu.TrangThai))
        {
            return (
                "BLOCKED_CANCELLED_SHOWTIME",
                "Suất chiếu này đã bị hủy hoặc ngừng chiếu — không thể soát vé, vui lòng hủy đơn và hoàn tiền cho khách."
            );
        }

        if (now > suatChieu.ThoiGianKetThuc)
        {
            return (
                "BLOCKED_EXPIRED",
                $"Suất chiếu đã kết thúc lúc {suatChieu.ThoiGianKetThuc:HH:mm dd/MM/yyyy} — vé đã hết hiệu lực, không thể soát vé."
            );
        }

        if (suatChieu.ThoiGianBatDau.Date > now.Date)
        {
            return (
                "BLOCKED_WRONG_DATE",
                $"Vé thuộc suất chiếu ngày {suatChieu.ThoiGianBatDau:dd/MM/yyyy} lúc {suatChieu.ThoiGianBatDau:HH:mm} (không phải hôm nay) — chặn soát vé để tránh soát nhầm ngày."
            );
        }

        if (now > suatChieu.ThoiGianBatDau)
        {
            var lateDuration = FormatDurationVi(now - suatChieu.ThoiGianBatDau);
            return (
                "WARN_LATE",
                $"Phim đã bắt đầu chiếu được {lateDuration} (từ {suatChieu.ThoiGianBatDau:HH:mm}). Hãy kiểm tra trước khi xác nhận cho khách vào rạp trễ."
            );
        }

        if (now < suatChieu.ThoiGianBatDau.AddMinutes(-EarlyCheckInWindowMinutes))
        {
            var earlyDuration = FormatDurationVi(suatChieu.ThoiGianBatDau - now);
            return (
                "WARN_TOO_EARLY",
                $"Chưa tới giờ mở cửa soát vé (mở trước {EarlyCheckInWindowMinutes} phút). Còn {earlyDuration} mới tới suất chiếu lúc {suatChieu.ThoiGianBatDau:HH:mm}."
            );
        }

        return ("READY", null);
    }

    private static bool IsShowtimeCancelled(string? trangThai)
    {
        if (string.IsNullOrWhiteSpace(trangThai)) return false;
        var lower = trangThai.Trim().ToLowerInvariant();
        return lower.Contains("huy") || lower.Contains("hủy") || lower.Contains("ngung") || lower.Contains("ngừng");
    }

    private static string FormatDurationVi(TimeSpan span)
    {
        var totalMinutes = Math.Max(1, (int)Math.Round(span.TotalMinutes));
        if (totalMinutes < 60)
        {
            return $"{totalMinutes} phút";
        }
        var hours = totalMinutes / 60;
        var mins = totalMinutes % 60;
        return mins == 0 ? $"{hours} giờ" : $"{hours} giờ {mins} phút";
    }

    private static string FormatAgeRating(int? ageLimit)
    {
        if (!ageLimit.HasValue || ageLimit.Value <= 0) return "P";
        return $"T{ageLimit.Value}";
    }

    private static string NormalizeSeatType(string? raw)
    {
        var lower = (raw ?? "Thuong").ToLowerInvariant();
        if (lower.Contains("vip")) return "VIP";
        if (lower.Contains("doi") || lower.Contains("đôi") || lower.Contains("sweet")) return "Ghế Đôi";
        return "Thường";
    }

    private static decimal ResolveSeatPrice(string? tenLoaiGhe, decimal thuong, decimal vip, decimal doi)
    {
        var lower = (tenLoaiGhe ?? "Thuong").ToLowerInvariant();
        if (lower.Contains("vip")) return vip;
        if (lower.Contains("doi") || lower.Contains("đôi") || lower.Contains("sweet")) return doi;
        return thuong;
    }
}
