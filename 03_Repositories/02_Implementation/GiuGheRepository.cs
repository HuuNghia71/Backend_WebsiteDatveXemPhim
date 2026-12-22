using System.Data;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;

public class GiuGheRepository : IGiuGheRepository
{
    private const decimal DefaultVipSurcharge = 25000m;
    private const decimal DefaultDoiExtra = 10000m;
    private readonly WebsiteDatVeXemPhimContext _context;

    public GiuGheRepository(WebsiteDatVeXemPhimContext context)
    {
        _context = context;
    }

    public async Task<GiuGheResponseDto> HoldSeatsAsync(
        int suatChieuId,
        List<int> gheIds,
        int? taiKhoanId,
        int? existingDonHangId,
        int holdMinutes)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var now = DateTime.Now;

            // 1. Dọn sạch các ghế đã hết hạn giữ của suất chiếu này trước để không đụng UNIQUE (SuatChieuID, GheID)
            await CleanupExpiredHoldsInternalAsync(now, suatChieuId);

            // 2. Nếu chính khách này đang có phiên giữ ghế cũ (chưa thanh toán), nhả phiên cũ ra trước
            if (existingDonHangId.HasValue && existingDonHangId.Value > 0)
            {
                await ReleaseHoldInternalAsync(existingDonHangId.Value);
            }

            // 3. Tải thông tin suất chiếu + phòng chiếu + ghế + loại ghế
            var suatChieu = await _context.SuatChieus
                .AsSplitQuery()
                .Include(s => s.PhongChieu)
                    .ThenInclude(pc => pc.Ghes)
                        .ThenInclude(g => g.LoaiGhe)
                .FirstOrDefaultAsync(s => s.SuatChieuId == suatChieuId)
                ?? throw new KeyNotFoundException("Không tìm thấy suất chiếu.");

