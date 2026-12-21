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

        var normalizedStatus = NormalizeTrangThai(request.TrangThai);

        var hasActiveTickets = entity.Ves.Any(v =>
            !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase));

        if (hasActiveTickets &&
            (entity.PhimId != request.PhimId ||
             entity.PhongChieuId != request.PhongChieuId ||
             entity.ThoiGianBatDau != request.ThoiGianBatDau))
        {
            throw new InvalidOperationException(
                "Suất chiếu này đã có khách đặt vé nên không thể đổi phim, phòng chiếu hoặc giờ chiếu.");
        }

        if (normalizedStatus != "Da huy")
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
        else
        {
            var phim = await _suatChieuRepository.GetPhimByIdAsync(request.PhimId)
                ?? throw new KeyNotFoundException("Không tìm thấy phim đã chọn.");
            entity.ThoiGianKetThuc = request.ThoiGianBatDau.AddMinutes(phim.ThoiLuong);
        }

        entity.PhimId = request.PhimId;
        entity.PhongChieuId = request.PhongChieuId;
        entity.ThoiGianBatDau = request.ThoiGianBatDau;
        entity.GiaVeCoBan = request.GiaVeCoBan;
        entity.GiaVeVip = request.GiaVeVip ?? CalculateDefaultVipPrice(request.GiaVeCoBan);
        entity.GiaVeDoi = request.GiaVeDoi ?? CalculateDefaultDoiPrice(request.GiaVeCoBan);
        entity.TrangThai = normalizedStatus;

        await _suatChieuRepository.SaveChangesAsync();

        var reloaded = await _suatChieuRepository.GetByIdWithDetailsAsync(id) ?? entity;
        return MapToDto(reloaded, DateTime.Now);
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _suatChieuRepository.GetByIdWithDetailsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy suất chiếu.");

        if (entity.Ves.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể xóa suất chiếu này vì đã có {entity.Ves.Count} vé liên kết. Hãy chuyển trạng thái sang \"Đã hủy\".");
        }

        if (entity.GiuGhes.Count > 0)
        {
            throw new InvalidOperationException(
                "Không thể xóa suất chiếu vì đang có khách giữ ghế. Vui lòng thử lại sau hoặc chuyển trạng thái sang \"Đã hủy\".");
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
        if (request.GiaVeCoBan < 0)
        {
            throw new ArgumentException("Giá vé cơ bản phải lớn hơn hoặc bằng 0.");
        }

        if (request.GiaVeVip.HasValue && request.GiaVeVip.Value < 0)
        {
            throw new ArgumentException("Giá ghế VIP phải lớn hơn hoặc bằng 0.");
        }

        if (request.GiaVeDoi.HasValue && request.GiaVeDoi.Value < 0)
        {
            throw new ArgumentException("Giá ghế Đôi phải lớn hơn hoặc bằng 0.");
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
