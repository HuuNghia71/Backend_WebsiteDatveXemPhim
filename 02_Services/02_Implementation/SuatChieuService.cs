using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class SuatChieuService : ISuatChieuService
{
    private const int CleanupBufferMinutes = 15;
    private const decimal DefaultVipSurcharge = 25000m;
    private const decimal DefaultDoiExtra = 10000m;
    private readonly ISuatChieuRepository _suatChieuRepository;

    public SuatChieuService(ISuatChieuRepository suatChieuRepository)
    {
        _suatChieuRepository = suatChieuRepository;
    }

    public async Task<List<SuatChieuDetailDto>> GetAllAsync(
        string? search = null,
        DateOnly? ngay = null,
        int? phongChieuId = null,
        int? phimId = null,
        string? trangThai = null)
    {
        var normalizedStatus = string.IsNullOrWhiteSpace(trangThai)
            ? null
            : NormalizeTrangThai(trangThai);

        var items = await _suatChieuRepository.GetAllWithDetailsAsync(
            search,
            ngay,
            phongChieuId,
            phimId,
            normalizedStatus);

        var now = DateTime.Now;
        return items.Select(s => MapToDto(s, now)).ToList();
    }

    public async Task<SuatChieuDetailDto?> GetByIdAsync(int id)
    {
        var item = await _suatChieuRepository.GetByIdWithDetailsAsync(id);
        if (item == null)
        {
            return null;
        }

        return MapToDto(item, DateTime.Now);
    }

    public async Task<SuatChieuSeatMapDto?> GetSeatMapAsync(int id)
    {
        var item = await _suatChieuRepository.GetByIdWithSeatMapAsync(id);
        if (item == null)
        {
            return null;
        }

        var now = DateTime.Now;
        var detail = MapToDto(item, now);

        var bookedSeatIds = item.Ves
            .Where(v =>
                !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase))
            .Select(v => v.GheId)
            .ToHashSet();

        var heldSeatIds = item.GiuGhes
            .Where(h => h.ThoiGianHetHan > now)
            .Select(h => h.GheId)
            .ToHashSet();

        var seats = item.PhongChieu.Ghes
            .OrderBy(g => g.HangGhe)
            .ThenBy(g => g.CotGhe)
            .Select(g =>
            {
                var typeName = g.LoaiGhe?.TenLoaiGhe ?? "Thuong";
                var lower = typeName.ToLowerInvariant();
                decimal price = lower.Contains("vip")
                    ? detail.GiaVeVip
                    : (lower.Contains("doi") || lower.Contains("đôi") || lower.Contains("sweet"))
                        ? detail.GiaVeDoi
                        : detail.GiaVeThuong;

                string bookingStatus = bookedSeatIds.Contains(g.GheId)
                    ? "da-dat"
                    : heldSeatIds.Contains(g.GheId)
                        ? "tam-giu"
                        : "trong";

                return new SuatChieuSeatItemDto
                {
                    GheId = g.GheId,
                    TenGhe = g.TenGhe,
                    HangGhe = g.HangGhe,
                    CotGhe = g.CotGhe,
                    LoaiGheId = g.LoaiGheId,
                    TenLoaiGhe = typeName,
                    TrangThai = g.TrangThai,
                    TrangThaiDat = bookingStatus,
                    GiaVe = price
                };
            })
            .ToList();

        return new SuatChieuSeatMapDto
        {
            SuatChieu = detail,
            SoHang = item.PhongChieu.SoHang,
            SoCot = item.PhongChieu.SoCot,
            Ghes = seats
        };
    }

    public async Task<CheckSuatChieuConflictResponseDto> CheckConflictAsync(
        CheckSuatChieuConflictRequestDto request)
    {
        var phim = await _suatChieuRepository.GetPhimByIdAsync(request.PhimId)
            ?? throw new KeyNotFoundException("Không tìm thấy phim đã chọn.");

        var phong = await _suatChieuRepository.GetPhongChieuByIdAsync(request.PhongChieuId)
            ?? throw new KeyNotFoundException("Không tìm thấy phòng chiếu đã chọn.");

        var endTime = request.ThoiGianBatDau.AddMinutes(phim.ThoiLuong);
        var endWithBuffer = endTime.AddMinutes(CleanupBufferMinutes);

        if (!request.ExcludeSuatChieuId.HasValue && request.ThoiGianBatDau < DateTime.Now)
        {
            return new CheckSuatChieuConflictResponseDto
            {
                HasConflict = true,
                Message = "Không thể tạo suất chiếu có thời gian bắt đầu trong quá khứ.",
                ThoiGianKetThuc = endTime,
                ThoiGianKetThucDonPhong = endWithBuffer
            };
        }

        if (!phong.TrangThai)
        {
            return new CheckSuatChieuConflictResponseDto
            {
                HasConflict = true,
                Message = $"Phòng \"{phong.TenPhong}\" đang ở trạng thái Bảo trì, không thể xếp lịch chiếu.",
                ThoiGianKetThuc = endTime,
                ThoiGianKetThucDonPhong = endWithBuffer
            };
        }

        if (!string.Equals(phim.TrangThai, "Dang chieu", StringComparison.OrdinalIgnoreCase))
        {
            var isKeepingSameMovieOnEdit = false;
            if (request.ExcludeSuatChieuId.HasValue)
            {
                var existing = await _suatChieuRepository.GetByIdWithDetailsAsync(request.ExcludeSuatChieuId.Value);
                isKeepingSameMovieOnEdit = existing != null && existing.PhimId == request.PhimId;
            }

            if (!isKeepingSameMovieOnEdit)
            {
                var statusLabel = string.Equals(phim.TrangThai, "Sap chieu", StringComparison.OrdinalIgnoreCase)
                    ? "đang ở trạng thái Sắp chiếu"
                    : "đã ngừng chiếu";

                return new CheckSuatChieuConflictResponseDto
                {
                    HasConflict = true,
                    Message = $"Phim \"{phim.TenPhim}\" {statusLabel}. Chỉ có thể xếp lịch cho phim đang chiếu.",
                    ThoiGianKetThuc = endTime,
                    ThoiGianKetThucDonPhong = endWithBuffer
                };
            }
        }

        var showDate = DateOnly.FromDateTime(request.ThoiGianBatDau);
        if (phim.NgayKhoiChieu.HasValue && showDate < phim.NgayKhoiChieu.Value)
        {
            return new CheckSuatChieuConflictResponseDto
            {
                HasConflict = true,
                Message = $"Ngày chiếu ({showDate:dd/MM/yyyy}) nhỏ hơn ngày khởi chiếu của phim ({phim.NgayKhoiChieu.Value:dd/MM/yyyy}).",
                ThoiGianKetThuc = endTime,
                ThoiGianKetThucDonPhong = endWithBuffer
            };
        }

        if (phim.NgayKetThuc.HasValue && showDate > phim.NgayKetThuc.Value)
        {
            return new CheckSuatChieuConflictResponseDto
            {
                HasConflict = true,
                Message = $"Ngày chiếu ({showDate:dd/MM/yyyy}) vượt quá ngày kết thúc của phim ({phim.NgayKetThuc.Value:dd/MM/yyyy}).",
                ThoiGianKetThuc = endTime,
                ThoiGianKetThucDonPhong = endWithBuffer
            };
        }

        var roomShowtimes = await _suatChieuRepository.GetRoomShowtimesAroundDateAsync(
            request.PhongChieuId,
            request.ThoiGianBatDau,
            request.ExcludeSuatChieuId);

        var conflict = FindOverlappingShowtime(roomShowtimes, request.ThoiGianBatDau, endWithBuffer);
        if (conflict != null)
        {
            var conflictEndWithBuffer = conflict.ThoiGianKetThuc.AddMinutes(CleanupBufferMinutes);
            return new CheckSuatChieuConflictResponseDto
            {
                HasConflict = true,
                Message = $"Khung giờ {request.ThoiGianBatDau:HH:mm} – {endWithBuffer:HH:mm} trùng với suất \"{conflict.Phim.TenPhim}\" ({conflict.ThoiGianBatDau:HH:mm} – {conflictEndWithBuffer:HH:mm}, gồm {CleanupBufferMinutes} phút dọn phòng) tại {phong.TenPhong}.",
                ThoiGianKetThuc = endTime,
                ThoiGianKetThucDonPhong = endWithBuffer,
                ConflictTenPhim = conflict.Phim.TenPhim,
                ConflictBatDau = conflict.ThoiGianBatDau,
                ConflictKetThuc = conflictEndWithBuffer
            };
        }

        return new CheckSuatChieuConflictResponseDto
        {
            HasConflict = false,
            Message = $"Lịch chiếu hợp lệ tại {phong.TenPhong} ngày {request.ThoiGianBatDau:dd/MM/yyyy} ({request.ThoiGianBatDau:HH:mm} – {endTime:HH:mm}).",
            ThoiGianKetThuc = endTime,
            ThoiGianKetThucDonPhong = endWithBuffer
        };
    }

    public async Task<SuatChieuDetailDto> CreateAsync(CreateUpdateSuatChieuDto request)
    {
        ValidatePrices(request);

        var normalizedStatus = NormalizeTrangThai(request.TrangThai);

        var conflictCheck = await CheckConflictAsync(new CheckSuatChieuConflictRequestDto
        {
            PhimId = request.PhimId,
            PhongChieuId = request.PhongChieuId,
            ThoiGianBatDau = request.ThoiGianBatDau
        });

        if (conflictCheck.HasConflict)
        {
            throw new InvalidOperationException(conflictCheck.Message);
        }

        var entity = new SuatChieu
        {
            PhimId = request.PhimId,
            PhongChieuId = request.PhongChieuId,
            ThoiGianBatDau = request.ThoiGianBatDau,
            ThoiGianKetThuc = conflictCheck.ThoiGianKetThuc,
            GiaVeCoBan = request.GiaVeCoBan,
            GiaVeVip = request.GiaVeVip ?? CalculateDefaultVipPrice(request.GiaVeCoBan),
            GiaVeDoi = request.GiaVeDoi ?? CalculateDefaultDoiPrice(request.GiaVeCoBan),
            TrangThai = normalizedStatus
        };

        var created = await _suatChieuRepository.AddAsync(entity);
        var reloaded = await _suatChieuRepository.GetByIdWithDetailsAsync(created.SuatChieuId) ?? created;
        return MapToDto(reloaded, DateTime.Now);
    }

    public async Task<SuatChieuDetailDto> UpdateAsync(int id, CreateUpdateSuatChieuDto request)
    {
        var entity = await _suatChieuRepository.GetByIdWithDetailsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy suất chiếu.");

        ValidatePrices(request);

        var now = DateTime.Now;
        var normalizedStatus = NormalizeTrangThai(request.TrangThai);

        var activeTickets = entity.Ves.Where(v =>
            !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var hasActiveTickets = activeTickets.Count > 0;
        var hasCheckedInTickets = activeTickets.Any(v =>
            string.Equals(v.TrangThai, "Da su dung", StringComparison.OrdinalIgnoreCase));
        var activeHoldsCount = entity.GiuGhes.Count(h => h.ThoiGianHetHan > now);
        var hasActiveHolds = activeHoldsCount > 0;

        var newVipPrice = request.GiaVeVip ?? CalculateDefaultVipPrice(request.GiaVeCoBan);
        var newDoiPrice = request.GiaVeDoi ?? CalculateDefaultDoiPrice(request.GiaVeCoBan);
        var currentVipPrice = entity.GiaVeVip ?? CalculateDefaultVipPrice(entity.GiaVeCoBan);
        var currentDoiPrice = entity.GiaVeDoi ?? CalculateDefaultDoiPrice(entity.GiaVeCoBan);

        var scheduleChanged =
            entity.PhimId != request.PhimId ||
            entity.PhongChieuId != request.PhongChieuId ||
            entity.ThoiGianBatDau != request.ThoiGianBatDau;

        var priceChanged =
            entity.GiaVeCoBan != request.GiaVeCoBan ||
            currentVipPrice != newVipPrice ||
            currentDoiPrice != newDoiPrice;

        // 1. Suất chiếu đã kết thúc -> không cho chỉnh sửa lịch/giá hoặc mở bán/hủy lại
        if (entity.ThoiGianKetThuc < now)
        {
            if (scheduleChanged || priceChanged || normalizedStatus != "Hoan tat")
            {
                throw new InvalidOperationException(
                    $"Suất chiếu đã kết thúc lúc {entity.ThoiGianKetThuc:HH:mm dd/MM/yyyy}, không thể chỉnh sửa, hủy hoặc mở bán lại.");
            }
        }

        // 2. Suất chiếu đang diễn ra -> không cho đổi lịch/giá
        if (entity.ThoiGianBatDau <= now && now <= entity.ThoiGianKetThuc && (scheduleChanged || priceChanged))
        {
            throw new InvalidOperationException(
                "Suất chiếu đang diễn ra, không thể thay đổi phim, phòng chiếu, giờ chiếu hoặc giá vé.");
        }

        // 3. Không cho đổi giờ bắt đầu về quá khứ
        if (request.ThoiGianBatDau != entity.ThoiGianBatDau && request.ThoiGianBatDau < now)
        {
            throw new InvalidOperationException(
                "Không thể đổi thời gian bắt đầu suất chiếu về thời điểm trong quá khứ.");
        }

        // 4. Đã có vé hiệu lực hoặc đang có khách giữ ghế -> khóa lịch chiếu
        if ((hasActiveTickets || hasActiveHolds) && scheduleChanged)
        {
            throw new InvalidOperationException(
                "Suất chiếu này đang có khách đặt vé hoặc giữ ghế nên không thể đổi phim, phòng chiếu hoặc giờ chiếu.");
        }

        // 5. Đang có khách giữ ghế ở Bước 3 -> tạm khóa đổi giá vé để tránh lệch tiền thanh toán
        if (hasActiveHolds && priceChanged)
        {
            throw new InvalidOperationException(
                $"Đang có {activeHoldsCount} ghế được khách giữ chuẩn bị thanh toán, tạm thời không thể thay đổi giá vé. Vui lòng thử lại sau vài phút.");
        }

        // 6. Chặn chuyển sang "Đã hủy" nếu đã có vé soát vào rạp / còn vé chưa hủy / đang giữ ghế
        if (normalizedStatus == "Da huy" && !string.Equals(entity.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase))
        {
            if (hasCheckedInTickets)
            {
                throw new InvalidOperationException(
                    "Không thể hủy suất chiếu vì đã có khách soát vé vào rạp.");
            }
            if (hasActiveTickets)
            {
                throw new InvalidOperationException(
                    $"Không thể hủy suất chiếu vì vẫn còn {activeTickets.Count} vé đã thanh toán. Vui lòng hủy và hoàn tiền các đơn ở mục Quản lý Đơn đặt vé trước.");
            }
            if (hasActiveHolds)
            {
                throw new InvalidOperationException(
                    $"Đang có {activeHoldsCount} ghế được khách giữ tạm thời. Vui lòng chuyển sang \"Đã đóng\" hoặc chờ hết 5 phút giữ ghế trước khi hủy.");
            }
        }

        var needsConflictCheck =
            normalizedStatus != "Da huy" &&
            (scheduleChanged || normalizedStatus == "Dang mo ban");

        if (needsConflictCheck)
        {
            var conflictCheck = await CheckConflictAsync(new CheckSuatChieuConflictRequestDto
            {
                ExcludeSuatChieuId = id,
                PhimId = request.PhimId,
                PhongChieuId = request.PhongChieuId,
                ThoiGianBatDau = request.ThoiGianBatDau
            });

            if (conflictCheck.HasConflict)
            {
                throw new InvalidOperationException(conflictCheck.Message);
            }

            entity.ThoiGianKetThuc = conflictCheck.ThoiGianKetThuc;
        }
        else if (scheduleChanged)
        {
            var phim = await _suatChieuRepository.GetPhimByIdAsync(request.PhimId)
                ?? throw new KeyNotFoundException("Không tìm thấy phim đã chọn.");
            entity.ThoiGianKetThuc = request.ThoiGianBatDau.AddMinutes(phim.ThoiLuong);
        }

        entity.PhimId = request.PhimId;
        entity.PhongChieuId = request.PhongChieuId;
        entity.ThoiGianBatDau = request.ThoiGianBatDau;
        entity.GiaVeCoBan = request.GiaVeCoBan;
        entity.GiaVeVip = newVipPrice;
        entity.GiaVeDoi = newDoiPrice;
        entity.TrangThai = normalizedStatus;

        await _suatChieuRepository.SaveChangesAsync();

        var reloaded = await _suatChieuRepository.GetByIdWithDetailsAsync(id) ?? entity;
        return MapToDto(reloaded, DateTime.Now);
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _suatChieuRepository.GetByIdWithDetailsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy suất chiếu.");

        var now = DateTime.Now;

        if (entity.Ves.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể xóa suất chiếu này vì đã có {entity.Ves.Count} vé liên kết. Hãy chuyển trạng thái sang \"Đã hủy\" (sau khi đã hủy các đơn vé).");
        }

        if (entity.ThoiGianBatDau <= now && now <= entity.ThoiGianKetThuc)
        {
            throw new InvalidOperationException(
                "Không thể xóa suất chiếu đang diễn ra.");
        }

        var activeHoldsCount = entity.GiuGhes.Count(h => h.ThoiGianHetHan > now);
        if (activeHoldsCount > 0)
        {
            throw new InvalidOperationException(
                $"Không thể xóa suất chiếu vì đang có {activeHoldsCount} ghế được khách giữ tạm thời. Vui lòng thử lại sau vài phút.");
        }

        await _suatChieuRepository.DeleteAsync(entity);
    }

    private static SuatChieu? FindOverlappingShowtime(
        List<SuatChieu> existingShowtimes,
        DateTime candidateStart,
        DateTime candidateEndWithBuffer)
    {
        return existingShowtimes.FirstOrDefault(s =>
        {
            var existingEndWithBuffer = s.ThoiGianKetThuc.AddMinutes(CleanupBufferMinutes);
            return candidateStart < existingEndWithBuffer && candidateEndWithBuffer > s.ThoiGianBatDau;
        });
    }

    private static string NormalizeTrangThai(string status)
    {
        var cleaned = status.Trim().ToLowerInvariant();
        return cleaned switch
        {
            "dang mo ban" or "đang mở bán" => "Dang mo ban",
            "da dong" or "đã đóng" => "Da dong",
            "da huy" or "đã hủy" => "Da huy",
            "hoan tat" or "hoàn tất" => "Hoan tat",
            _ => throw new ArgumentException("Trạng thái suất chiếu không hợp lệ (Dang mo ban, Da dong, Da huy, Hoan tat).")
        };
    }

    private static void ValidatePrices(CreateUpdateSuatChieuDto request)
    {
        if (request.GiaVeCoBan < 10000m)
        {
            throw new ArgumentException("Giá vé Thường (cơ bản) phải từ 10,000đ trở lên.");
        }

        if (request.GiaVeVip.HasValue && request.GiaVeVip.Value < request.GiaVeCoBan)
        {
            throw new ArgumentException("Giá ghế VIP không được thấp hơn giá vé Thường.");
        }

        if (request.GiaVeDoi.HasValue && request.GiaVeDoi.Value < request.GiaVeCoBan)
        {
            throw new ArgumentException("Giá ghế Đôi không được thấp hơn giá vé Thường.");
        }
    }

    private static decimal CalculateDefaultVipPrice(decimal basePrice) =>
        basePrice + DefaultVipSurcharge;

    private static decimal CalculateDefaultDoiPrice(decimal basePrice) =>
        (basePrice * 2m) + DefaultDoiExtra;

    private static SuatChieuDetailDto MapToDto(SuatChieu s, DateTime now)
    {
        var activeSeats = s.PhongChieu.Ghes.Count(g => g.TrangThai);
        var capacity = activeSeats > 0 ? activeSeats : s.PhongChieu.SoHang * s.PhongChieu.SoCot;

        var soldTickets = s.Ves.Count(v =>
            !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase));
        var activeHolds = s.GiuGhes.Count(h => h.ThoiGianHetHan > now);

        return new SuatChieuDetailDto
        {
            SuatChieuId = s.SuatChieuId,
            PhimId = s.PhimId,
            TenPhim = s.Phim.TenPhim,
            Poster = s.Phim.Poster,
            ThoiLuong = s.Phim.ThoiLuong,
            GioiHanDoTuoi = s.Phim.GioiHanDoTuoi,
            PhongChieuId = s.PhongChieuId,
            TenPhong = s.PhongChieu.TenPhong,
            ThoiGianBatDau = s.ThoiGianBatDau,
            ThoiGianKetThuc = s.ThoiGianKetThuc,
            GiaVeCoBan = s.GiaVeCoBan,
            GiaVeThuong = s.GiaVeCoBan,
            GiaVeVip = s.GiaVeVip ?? CalculateDefaultVipPrice(s.GiaVeCoBan),
            GiaVeDoi = s.GiaVeDoi ?? CalculateDefaultDoiPrice(s.GiaVeCoBan),
            SoGheDaDat = Math.Min(capacity, soldTickets + activeHolds),
            TongSoGhe = capacity,
            TrangThai = s.TrangThai
        };
    }
}
