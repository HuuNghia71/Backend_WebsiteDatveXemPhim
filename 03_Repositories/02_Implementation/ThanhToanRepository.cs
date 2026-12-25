using System.Data;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class ThanhToanRepository : IThanhToanRepository
{
    private const decimal DefaultVipSurcharge = 25000m;
    private const decimal DefaultDoiExtra = 10000m;
    private readonly WebsiteDatVeXemPhimContext _context;

    public ThanhToanRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<PreparedPaymentRecord> PreparePendingPaymentAsync(
        InitPaymentRequestDto request,
        bool isAuthenticatedCustomer = false)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var now = DateTime.Now;

            var donHang = await _context.DonHangs
                .AsSplitQuery()
                .Include(d => d.GiuGhes)
                    .ThenInclude(g => g.SuatChieu)
                        .ThenInclude(sc => sc.Phim)
                .Include(d => d.GiuGhes)
                    .ThenInclude(g => g.Ghe)
                        .ThenInclude(gh => gh.LoaiGhe)
                .Include(d => d.ChiTietDonHangs)
                .Include(d => d.ThanhToans)
                .Include(d => d.Ves)
                .FirstOrDefaultAsync(d => d.DonHangId == request.DonHangId)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn giữ ghế.");

            if (string.Equals(donHang.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Đơn hàng này đã được thanh toán trước đó.");
            }

            if (!string.Equals(donHang.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Phiên giữ ghế đã hết hiệu lực. Vui lòng chọn lại ghế.");
            }

            var activeHolds = donHang.GiuGhes.Where(h => h.ThoiGianHetHan > now).ToList();
            if (activeHolds.Count == 0)
            {
                if (donHang.Ves.Count == 0)
                {
                    if (donHang.GiuGhes.Count > 0) _context.GiuGhes.RemoveRange(donHang.GiuGhes);
                    if (donHang.ChiTietDonHangs.Count > 0) _context.ChiTietDonHangs.RemoveRange(donHang.ChiTietDonHangs);
                    if (donHang.ThanhToans.Count > 0) _context.ThanhToans.RemoveRange(donHang.ThanhToans);
                    _context.DonHangs.Remove(donHang);
                }
                else
                {
                    if (donHang.GiuGhes.Count > 0) _context.GiuGhes.RemoveRange(donHang.GiuGhes);
                }
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                throw new InvalidOperationException("Phiên giữ ghế đã hết hạn (5 phút). Vui lòng quay lại chọn ghế mới.");
            }

            // 1. Cập nhật thông tin người nhận vé lên DonHang
            donHang.HoTenNguoiNhan = request.HoTenNguoiNhan.Trim();
            donHang.SoDienThoaiNguoiNhan = request.SoDienThoaiNguoiNhan.Trim();
            donHang.EmailNguoiNhan = request.EmailNguoiNhan.Trim();

            // 2. Tính lại tổng tiền vé từ DB (chống sửa giá phía client)
            var suatChieu = activeHolds[0].SuatChieu;
            var giaThuong = suatChieu.GiaVeCoBan;
            var giaVip = suatChieu.GiaVeVip ?? (giaThuong + DefaultVipSurcharge);
            var giaDoi = suatChieu.GiaVeDoi ?? (giaThuong * 2m + DefaultDoiExtra);

            decimal totalTickets = 0m;
            foreach (var hold in activeHolds)
            {
                totalTickets += ResolveSeatPrice(hold.Ghe.LoaiGhe?.TenLoaiGhe, giaThuong, giaVip, giaDoi);
            }

            // 3. Làm mới danh sách bắp nước / combo (ChiTietDonHang) và tính tiền sản phẩm chuẩn từ DB
            if (donHang.ChiTietDonHangs.Count > 0)
            {
                _context.ChiTietDonHangs.RemoveRange(donHang.ChiTietDonHangs);
            }

            decimal totalConcessions = 0m;
            var requestedItems = (request.Concessions ?? new List<CheckoutConcessionItemDto>())
                .Where(c => c.Id > 0 && c.SoLuong > 0)
                .ToList();

            var comboIds = requestedItems
                .Where(c => string.Equals(c.Kind, "combo", StringComparison.OrdinalIgnoreCase))
                .Select(c => c.Id)
                .Distinct()
                .ToList();

            var productIds = requestedItems
                .Where(c => string.Equals(c.Kind, "product", StringComparison.OrdinalIgnoreCase))
                .Select(c => c.Id)
                .Distinct()
                .ToList();

            var combosById = comboIds.Count > 0
                ? await _context.Combos
                    .Where(c => comboIds.Contains(c.ComboId) && c.TrangThai)
                    .ToDictionaryAsync(c => c.ComboId)
                : new Dictionary<int, Combo>();

            var productsById = productIds.Count > 0
                ? await _context.SanPhams
                    .Where(p => productIds.Contains(p.SanPhamId) && p.TrangThai)
                    .ToDictionaryAsync(p => p.SanPhamId)
                : new Dictionary<int, SanPham>();

            foreach (var item in requestedItems)
            {
                if (string.Equals(item.Kind, "combo", StringComparison.OrdinalIgnoreCase))
                {
                    if (!combosById.TryGetValue(item.Id, out var combo)) continue;
                    var lineTotal = combo.GiaCombo * item.SoLuong;
                    totalConcessions += lineTotal;
                    _context.ChiTietDonHangs.Add(new ChiTietDonHang
                    {
                        DonHangId = donHang.DonHangId,
                        ComboId = combo.ComboId,
                        SoLuong = item.SoLuong,
                        DonGia = combo.GiaCombo,
                        ThanhTien = lineTotal
                    });
                }
                else if (string.Equals(item.Kind, "product", StringComparison.OrdinalIgnoreCase))
                {
                    if (!productsById.TryGetValue(item.Id, out var product)) continue;
                    var lineTotal = product.DonGia * item.SoLuong;
                    totalConcessions += lineTotal;
                    _context.ChiTietDonHangs.Add(new ChiTietDonHang
                    {
                        DonHangId = donHang.DonHangId,
                        SanPhamId = product.SanPhamId,
                        SoLuong = item.SoLuong,
                        DonGia = product.DonGia,
                        ThanhTien = lineTotal
                    });
                }
            }

            donHang.TongTienVe = totalTickets;
            donHang.TongTienSanPham = totalConcessions;

            // 3b. Kiểm tra & áp dụng Mã khuyến mãi chuẩn từ DB (chống sửa giá phía client)
            var subtotalBeforeDiscount = totalTickets + totalConcessions;
            decimal discountAmount = 0m;
            int? appliedPromoId = null;
            string? appliedPromoCode = null;

            var promoCodeRaw = (request.MaKhuyenMai ?? string.Empty).Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(promoCodeRaw))
            {
                var promo = await _context.KhuyenMais
                    .FirstOrDefaultAsync(km => km.MaKhuyenMai.ToUpper() == promoCodeRaw)
                    ?? throw new InvalidOperationException($"Mã giảm giá '{promoCodeRaw}' không tồn tại.");

                if (!promo.TrangThai)
                    throw new InvalidOperationException($"Mã '{promo.MaKhuyenMai}' hiện đang tạm ngưng.");
                if (now < promo.NgayBatDau)
                    throw new InvalidOperationException($"Mã '{promo.MaKhuyenMai}' chưa đến ngày bắt đầu ({promo.NgayBatDau:dd/MM/yyyy}).");
                if (now > promo.NgayKetThuc)
                    throw new InvalidOperationException($"Mã '{promo.MaKhuyenMai}' đã hết hạn sử dụng.");
                if (promo.SoLuong.HasValue && promo.SoLuong.Value <= 0)
                    throw new InvalidOperationException($"Mã '{promo.MaKhuyenMai}' đã hết lượt sử dụng.");
                if (promo.ChiDanhChoThanhVien && !isAuthenticatedCustomer)
                    throw new InvalidOperationException($"Mã '{promo.MaKhuyenMai}' chỉ dành riêng cho thành viên đã đăng nhập.");

                var today = DateOnly.FromDateTime(now);
                if (promo.NgayApDungDacBiet.HasValue && promo.NgayApDungDacBiet.Value != today)
                    throw new InvalidOperationException($"Mã '{promo.MaKhuyenMai}' chỉ áp dụng đúng ngày {promo.NgayApDungDacBiet.Value:dd/MM/yyyy}.");

                if (!string.IsNullOrWhiteSpace(promo.ThuApDung))
                {
                    var allowed = promo.ThuApDung
                        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Select(s => int.TryParse(s, out var d) ? d : -1)
                        .Where(d => d >= 0 && d <= 6)
                        .ToHashSet();
                    if (allowed.Count > 0 && !allowed.Contains((int)now.DayOfWeek))
                    {
                        throw new InvalidOperationException($"Mã '{promo.MaKhuyenMai}' không áp dụng vào ngày hôm nay.");
                    }
                }

                if (subtotalBeforeDiscount < promo.DonHangToiThieu)
                {
                    throw new InvalidOperationException(
                        $"Mã '{promo.MaKhuyenMai}' yêu cầu đơn tối thiểu {promo.DonHangToiThieu:N0}đ.");
                }

                var isPercent = string.Equals(promo.LoaiGiamGia, "PERCENT", StringComparison.OrdinalIgnoreCase) ||
                                promo.LoaiGiamGia.Contains("phan", StringComparison.OrdinalIgnoreCase) ||
                                promo.LoaiGiamGia.Contains("%", StringComparison.OrdinalIgnoreCase);

                if (isPercent)
                {
                    discountAmount = Math.Round(
                        subtotalBeforeDiscount * Math.Min(promo.GiaTriGiam, 100m) / 100m,
                        0,
                        MidpointRounding.AwayFromZero);
                    if (promo.GiamToiDa.HasValue && promo.GiamToiDa.Value > 0 && discountAmount > promo.GiamToiDa.Value)
                    {
                        discountAmount = promo.GiamToiDa.Value;
                    }
                }
                else
                {
                    discountAmount = promo.GiaTriGiam;
                }

                discountAmount = Math.Min(discountAmount, subtotalBeforeDiscount);
                appliedPromoId = promo.KhuyenMaiId;
                appliedPromoCode = promo.MaKhuyenMai;
            }

            donHang.KhuyenMaiId = appliedPromoId;
            donHang.TienGiam = discountAmount;
            donHang.TongThanhToan = Math.Max(0m, subtotalBeforeDiscount - discountAmount);

            // 4. Tạo bản ghi ThanhToan trạng thái "Cho thanh toan" với MaGiaoDich duy nhất
            var normalizedMethod = NormalizePaymentMethodLabel(request.PhuongThuc);
            var maGiaoDich = GenerateTransactionCode(request.PhuongThuc, donHang.DonHangId);

            _context.ThanhToans.Add(new ThanhToan
            {
                DonHangId = donHang.DonHangId,
                MaGiaoDich = maGiaoDich,
                PhuongThuc = normalizedMethod,
                SoTien = donHang.TongThanhToan,
                NgayThanhToan = null,
                TrangThai = "Cho thanh toan"
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var expiresAt = activeHolds.Min(h => h.ThoiGianHetHan);
            var remainingSeconds = Math.Max(0, (int)Math.Ceiling((expiresAt - DateTime.Now).TotalSeconds));

            return new PreparedPaymentRecord
            {
                DonHangId = donHang.DonHangId,
                MaDonHang = donHang.MaDonHang,
                MaGiaoDich = maGiaoDich,
                PhuongThuc = normalizedMethod,
                TongTienVe = donHang.TongTienVe,
                TongTienSanPham = donHang.TongTienSanPham,
                TienGiam = donHang.TienGiam,
                MaKhuyenMai = appliedPromoCode,
                TongThanhToan = donHang.TongThanhToan,
                SoGiayConLai = remainingSeconds,
                TenPhim = suatChieu.Phim?.TenPhim ?? "Vé xem phim Aura Cinema"
            };
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<(BookingReceiptDto Receipt, int SuatChieuId)> FinalizePaymentSuccessAsync(
        int donHangId,
        string maGiaoDich,
        string? externalTransactionId = null)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var now = DateTime.Now;

            var donHang = await _context.DonHangs
                .AsSplitQuery()
                .Include(d => d.GiuGhes)
                    .ThenInclude(g => g.SuatChieu)
                        .ThenInclude(sc => sc.Phim)
                .Include(d => d.GiuGhes)
                    .ThenInclude(g => g.SuatChieu)
                        .ThenInclude(sc => sc.PhongChieu)
                .Include(d => d.GiuGhes)
                    .ThenInclude(g => g.Ghe)
                        .ThenInclude(gh => gh.LoaiGhe)
                .Include(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
                        .ThenInclude(sc => sc.Phim)
                .Include(d => d.Ves)
                    .ThenInclude(v => v.SuatChieu)
                        .ThenInclude(sc => sc.PhongChieu)
                .Include(d => d.Ves)
                    .ThenInclude(v => v.Ghe)
                        .ThenInclude(gh => gh.LoaiGhe)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.Combo)
                        .ThenInclude(c => c!.ChiTietCombos)
                            .ThenInclude(ctc => ctc.SanPham)
                .Include(d => d.ThanhToans)
                .Include(d => d.KhuyenMai)
                .FirstOrDefaultAsync(d => d.DonHangId == donHangId)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn hàng.");

            // Idempotent: nếu đơn đã được chốt thành công trước đó (VD: IPN + Redirect cùng gọi hoặc reload F5)
            if (string.Equals(donHang.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase) &&
                donHang.Ves.Count > 0)
            {
                await transaction.CommitAsync();
                var existingReceipt = MapToReceipt(donHang);
                return (existingReceipt, existingReceipt.SuatChieuId);
            }

            if (!string.Equals(donHang.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Đơn hàng đã hết hạn hoặc bị hủy trước đó.");
            }

            var activeHolds = donHang.GiuGhes
                .Where(h => h.ThoiGianHetHan > now)
                .OrderBy(h => h.Ghe.HangGhe)
                .ThenBy(h => h.Ghe.CotGhe)
                .ToList();

            if (activeHolds.Count == 0)
            {
                if (donHang.Ves.Count == 0)
                {
                    if (donHang.GiuGhes.Count > 0) _context.GiuGhes.RemoveRange(donHang.GiuGhes);
                    if (donHang.ChiTietDonHangs.Count > 0) _context.ChiTietDonHangs.RemoveRange(donHang.ChiTietDonHangs);
                    if (donHang.ThanhToans.Count > 0) _context.ThanhToans.RemoveRange(donHang.ThanhToans);
                    _context.DonHangs.Remove(donHang);
                }
                else if (donHang.GiuGhes.Count > 0)
                {
                    _context.GiuGhes.RemoveRange(donHang.GiuGhes);
                }
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                throw new InvalidOperationException(
                    "Phiên giữ ghế đã hết hạn (5 phút) trước khi hoàn tất giao dịch. Vui lòng đặt lại ghế.");
            }

            var suatChieu = activeHolds[0].SuatChieu;
            var suatChieuId = suatChieu.SuatChieuId;
            var heldSeatIds = activeHolds.Select(h => h.GheId).ToList();

            // Kiểm tra chắc chắn không có ghế nào đã có vé hoạt động
            var alreadyBooked = await _context.Ves
                .Where(v =>
                    v.SuatChieuId == suatChieuId &&
                    heldSeatIds.Contains(v.GheId) &&
                    v.TrangThai != "Da huy" &&
                    v.TrangThai != "Hoan tien")
                .Select(v => v.GheId)
                .ToListAsync();

            if (alreadyBooked.Count > 0)
            {
                throw new InvalidOperationException("Một số ghế đã có người khác thanh toán trước.");
            }

            // Dọn các dòng Ve đã hủy/hoàn tiền cũ cho đúng (SuatChieuId, GheId) này (nếu có) để không đụng UQ_Ve_Suat_Ghe
            var staleCancelledTickets = await _context.Ves
                .Where(v =>
                    v.SuatChieuId == suatChieuId &&
                    heldSeatIds.Contains(v.GheId) &&
                    (v.TrangThai == "Da huy" || v.TrangThai == "Hoan tien"))
                .ToListAsync();

            if (staleCancelledTickets.Count > 0)
            {
                _context.Ves.RemoveRange(staleCancelledTickets);
                await _context.SaveChangesAsync();
            }

            // 1. Tạo từng Ve thật cho mỗi ghế
            var giaThuong = suatChieu.GiaVeCoBan;
            var giaVip = suatChieu.GiaVeVip ?? (giaThuong + DefaultVipSurcharge);
            var giaDoi = suatChieu.GiaVeDoi ?? (giaThuong * 2m + DefaultDoiExtra);

            foreach (var hold in activeHolds)
            {
                var seatPrice = ResolveSeatPrice(hold.Ghe.LoaiGhe?.TenLoaiGhe, giaThuong, giaVip, giaDoi);
                var randCode = Random.Shared.Next(1000, 9999);
                var maVe = $"VE{now:yyMMdd}-{hold.Ghe.TenGhe}-{donHang.DonHangId}-{randCode}";
                var maQr = $"AURA|{donHang.MaDonHang}|{maVe}|SC{suatChieuId}|{hold.Ghe.TenGhe}";

                var ve = new Ve
                {
                    DonHangId = donHang.DonHangId,
                    SuatChieuId = suatChieuId,
                    GheId = hold.GheId,
                    MaVe = maVe,
                    MaQr = maQr,
                    GiaVe = seatPrice,
                    NgayTao = now,
                    TrangThai = "Con hieu luc",
                    Ghe = hold.Ghe,
                    SuatChieu = suatChieu
                };

                donHang.Ves.Add(ve);
                _context.Ves.Add(ve);
            }

            // 2. Trừ tồn kho SanPham (cả sản phẩm lẻ & thành phần trong combo) an toàn >= 0
            foreach (var ct in donHang.ChiTietDonHangs)
            {
                if (ct.SanPham != null)
                {
                    ct.SanPham.SoLuongTon = Math.Max(0, ct.SanPham.SoLuongTon - ct.SoLuong);
                }
                else if (ct.Combo != null && ct.Combo.ChiTietCombos.Count > 0)
                {
                    foreach (var comp in ct.Combo.ChiTietCombos)
                    {
                        if (comp.SanPham != null)
                        {
                            var deduct = comp.SoLuong * ct.SoLuong;
                            comp.SanPham.SoLuongTon = Math.Max(0, comp.SanPham.SoLuongTon - deduct);
                        }
                    }
                }
            }

            // 2b. Trừ 1 lượt sử dụng mã khuyến mãi (nếu có giới hạn số lượng)
            if (donHang.KhuyenMai != null && donHang.KhuyenMai.SoLuong.HasValue)
            {
                donHang.KhuyenMai.SoLuong = Math.Max(0, donHang.KhuyenMai.SoLuong.Value - 1);
            }

            // 3. Xóa các bản ghi GiuGhe (vì đã chuyển thành Ve thật)
            _context.GiuGhes.RemoveRange(donHang.GiuGhes);

            // 4. Cập nhật DonHang + ThanhToan sang "Da thanh toan" / "Thanh cong"
            donHang.TrangThai = "Da thanh toan";

            var payment = donHang.ThanhToans
                .OrderByDescending(t => t.ThanhToanId)
                .FirstOrDefault(t => string.Equals(t.MaGiaoDich, maGiaoDich, StringComparison.OrdinalIgnoreCase))
                ?? donHang.ThanhToans.OrderByDescending(t => t.ThanhToanId).FirstOrDefault();

            if (payment != null)
            {
                payment.TrangThai = "Thanh cong";
                payment.NgayThanhToan = now;
                if (!string.IsNullOrWhiteSpace(externalTransactionId))
                {
                    var extCode = externalTransactionId.Trim();
                    var existsOther = await _context.ThanhToans
                        .AnyAsync(t => t.ThanhToanId != payment.ThanhToanId && t.MaGiaoDich == extCode);
                    if (!existsOther)
                    {
                        payment.MaGiaoDich = extCode;
                    }
                }
            }
            else
            {
                _context.ThanhToans.Add(new ThanhToan
                {
                    DonHangId = donHang.DonHangId,
                    MaGiaoDich = !string.IsNullOrWhiteSpace(externalTransactionId)
                        ? externalTransactionId.Trim()
                        : maGiaoDich,
                    PhuongThuc = "MoMo",
                    SoTien = donHang.TongThanhToan,
                    NgayThanhToan = now,
                    TrangThai = "Thanh cong"
                });
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var receipt = MapToReceipt(donHang);
            return (receipt, suatChieuId);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<(int? DonHangId, int? SuatChieuId, int? PhimId, string? MaDonHang)> MarkPaymentFailedAsync(
        int donHangId,
        string maGiaoDich)
    {
        var donHang = await _context.DonHangs
            .Include(d => d.ThanhToans)
            .Include(d => d.GiuGhes)
                .ThenInclude(g => g.SuatChieu)
            .FirstOrDefaultAsync(d => d.DonHangId == donHangId);

        if (donHang == null)
        {
            return (null, null, null, null);
        }

        var payment = donHang.ThanhToans
            .OrderByDescending(t => t.ThanhToanId)
            .FirstOrDefault(t => string.Equals(t.MaGiaoDich, maGiaoDich, StringComparison.OrdinalIgnoreCase))
            ?? donHang.ThanhToans.OrderByDescending(t => t.ThanhToanId).FirstOrDefault();

        if (payment != null && string.Equals(payment.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase))
        {
            payment.TrangThai = "That bai";
            payment.NgayThanhToan = DateTime.Now;
            await _context.SaveChangesAsync();
        }

        var firstHold = donHang.GiuGhes.FirstOrDefault();
        return (
            donHang.DonHangId,
            firstHold?.SuatChieuId,
            firstHold?.SuatChieu?.PhimId,
            donHang.MaDonHang
        );
    }

    public async Task<int?> ResolveDonHangIdByTransactionAsync(string? maGiaoDich, string? maDonHang)
    {
        if (!string.IsNullOrWhiteSpace(maGiaoDich))
        {
            var foundByTx = await _context.ThanhToans
                .Where(t => t.MaGiaoDich == maGiaoDich)
                .Select(t => (int?)t.DonHangId)
                .FirstOrDefaultAsync();
            if (foundByTx.HasValue) return foundByTx.Value;
        }

        if (!string.IsNullOrWhiteSpace(maDonHang))
        {
            var foundByOrder = await _context.DonHangs
                .Where(d => d.MaDonHang == maDonHang)
                .Select(d => (int?)d.DonHangId)
                .FirstOrDefaultAsync();
            if (foundByOrder.HasValue) return foundByOrder.Value;
        }

        return null;
    }

    public async Task<BookingReceiptDto?> GetReceiptByMaDonHangAsync(string maDonHang)
    {
        var clean = (maDonHang ?? string.Empty).Trim().TrimStart('#');
        if (string.IsNullOrWhiteSpace(clean)) return null;

        var donHang = await LoadFullDonHangQuery()
            .FirstOrDefaultAsync(d => d.MaDonHang == clean);

        return donHang == null ? null : MapToReceipt(donHang);
    }

    public async Task<BookingReceiptDto?> GetReceiptByDonHangIdAsync(int donHangId)
    {
        var donHang = await LoadFullDonHangQuery()
            .FirstOrDefaultAsync(d => d.DonHangId == donHangId);

        return donHang == null ? null : MapToReceipt(donHang);
    }

    // ==================== PRIVATE HELPERS ====================

    private IQueryable<DonHang> LoadFullDonHangQuery()
    {
        return _context.DonHangs
            .AsNoTracking()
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
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.SanPham)
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.Combo)
            .Include(d => d.ThanhToans);
    }

    private static BookingReceiptDto MapToReceipt(DonHang donHang)
    {
        var firstTicket = donHang.Ves.FirstOrDefault();
        var suatChieu = firstTicket?.SuatChieu;

        var latestPayment = donHang.ThanhToans
            .OrderByDescending(t => string.Equals(t.TrangThai, "Thanh cong", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(t => t.ThanhToanId)
            .FirstOrDefault();

        var orderedTickets = donHang.Ves
            .OrderBy(v => v.Ghe?.HangGhe)
            .ThenBy(v => v.Ghe?.CotGhe)
            .Select(v => new TicketOutputDto
            {
                VeId = v.VeId,
                MaVe = v.MaVe,
                MaQr = v.MaQr,
                TenGhe = v.Ghe?.TenGhe ?? "",
                TenLoaiGhe = v.Ghe?.LoaiGhe?.TenLoaiGhe ?? "Thuong",
                GiaVe = v.GiaVe
            })
            .ToList();

        var concessions = donHang.ChiTietDonHangs
            .Select(ct => new OrderConcessionOutputDto
            {
                TenMon = ct.Combo?.TenCombo ?? ct.SanPham?.TenSanPham ?? "Bắp nước",
                Loai = ct.ComboId.HasValue ? "Combo" : "SanPham",
                SoLuong = ct.SoLuong,
                DonGia = ct.DonGia,
                ThanhTien = ct.ThanhTien
            })
            .ToList();

        return new BookingReceiptDto
        {
            DonHangId = donHang.DonHangId,
            MaDonHang = donHang.MaDonHang,
            TrangThai = donHang.TrangThai,
            NgayDat = donHang.NgayDat,
            NgayThanhToan = latestPayment?.NgayThanhToan,
            HoTenNguoiNhan = donHang.HoTenNguoiNhan ?? "",
            SoDienThoaiNguoiNhan = donHang.SoDienThoaiNguoiNhan ?? "",
            EmailNguoiNhan = donHang.EmailNguoiNhan ?? "",
            PhuongThuc = latestPayment?.PhuongThuc ?? "MoMo",
            MaGiaoDich = latestPayment?.MaGiaoDich ?? "",
            TrangThaiThanhToan = latestPayment?.TrangThai ?? "Thanh cong",
            SuatChieuId = suatChieu?.SuatChieuId ?? 0,
            PhimId = suatChieu?.PhimId ?? 0,
            TenPhim = suatChieu?.Phim?.TenPhim ?? "",
            Poster = suatChieu?.Phim?.Poster,
            TenPhong = suatChieu?.PhongChieu?.TenPhong ?? "",
            ThoiGianBatDau = suatChieu?.ThoiGianBatDau ?? donHang.NgayDat,
            TongTienVe = donHang.TongTienVe,
            TongTienSanPham = donHang.TongTienSanPham,
            TienGiam = donHang.TienGiam,
            TongThanhToan = donHang.TongThanhToan,
            Ves = orderedTickets,
            Concessions = concessions
        };
    }

    private static decimal ResolveSeatPrice(string? tenLoaiGhe, decimal thuong, decimal vip, decimal doi)
    {
        var lower = (tenLoaiGhe ?? "Thuong").ToLowerInvariant();
        if (lower.Contains("vip")) return vip;
        if (lower.Contains("doi") || lower.Contains("đôi") || lower.Contains("sweet")) return doi;
        return thuong;
    }

    private static string NormalizePaymentMethodLabel(string? raw)
    {
        var code = (raw ?? "momo").Trim().ToLowerInvariant();
        return code switch
        {
            "momo" => "Ví MoMo",
            "zalopay" => "ZaloPay",
            "atm" => "Thẻ nội địa (ATM/Napas)",
            "card" => "Thẻ quốc tế (Visa/Mastercard)",
            _ => "Ví MoMo"
        };
    }

    private static string GenerateTransactionCode(string? methodCode, int donHangId)
    {
        var prefix = (methodCode ?? "PAY").Trim().ToUpperInvariant();
        if (prefix.Length > 8) prefix = prefix[..8];
        return $"{prefix}{donHangId}-{DateTime.Now:yyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}";
    }
}