            if (!string.Equals(suatChieu.TrangThai, "Dang mo ban", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Suất chiếu này hiện không còn mở bán vé.");
            }

            var roomSeatMap = suatChieu.PhongChieu.Ghes.ToDictionary(g => g.GheId);
            var targetSeats = new List<Ghe>();

            foreach (var gheId in gheIds)
            {
                if (!roomSeatMap.TryGetValue(gheId, out var seat))
                {
                    throw new ArgumentException($"Ghế (ID: {gheId}) không thuộc phòng chiếu của suất chiếu này.");
                }

                if (!seat.TrangThai)
                {
                    throw new ArgumentException($"Vị trí {seat.TenGhe} là lối đi hoặc đang bảo trì, không thể chọn.");
                }

                targetSeats.Add(seat);
            }

            // 4. Kiểm tra ghế đã bán (bảng Ve)
            var bookedIds = await _context.Ves
                .Where(v =>
                    v.SuatChieuId == suatChieuId &&
                    gheIds.Contains(v.GheId) &&
                    v.TrangThai != "Da huy" &&
                    v.TrangThai != "Hoan tien")
                .Select(v => v.GheId)
                .ToListAsync();

            if (bookedIds.Count > 0)
            {
                var names = targetSeats
                    .Where(s => bookedIds.Contains(s.GheId))
                    .OrderBy(s => s.HangGhe).ThenBy(s => s.CotGhe)
                    .Select(s => s.TenGhe);
                throw new InvalidOperationException(
                    $"Ghế {string.Join(", ", names)} đã có người đặt. Vui lòng chọn ghế khác.");
            }

            // 5. Kiểm tra ghế đang được người khác tạm giữ còn hạn (bảng GiuGhe)
            var heldIds = await _context.GiuGhes
                .Where(h =>
                    h.SuatChieuId == suatChieuId &&
                    gheIds.Contains(h.GheId) &&
                    h.ThoiGianHetHan > now)
                .Select(h => h.GheId)
                .ToListAsync();

            if (heldIds.Count > 0)
            {
                var names = targetSeats
                    .Where(s => heldIds.Contains(s.GheId))
                    .OrderBy(s => s.HangGhe).ThenBy(s => s.CotGhe)
                    .Select(s => s.TenGhe);
                throw new InvalidOperationException(
                    $"Ghế {string.Join(", ", names)} đang được khách khác tạm giữ. Vui lòng chọn ghế khác.");
            }

            // 6. Tính tổng tiền vé chuẩn phía server theo loại ghế của suất chiếu
            var giaThuong = suatChieu.GiaVeCoBan;
            var giaVip = suatChieu.GiaVeVip ?? (giaThuong + DefaultVipSurcharge);
            var giaDoi = suatChieu.GiaVeDoi ?? (giaThuong * 2m + DefaultDoiExtra);

            decimal totalTicketAmount = 0m;
            foreach (var seat in targetSeats)
            {
                var lower = (seat.LoaiGhe?.TenLoaiGhe ?? "Thuong").ToLowerInvariant();
                if (lower.Contains("vip"))
                {
                    totalTicketAmount += giaVip;
                }
                else if (lower.Contains("doi") || lower.Contains("đôi") || lower.Contains("sweet"))
                {
                    totalTicketAmount += giaDoi;
                }
                else
                {
                    totalTicketAmount += giaThuong;
                }
            }

            // 7. Xác định KhachHangId (tài khoản đang đăng nhập hoặc hồ sơ Khách vãng lai)
            var khachHangId = await ResolveKhachHangIdAsync(taiKhoanId);

            // 8. Tạo DonHang tạm ở trạng thái "Cho thanh toan" + ghi GiuGhe (hạn 5 phút)
            var expiresAt = now.AddMinutes(holdMinutes);
            var maDonHang = GenerateOrderCode();

            var donHang = new DonHang
            {
                KhachHangId = khachHangId,
                MaDonHang = maDonHang,
                NgayDat = now,
                TongTienVe = totalTicketAmount,
                TongTienSanPham = 0m,
                TienGiam = 0m,
                TongThanhToan = totalTicketAmount,
                TrangThai = "Cho thanh toan"
            };

            _context.DonHangs.Add(donHang);
            await _context.SaveChangesAsync();

            var orderedSeats = targetSeats
                .OrderBy(s => s.HangGhe)
                .ThenBy(s => s.CotGhe)
                .ToList();

            foreach (var seat in orderedSeats)
            {
                _context.GiuGhes.Add(new GiuGhe
                {
                    SuatChieuId = suatChieuId,
                    GheId = seat.GheId,
                    DonHangId = donHang.DonHangId,
                    ThoiGianGiu = now,
                    ThoiGianHetHan = expiresAt
                });
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new GiuGheResponseDto
            {
                DonHangId = donHang.DonHangId,
                MaDonHang = donHang.MaDonHang,
                SuatChieuId = suatChieuId,
                GheIds = orderedSeats.Select(s => s.GheId).ToList(),
                TenGhes = orderedSeats.Select(s => s.TenGhe).ToList(),
                TongTienVe = totalTicketAmount,
                ThoiGianGiu = now,
                ThoiGianHetHan = expiresAt,
                SoGiayConLai = Math.Max(0, (int)Math.Ceiling((expiresAt - DateTime.Now).TotalSeconds)),
                TrangThai = donHang.TrangThai
            };
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            throw new InvalidOperationException(
                "Một hoặc nhiều ghế bạn chọn vừa có người khác giữ cùng lúc. Vui lòng chọn lại ghế trống.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<GiuGheStatusDto?> GetHoldStatusAsync(int donHangId)
    {
        var now = DateTime.Now;
        var donHang = await _context.DonHangs
            .AsSplitQuery()
            .Include(d => d.GiuGhes)
                .ThenInclude(g => g.Ghe)
            .Include(d => d.Ves)
            .Include(d => d.ChiTietDonHangs)
            .Include(d => d.ThanhToans)
            .FirstOrDefaultAsync(d => d.DonHangId == donHangId);

        if (donHang == null)
        {
            return null;
        }

        // Nếu đơn tạm chưa thanh toán mà các bản ghi giữ ghế đã hết hạn -> xóa sạch đơn tạm (không lưu trạng thái "Da huy")
        var activeHolds = donHang.GiuGhes
            .Where(h => h.ThoiGianHetHan > now)
            .OrderBy(h => h.Ghe.HangGhe)
            .ThenBy(h => h.Ghe.CotGhe)
            .ToList();

        if (string.Equals(donHang.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase) &&
            donHang.GiuGhes.Count > 0 &&
            activeHolds.Count == 0 &&
            donHang.Ves.Count == 0)
        {
            var expiredSuatChieuId = donHang.GiuGhes.FirstOrDefault()?.SuatChieuId ?? 0;
            var maDonHang = donHang.MaDonHang;
            var tongTienVe = donHang.TongTienVe;

            RemoveDraftOrderEntities(donHang);
            await _context.SaveChangesAsync();

            return new GiuGheStatusDto
            {
                DonHangId = donHangId,
                MaDonHang = maDonHang,
                SuatChieuId = expiredSuatChieuId,
                TrangThai = "Het han",
                ConHieuLuc = false,
                ThoiGianHetHan = null,
                SoGiayConLai = 0,
                GheIds = new List<int>(),
                TenGhes = new List<string>(),
                TongTienVe = tongTienVe
            };
        }

        var suatChieuId = activeHolds.FirstOrDefault()?.SuatChieuId
            ?? donHang.GiuGhes.FirstOrDefault()?.SuatChieuId
            ?? 0;
        var expiresAt = activeHolds.FirstOrDefault()?.ThoiGianHetHan;
        var remainingSeconds = expiresAt.HasValue
            ? Math.Max(0, (int)Math.Ceiling((expiresAt.Value - now).TotalSeconds))
            : 0;

        return new GiuGheStatusDto
        {
            DonHangId = donHang.DonHangId,
            MaDonHang = donHang.MaDonHang,
            SuatChieuId = suatChieuId,
            TrangThai = donHang.TrangThai,
            ConHieuLuc = string.Equals(donHang.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase)
                && activeHolds.Count > 0
                && remainingSeconds > 0,
            ThoiGianHetHan = expiresAt,
            SoGiayConLai = remainingSeconds,
            GheIds = activeHolds.Select(h => h.GheId).ToList(),
            TenGhes = activeHolds.Select(h => h.Ghe.TenGhe).ToList(),
            TongTienVe = donHang.TongTienVe
        };
    }

    public async Task<ReleaseGiuGheResponseDto> ReleaseHoldAsync(int donHangId)
    {
        var (releasedCount, suatChieuId) = await ReleaseHoldInternalAsync(donHangId);
        return new ReleaseGiuGheResponseDto
        {
            DonHangId = donHangId,
            SuatChieuId = suatChieuId,
            SoGheDaNha = releasedCount,
            Message = releasedCount > 0
                ? $"Đã nhả {releasedCount} ghế đang tạm giữ."
                : "Không còn ghế tạm giữ nào cần nhả cho phiên này."
        };
    }

    public async Task<CleanupExpiredHoldsResultDto> CleanupExpiredHoldsAsync(int? suatChieuId = null)
    {
        return await CleanupExpiredHoldsInternalAsync(DateTime.Now, suatChieuId);
    }

    // ==================== PRIVATE HELPERS ====================

    private async Task<(int ReleasedCount, int SuatChieuId)> ReleaseHoldInternalAsync(int donHangId)
    {
        var donHang = await _context.DonHangs
            .AsSplitQuery()
            .Include(d => d.GiuGhes)
            .Include(d => d.Ves)
            .Include(d => d.ChiTietDonHangs)
            .Include(d => d.ThanhToans)
            .FirstOrDefaultAsync(d => d.DonHangId == donHangId);

        if (donHang == null)
        {
            return (0, 0);
        }

        var count = donHang.GiuGhes.Count;
        var suatChieuId = donHang.GiuGhes.FirstOrDefault()?.SuatChieuId ?? 0;

        // Đơn tạm chưa thanh toán & chưa xuất vé: xóa sạch khỏi DB khi khách quay lại chọn ghế khác
        if (string.Equals(donHang.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase) &&
            donHang.Ves.Count == 0)
        {
            RemoveDraftOrderEntities(donHang);
            await _context.SaveChangesAsync();
            return (count, suatChieuId);
        }

        if (count > 0)
        {
            _context.GiuGhes.RemoveRange(donHang.GiuGhes);
            await _context.SaveChangesAsync();
        }

        return (count, suatChieuId);
    }

    private async Task<CleanupExpiredHoldsResultDto> CleanupExpiredHoldsInternalAsync(DateTime now, int? suatChieuId = null)
    {
        var query = _context.GiuGhes
            .AsSplitQuery()
            .Include(h => h.DonHang)
                .ThenInclude(d => d.Ves)
            .Include(h => h.DonHang)
                .ThenInclude(d => d.ChiTietDonHangs)
            .Include(h => h.DonHang)
                .ThenInclude(d => d.ThanhToans)
            .Include(h => h.DonHang)
                .ThenInclude(d => d.GiuGhes)
            .Where(h => h.ThoiGianHetHan <= now);

        if (suatChieuId.HasValue)
        {
            query = query.Where(h => h.SuatChieuId == suatChieuId.Value);
        }

        var expiredHolds = await query.ToListAsync();
        if (expiredHolds.Count == 0)
        {
            return new CleanupExpiredHoldsResultDto();
        }

        var affectedShowtimeIds = expiredHolds
            .Select(h => h.SuatChieuId)
            .Distinct()
            .ToList();

        var distinctOrders = expiredHolds
            .Select(h => h.DonHang)
            .DistinctBy(d => d.DonHangId)
            .ToList();

        var removedDraftOrderIds = new HashSet<int>();
        foreach (var order in distinctOrders)
        {
            var stillHasActiveHold = order.GiuGhes.Any(g => g.ThoiGianHetHan > now);
            if (!stillHasActiveHold &&
                string.Equals(order.TrangThai, "Cho thanh toan", StringComparison.OrdinalIgnoreCase) &&
                order.Ves.Count == 0)
            {
                RemoveDraftOrderEntities(order);
                removedDraftOrderIds.Add(order.DonHangId);
            }
        }

        var remainingExpiredHolds = expiredHolds
            .Where(h => !removedDraftOrderIds.Contains(h.DonHangId))
            .ToList();

        if (remainingExpiredHolds.Count > 0)
        {
            _context.GiuGhes.RemoveRange(remainingExpiredHolds);
        }

        await _context.SaveChangesAsync();
        return new CleanupExpiredHoldsResultDto
        {
            SoGheDaDonDep = expiredHolds.Count,
            AffectedSuatChieuIds = affectedShowtimeIds
        };
    }

    private void RemoveDraftOrderEntities(DonHang donHang)
    {
        if (donHang.GiuGhes.Count > 0)
        {
            _context.GiuGhes.RemoveRange(donHang.GiuGhes);
        }
        if (donHang.ChiTietDonHangs.Count > 0)
        {
            _context.ChiTietDonHangs.RemoveRange(donHang.ChiTietDonHangs);
        }
        if (donHang.ThanhToans.Count > 0)
        {
            _context.ThanhToans.RemoveRange(donHang.ThanhToans);
        }
        _context.DonHangs.Remove(donHang);
    }

    private async Task<int> ResolveKhachHangIdAsync(int? taiKhoanId)
    {
        if (taiKhoanId.HasValue && taiKhoanId.Value > 0)
        {
            var kh = await _context.KhachHangs
                .FirstOrDefaultAsync(k => k.TaiKhoanId == taiKhoanId.Value);
            if (kh != null)
            {
                return kh.KhachHangId;
            }
        }

        var guestAccount = await _context.TaiKhoans
            .Include(t => t.KhachHang)
            .FirstOrDefaultAsync(t => t.TenDangNhap == "khachvanglai");

        if (guestAccount?.KhachHang != null)
        {
            return guestAccount.KhachHang.KhachHangId;
        }

        if (guestAccount == null)
        {
            var customerRole = await _context.VaiTros
                .FirstOrDefaultAsync(v => v.TenVaiTro == "Customer");
            if (customerRole == null)
            {
                customerRole = new VaiTro { TenVaiTro = "Customer" };
                _context.VaiTros.Add(customerRole);
                await _context.SaveChangesAsync();
            }

            var hasher = new PasswordHasher<TaiKhoan>();
            guestAccount = new TaiKhoan
            {
                VaiTroId = customerRole.VaiTroId,
                TenDangNhap = "khachvanglai",
                Email = "guest@auracinema.local",
                TrangThai = true,
                NgayTao = DateTime.Now
            };
            guestAccount.MatKhauHash = hasher.HashPassword(guestAccount, Guid.NewGuid().ToString("N"));
            _context.TaiKhoans.Add(guestAccount);
            await _context.SaveChangesAsync();
        }

        var guestProfile = new KhachHang
        {
            TaiKhoanId = guestAccount.TaiKhoanId,
            HoTen = "Khách vãng lai"
        };
        _context.KhachHangs.Add(guestProfile);
        await _context.SaveChangesAsync();
        return guestProfile.KhachHangId;
    }

    private static string GenerateOrderCode()
    {
        var stamp = DateTime.Now.ToString("yyMMddHHmmss");
        var rand = Random.Shared.Next(1000, 9999);
        return $"AURA-{stamp}-{rand}";
    }
}
