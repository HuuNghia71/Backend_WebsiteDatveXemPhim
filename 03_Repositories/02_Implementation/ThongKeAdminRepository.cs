using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class ThongKeAdminRepository : IThongKeAdminRepository
{
    private readonly WebsiteDatVeXemPhimContext _context;

    public ThongKeAdminRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<ThongKeDoanhThuOverviewDto> GetDoanhThuOverviewAsync(
        string period,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var now = DateTime.Now;
        var normalizedPeriod = (period ?? "30d").Trim().ToLowerInvariant();

        // Tải toàn bộ đơn hàng có vé hoặc có giá trị thanh toán/hủy (split query sạch)
        var allOrders = await _context.DonHangs
            .AsNoTracking()
            .AsSplitQuery()
            .Where(d =>
                d.TrangThai == "Da thanh toan" ||
                d.TrangThai == "Da huy" ||
                d.TrangThai == "Hoan tien")
            .Include(d => d.KhachHang)
            .Include(d => d.ThanhToans)
            .Include(d => d.Ves)
                .ThenInclude(v => v.SuatChieu)
                    .ThenInclude(sc => sc.Phim)
            .ToListAsync();

        var paidOrdersAll = allOrders
            .Where(d => string.Equals(d.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase) &&
                        (d.Ves.Count > 0 || d.TongThanhToan > 0))
            .Select(d => new OrderRecord(d, ResolveOrderDate(d)))
            .ToList();

        var cancelledOrdersAll = allOrders
            .Where(d => (string.Equals(d.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(d.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase)) &&
                        (d.Ves.Count > 0 || d.TongThanhToan > 0))
            .Select(d => new OrderRecord(d, d.NgayDat))
            .ToList();

        var (start, end, prevStart, prevEnd, periodLabel) = ResolveDateRange(
            normalizedPeriod,
            fromDate,
            toDate,
            now,
            paidOrdersAll);

        var currentPaid = paidOrdersAll
            .Where(o => o.EffectiveDate >= start && o.EffectiveDate <= end)
            .ToList();

        var currentCancelled = cancelledOrdersAll
            .Where(o => o.EffectiveDate >= start && o.EffectiveDate <= end)
            .ToList();

        var previousPaid = (prevStart.HasValue && prevEnd.HasValue)
            ? paidOrdersAll.Where(o => o.EffectiveDate >= prevStart.Value && o.EffectiveDate <= prevEnd.Value).ToList()
            : new List<OrderRecord>();

        // Suất chiếu trong kỳ để tính tỷ lệ lấp đầy thực tế
        var showtimesInPeriod = await _context.SuatChieus
            .AsNoTracking()
            .AsSplitQuery()
            .Where(s =>
                s.ThoiGianBatDau >= start &&
                s.ThoiGianBatDau <= end &&
                s.TrangThai != "Da huy")
            .Include(s => s.PhongChieu)
                .ThenInclude(p => p.Ghes)
            .Include(s => s.Ves)
            .ToListAsync();

        var totalCapacityInPeriod = showtimesInPeriod.Sum(s =>
        {
            var activeSeats = s.PhongChieu.Ghes.Count(g => g.TrangThai);
            return activeSeats > 0 ? activeSeats : s.PhongChieu.SoHang * s.PhongChieu.SoCot;
        });

        var totalSoldInShowtimes = showtimesInPeriod.Sum(s =>
            s.Ves.Count(v =>
                !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase)));

        var avgOccupancy = totalCapacityInPeriod > 0
            ? Math.Round(totalSoldInShowtimes * 100.0 / totalCapacityInPeriod, 1)
            : 0;

        // ==================== KPI ====================
        var totalNet = currentPaid.Sum(o => o.Order.TongThanhToan);
        var totalTicketRev = currentPaid.Sum(o => o.Order.TongTienVe);
        var totalProductRev = currentPaid.Sum(o => o.Order.TongTienSanPham);
        var totalDiscount = currentPaid.Sum(o => o.Order.TienGiam);
        var grossBeforeDiscount = totalTicketRev + totalProductRev;

        var totalOrdersCount = currentPaid.Count;
        var totalTicketsSold = currentPaid.Sum(o => o.Order.Ves.Count);
        var ordersWithSnacks = currentPaid.Count(o => o.Order.TongTienSanPham > 0);

        var prevNet = previousPaid.Sum(o => o.Order.TongThanhToan);
        var prevOrders = previousPaid.Count;
        var prevTickets = previousPaid.Sum(o => o.Order.Ves.Count);

        var hasCompare = prevStart.HasValue && prevEnd.HasValue;

        var kpi = new ThongKeKpiDto
        {
            TongThucThu = totalNet,
            KyTruocThucThu = prevNet,
            TangTruongThucThu = hasCompare ? CalcGrowthPercent(totalNet, prevNet) : null,

            DoanhThuVe = totalTicketRev,
            DoanhThuSanPham = totalProductRev,
            TongGiamGia = totalDiscount,
            TyTrongVe = grossBeforeDiscount > 0 ? Math.Round((double)(totalTicketRev * 100m / grossBeforeDiscount), 1) : 0,
            TyTrongSanPham = grossBeforeDiscount > 0 ? Math.Round((double)(totalProductRev * 100m / grossBeforeDiscount), 1) : 0,

            TongDonThanhCong = totalOrdersCount,
            KyTruocDonThanhCong = prevOrders,
            TangTruongDon = hasCompare ? CalcGrowthPercent(totalOrdersCount, prevOrders) : null,

            TongVeDaBan = totalTicketsSold,
            KyTruocVeDaBan = prevTickets,
            TangTruongVe = hasCompare ? CalcGrowthPercent(totalTicketsSold, prevTickets) : null,

            GiaTriTrungBinhDon = totalOrdersCount > 0 ? Math.Round(totalNet / totalOrdersCount, 0) : 0,
            SoDonCoBapNuoc = ordersWithSnacks,
            TyLeKemBapNuoc = totalOrdersCount > 0 ? Math.Round(ordersWithSnacks * 100.0 / totalOrdersCount, 1) : 0,

            SoDonHuyHoan = currentCancelled.Count,
            GiaTriHuyHoan = currentCancelled.Sum(o => o.Order.TongThanhToan),

            TyLeLapDayTrungBinh = avgOccupancy,
            TongSuatChieuTrongKy = showtimesInPeriod.Count
        };

        // ==================== TIME SERIES CHART ====================
        var spanDays = (end.Date - start.Date).TotalDays + 1;
        var groupBy = spanDays > 45 ? "month" : "day";
        var chartSeries = BuildTimeSeries(currentPaid, start.Date, end.Date, groupBy);

        // ==================== PAYMENT METHODS ====================
        var paymentBreakdown = BuildPaymentMethodBreakdown(currentPaid, totalNet);

        // ==================== TOP MOVIES ====================
        var topMovies = BuildTopMovies(currentPaid, showtimesInPeriod, totalNet);

        // ==================== LIVE ROOM SEAT MAPS ====================
        var roomSeatMaps = await BuildRoomSeatMapsAsync(now);

        // ==================== RECENT PAID ORDERS ====================
        var recentOrders = currentPaid
            .OrderByDescending(o => o.EffectiveDate)
            .ThenByDescending(o => o.Order.DonHangId)
            .Take(8)
            .Select(o =>
            {
                var d = o.Order;
                var phimName = d.Ves.FirstOrDefault()?.SuatChieu?.Phim?.TenPhim ?? "Đặt vé Aura Cinema";
                var customerName = !string.IsNullOrWhiteSpace(d.HoTenNguoiNhan)
                    ? d.HoTenNguoiNhan!
                    : (d.KhachHang?.HoTen ?? "Khách vãng lai");

                return new ThongKeDonGanDayDto
                {
                    DonHangId = d.DonHangId,
                    MaDonHang = d.MaDonHang,
                    TenKhachHang = customerName,
                    TenPhim = phimName,
                    SoVe = d.Ves.Count,
                    PhuongThuc = NormalizePaymentLabel(ResolveOrderPaymentMethod(d)),
                    TongThanhToan = d.TongThanhToan,
                    ThoiGianThanhToan = o.EffectiveDate
                };
            })
            .ToList();

        return new ThongKeDoanhThuOverviewDto
        {
            Period = normalizedPeriod,
            TuNgay = start,
            DenNgay = end,
            GroupBy = groupBy,
            NhanKy = periodLabel,
            Kpi = kpi,
            BieuDoDoanhThu = chartSeries,
            PhuongThucThanhToan = paymentBreakdown,
            TopPhims = topMovies,
            BaoCaoPhongChieu = roomSeatMaps,
            DonHangGanDay = recentOrders
        };
    }

    // ==================== PRIVATE HELPERS ====================

    private sealed record OrderRecord(DonHang Order, DateTime EffectiveDate);

    private static DateTime ResolveOrderDate(DonHang d)
    {
        var successPaymentDate = d.ThanhToans
            .Where(t => string.Equals(t.TrangThai, "Thanh cong", StringComparison.OrdinalIgnoreCase) && t.NgayThanhToan.HasValue)
            .OrderByDescending(t => t.ThanhToanId)
            .Select(t => t.NgayThanhToan)
            .FirstOrDefault();

        return successPaymentDate ?? d.NgayDat;
    }

    private static string ResolveOrderPaymentMethod(DonHang d)
    {
        var tx = d.ThanhToans
            .OrderByDescending(t => string.Equals(t.TrangThai, "Thanh cong", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(t => t.ThanhToanId)
            .FirstOrDefault();

        return tx?.PhuongThuc ?? "Khac";
    }

    private static (DateTime Start, DateTime End, DateTime? PrevStart, DateTime? PrevEnd, string Label) ResolveDateRange(
        string period,
        DateTime? fromDate,
        DateTime? toDate,
        DateTime now,
        List<OrderRecord> allPaid)
    {
        var todayStart = now.Date;
        var todayEnd = todayStart.AddDays(1).AddTicks(-1);

        if (period == "custom" && fromDate.HasValue && toDate.HasValue)
        {
            var s = fromDate.Value.Date;
            var e = toDate.Value.Date.AddDays(1).AddTicks(-1);
            if (e < s) (s, e) = (toDate.Value.Date, fromDate.Value.Date.AddDays(1).AddTicks(-1));
            var days = (int)(e.Date - s.Date).TotalDays + 1;
            var ps = s.AddDays(-days);
            var pe = s.AddTicks(-1);
            return (s, e, ps, pe, $"{s:dd/MM/yyyy} – {e:dd/MM/yyyy}");
        }

        switch (period)
        {
            case "today":
            {
                var ps = todayStart.AddDays(-1);
                var pe = todayStart.AddTicks(-1);
                return (todayStart, todayEnd, ps, pe, $"Hôm nay ({todayStart:dd/MM/yyyy})");
            }
            case "7d":
            {
                var s = todayStart.AddDays(-6);
                var ps = s.AddDays(-7);
                var pe = s.AddTicks(-1);
                return (s, todayEnd, ps, pe, "7 ngày gần nhất");
            }
            case "month":
            {
                var s = new DateTime(now.Year, now.Month, 1);
                var prevMonthStart = s.AddMonths(-1);
                var prevMonthEnd = prevMonthStart.AddDays(Math.Min(now.Day, DateTime.DaysInMonth(prevMonthStart.Year, prevMonthStart.Month))).AddTicks(-1);
                return (s, todayEnd, prevMonthStart, prevMonthEnd, $"Tháng {now:MM/yyyy}");
            }
            case "year":
            {
                var s = new DateTime(now.Year, 1, 1);
                var ps = new DateTime(now.Year - 1, 1, 1);
                var pe = new DateTime(now.Year - 1, now.Month, Math.Min(now.Day, DateTime.DaysInMonth(now.Year - 1, now.Month)), 23, 59, 59);
                return (s, todayEnd, ps, pe, $"Năm {now.Year}");
            }
            case "all":
            {
                var earliest = allPaid.Count > 0
                    ? allPaid.Min(o => o.EffectiveDate).Date
                    : todayStart.AddDays(-29);
                return (earliest, todayEnd, null, null, "Toàn thời gian");
            }
            case "30d":
            default:
            {
                var s = todayStart.AddDays(-29);
                var ps = s.AddDays(-30);
                var pe = s.AddTicks(-1);
                return (s, todayEnd, ps, pe, "30 ngày gần nhất");
            }
        }
    }

    private static double? CalcGrowthPercent(decimal current, decimal previous)
    {
        if (previous == 0)
        {
            return current > 0 ? 100.0 : 0.0;
        }
        return Math.Round((double)((current - previous) * 100m / previous), 1);
    }

    private static List<ThongKeTimePointDto> BuildTimeSeries(
        List<OrderRecord> orders,
        DateTime startDate,
        DateTime endDate,
        string groupBy)
    {
        var points = new List<ThongKeTimePointDto>();

        if (groupBy == "month")
        {
            var grouped = orders
                .GroupBy(o => new { o.EffectiveDate.Year, o.EffectiveDate.Month })
                .ToDictionary(g => (g.Key.Year, g.Key.Month), g => g.ToList());

            var cursor = new DateTime(startDate.Year, startDate.Month, 1);
            var endMonth = new DateTime(endDate.Year, endDate.Month, 1);

            while (cursor <= endMonth)
            {
                grouped.TryGetValue((cursor.Year, cursor.Month), out var bucket);
                bucket ??= new List<OrderRecord>();

                points.Add(new ThongKeTimePointDto
                {
                    Key = $"{cursor:yyyy-MM}",
                    Label = $"T{cursor.Month}/{cursor:yy}",
                    FullLabel = $"Tháng {cursor:MM/yyyy}",
                    DoanhThuVe = bucket.Sum(x => x.Order.TongTienVe),
                    DoanhThuSanPham = bucket.Sum(x => x.Order.TongTienSanPham),
                    TienGiam = bucket.Sum(x => x.Order.TienGiam),
                    ThucThu = bucket.Sum(x => x.Order.TongThanhToan),
                    SoDon = bucket.Count,
                    SoVe = bucket.Sum(x => x.Order.Ves.Count)
                });

                cursor = cursor.AddMonths(1);
            }
        }
        else
        {
            var grouped = orders
                .GroupBy(o => o.EffectiveDate.Date)
                .ToDictionary(g => g.Key, g => g.ToList());

            var cursor = startDate;
            while (cursor <= endDate)
            {
                grouped.TryGetValue(cursor, out var bucket);
                bucket ??= new List<OrderRecord>();

                points.Add(new ThongKeTimePointDto
                {
                    Key = $"{cursor:yyyy-MM-dd}",
                    Label = $"{cursor:dd/MM}",
                    FullLabel = $"{cursor:dd/MM/yyyy}",
                    DoanhThuVe = bucket.Sum(x => x.Order.TongTienVe),
                    DoanhThuSanPham = bucket.Sum(x => x.Order.TongTienSanPham),
                    TienGiam = bucket.Sum(x => x.Order.TienGiam),
                    ThucThu = bucket.Sum(x => x.Order.TongThanhToan),
                    SoDon = bucket.Count,
                    SoVe = bucket.Sum(x => x.Order.Ves.Count)
                });

                cursor = cursor.AddDays(1);
            }
        }

        return points;
    }

    private static List<ThongKePhuongThucDto> BuildPaymentMethodBreakdown(
        List<OrderRecord> orders,
        decimal totalNet)
    {
        return orders
            .GroupBy(o => NormalizePaymentCode(ResolveOrderPaymentMethod(o.Order)))
            .Select(g =>
            {
                var amount = g.Sum(x => x.Order.TongThanhToan);
                return new ThongKePhuongThucDto
                {
                    MaPhuongThuc = g.Key,
                    TenPhuongThuc = GetPaymentDisplayName(g.Key),
                    SoGiaoDich = g.Count(),
                    TongTien = amount,
                    TyLe = totalNet > 0 ? Math.Round((double)(amount * 100m / totalNet), 1) : 0
                };
            })
            .OrderByDescending(x => x.TongTien)
            .ToList();
    }

    private static List<ThongKePhimDoanhThuDto> BuildTopMovies(
        List<OrderRecord> orders,
        List<SuatChieu> showtimesInPeriod,
        decimal totalNet)
    {
        var showtimesByMovie = showtimesInPeriod
            .GroupBy(s => s.PhimId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var movieGroups = orders
            .Select(o => new
            {
                o.Order,
                Phim = o.Order.Ves.FirstOrDefault()?.SuatChieu?.Phim
            })
            .Where(x => x.Phim != null)
            .GroupBy(x => x.Phim!.PhimId);

        var result = new List<ThongKePhimDoanhThuDto>();

        foreach (var group in movieGroups)
        {
            var phim = group.First().Phim!;
            var ticketRev = group.Sum(x => x.Order.TongTienVe);
            var productRev = group.Sum(x => x.Order.TongTienSanPham);
            var netRev = group.Sum(x => x.Order.TongThanhToan);
            var tickets = group.Sum(x => x.Order.Ves.Count);

            showtimesByMovie.TryGetValue(phim.PhimId, out var movieShowtimes);
            movieShowtimes ??= new List<SuatChieu>();

            var cap = movieShowtimes.Sum(s =>
            {
                var active = s.PhongChieu.Ghes.Count(g => g.TrangThai);
                return active > 0 ? active : s.PhongChieu.SoHang * s.PhongChieu.SoCot;
            });
            var soldInPeriodShowtimes = movieShowtimes.Sum(s =>
                s.Ves.Count(v =>
                    !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase)));

            result.Add(new ThongKePhimDoanhThuDto
            {
                PhimId = phim.PhimId,
                TenPhim = phim.TenPhim,
                Poster = phim.Poster,
                AnhNen = phim.AnhNen,
                ThoiLuong = phim.ThoiLuong,
                TrangThai = phim.TrangThai,
                SoVeDaBan = tickets,
                SoDon = group.Count(),
                SoSuatChieu = movieShowtimes.Count,
                DoanhThuVe = ticketRev,
                DoanhThuSanPham = productRev,
                TongDoanhThu = netRev,
                TyTrongDoanhThu = totalNet > 0 ? Math.Round((double)(netRev * 100m / totalNet), 1) : 0,
                TyLeLapDay = cap > 0 ? Math.Round(soldInPeriodShowtimes * 100.0 / cap, 1) : 0
            });
        }

        return result
            .OrderByDescending(m => m.TongDoanhThu)
            .ThenByDescending(m => m.SoVeDaBan)
            .ToList();
    }

    private async Task<List<ThongKePhongSeatMapDto>> BuildRoomSeatMapsAsync(DateTime now)
    {
        var rooms = await _context.PhongChieus
            .AsNoTracking()
            .AsSplitQuery()
            .Where(p => p.TrangThai)
            .Include(p => p.Ghes)
                .ThenInclude(g => g.LoaiGhe)
            .Include(p => p.SuatChieus)
                .ThenInclude(s => s.Phim)
            .Include(p => p.SuatChieus)
                .ThenInclude(s => s.Ves)
            .Include(p => p.SuatChieus)
                .ThenInclude(s => s.GiuGhes)
            .OrderBy(p => p.TenPhong)
            .ToListAsync();

        var reports = new List<ThongKePhongSeatMapDto>();

        foreach (var room in rooms)
        {
            var validShowtimes = room.SuatChieus
                .Where(s => !string.Equals(s.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Ưu tiên suất đang chiếu hoặc sắp chiếu gần nhất; nếu hết suất hôm nay thì lấy suất gần nhất đã chiếu
            var upcoming = validShowtimes
                .Where(s => s.ThoiGianKetThuc >= now)
                .OrderBy(s => s.ThoiGianBatDau)
                .FirstOrDefault();

            var selected = upcoming ?? validShowtimes
                .OrderByDescending(s => s.ThoiGianBatDau)
                .FirstOrDefault();

            var soldSeatIds = new HashSet<int>();
            var heldSeatIds = new HashSet<int>();
            decimal showtimeRevenue = 0;

            if (selected != null)
            {
                var validTickets = selected.Ves
                    .Where(v =>
                        !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                soldSeatIds = validTickets.Select(v => v.GheId).ToHashSet();
                showtimeRevenue = validTickets.Sum(v => v.GiaVe);

                heldSeatIds = selected.GiuGhes
                    .Where(h => h.ThoiGianHetHan > now && !soldSeatIds.Contains(h.GheId))
                    .Select(h => h.GheId)
                    .ToHashSet();
            }

            var seats = room.Ghes
                .OrderBy(g => g.HangGhe)
                .ThenBy(g => g.CotGhe)
                .Select(g =>
                {
                    var state = !g.TrangThai
                        ? "disabled"
                        : soldSeatIds.Contains(g.GheId)
                            ? "sold"
                            : heldSeatIds.Contains(g.GheId)
                                ? "holding"
                                : "empty";

                    return new ThongKeSeatCellDto
                    {
                        TenGhe = g.TenGhe,
                        HangGhe = g.HangGhe,
                        CotGhe = g.CotGhe,
                        LoaiGhe = g.LoaiGhe?.TenLoaiGhe ?? "Thuong",
                        TrangThai = state
                    };
                })
                .ToList();

            var activeTotal = seats.Count(s => s.TrangThai != "disabled");
            var soldCount = seats.Count(s => s.TrangThai == "sold");
            var heldCount = seats.Count(s => s.TrangThai == "holding");
            var emptyCount = Math.Max(0, activeTotal - soldCount - heldCount);

            reports.Add(new ThongKePhongSeatMapDto
            {
                PhongChieuId = room.PhongChieuId,
                TenPhong = room.TenPhong,
                SoHang = room.SoHang,
                SoCot = room.SoCot,
                SuatChieuId = selected?.SuatChieuId,
                TenPhim = selected?.Phim?.TenPhim ?? "Chưa có suất chiếu",
                Poster = selected?.Phim?.Poster,
                ThoiLuong = selected?.Phim?.ThoiLuong ?? 0,
                ThoiGianBatDau = selected?.ThoiGianBatDau,
                ThoiGianKetThuc = selected?.ThoiGianKetThuc,
                LaSuatSapChieu = upcoming != null,
                TongSoGhe = activeTotal,
                SoGheDaBan = soldCount,
                SoGheDangGiu = heldCount,
                SoGheTrong = emptyCount,
                TyLeLapDay = activeTotal > 0 ? Math.Round(soldCount * 100.0 / activeTotal, 1) : 0,
                DoanhThuSuat = showtimeRevenue,
                GheList = seats
            });
        }

        return reports
            .OrderByDescending(r => r.TyLeLapDay)
            .ThenBy(r => r.TenPhong)
            .ToList();
    }

    private static string NormalizePaymentCode(string raw)
    {
        var lower = (raw ?? string.Empty).Trim().ToLowerInvariant();
        if (lower.Contains("momo")) return "momo";
        if (lower.Contains("zalo")) return "zalopay";
        if (lower.Contains("quoc te") || lower.Contains("quốc tế") || lower.Contains("visa") || lower.Contains("master")) return "international_card";
        if (lower.Contains("noi dia") || lower.Contains("nội địa") || lower.Contains("atm") || lower.Contains("napas")) return "domestic_card";
        if (lower.Contains("vnpay")) return "vnpay";
        if (lower.Contains("tien mat") || lower.Contains("tiền mặt") || lower.Contains("quay") || lower.Contains("quầy")) return "cash";
        return "other";
    }

    private static string GetPaymentDisplayName(string code) => code switch
    {
        "momo" => "Ví MoMo",
        "zalopay" => "ZaloPay QR",
        "domestic_card" => "Thẻ ATM nội địa",
        "international_card" => "Thẻ quốc tế",
        "vnpay" => "VNPay",
        "cash" => "Tại quầy",
        _ => "Thanh toán trực tuyến"
    };

    private static string NormalizePaymentLabel(string raw)
        => GetPaymentDisplayName(NormalizePaymentCode(raw));
}
