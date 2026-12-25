using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class PhimService : IPhimService
{
    private readonly IPhimRepository _phimRepository;

    public PhimService(IPhimRepository phimRepository)
    {
        _phimRepository = phimRepository;
    }

    public async Task<PagedPhimResultDto> GetPagedAsync(
        string? search = null,
        string? trangThai = null,
        int? theLoaiId = null,
        int page = 1,
        int pageSize = 9)
    {
        var normalizedStatus = string.IsNullOrWhiteSpace(trangThai)
            ? null
            : NormalizeTrangThai(trangThai);

        var safePageSize = pageSize <= 0 ? 9 : Math.Min(pageSize, 100);
        var (items, totalCount, totalAllCount) = await _phimRepository.GetPagedWithDetailsAsync(
            search,
            normalizedStatus,
            theLoaiId,
            page,
            safePageSize);

        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)safePageSize));
        var safePage = Math.Clamp(page, 1, totalPages);

        return new PagedPhimResultDto
        {
            Items = items.Select(MapToDto).ToList(),
            Page = safePage,
            PageSize = safePageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            TotalAllCount = totalAllCount
        };
    }

    public async Task<PhimDto?> GetByIdAsync(int id)
    {
        var movie = await _phimRepository.GetByIdWithDetailsAsync(id);
        return movie == null ? null : MapToDto(movie);
    }

    public async Task<List<PhimDto>> GetFeaturedAsync(int top = 3)
    {
        var limit = Math.Clamp(top, 1, 10);
        var allMovies = await _phimRepository.GetFeaturedCandidatesAsync();
        if (allMovies.Count == 0)
        {
            return new List<PhimDto>();
        }

        var mapped = allMovies.Select(MapToDto).ToList();

        var nowShowing = mapped
            .Where(p => string.Equals(p.TrangThai, "Dang chieu", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p => (p.SoLuotDanhGia > 0 || p.SoVeDaDat > 0) ? 1 : 0)
            .ThenByDescending(p => p.DiemTrungBinh)
            .ThenByDescending(p => p.SoVeDaDat)
            .ThenBy(p => p.PhimId)
            .ToList();

        if (nowShowing.Count >= limit)
        {
            return nowShowing.Take(limit).ToList();
        }

        var selectedIds = nowShowing.Select(p => p.PhimId).ToHashSet();
        var fallback = mapped
            .Where(p => !selectedIds.Contains(p.PhimId))
            .OrderBy(p => p.PhimId)
            .Take(limit - nowShowing.Count);

        return nowShowing.Concat(fallback).ToList();
    }

    public async Task<PhimSuatChieuTheoNgayDto> GetSuatChieusByDateAsync(int phimId, DateOnly? ngay = null)
    {
        var movie = await _phimRepository.GetByIdWithDetailsAsync(phimId)
            ?? throw new KeyNotFoundException("Không tìm thấy phim.");

        var selectedDate = ngay ?? ResolveDefaultDate(movie);
        var showtimes = await _phimRepository.GetSuatChieusByPhimAndDateAsync(phimId, selectedDate);
        var now = DateTime.Now;

        var roomGroups = showtimes
            .GroupBy(s => new { s.PhongChieuId, s.PhongChieu.TenPhong, s.PhongChieu.SoHang, s.PhongChieu.SoCot })
            .OrderBy(g => g.Key.TenPhong)
            .Select(g =>
            {
                var firstRoom = g.First().PhongChieu;
                var activeSeatsCount = firstRoom.Ghes.Count(seat => seat.TrangThai);
                var capacity = activeSeatsCount > 0
                    ? activeSeatsCount
                    : g.Key.SoHang * g.Key.SoCot;

                var items = g
                    .OrderBy(s => s.ThoiGianBatDau)
                    .Select(s =>
                    {
                        var soldTickets = s.Ves.Count(v =>
                            !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase));
                        var activeHolds = s.GiuGhes.Count(h => h.ThoiGianHetHan > now);

                        return new SuatChieuItemDto
                        {
                            SuatChieuId = s.SuatChieuId,
                            ThoiGianBatDau = s.ThoiGianBatDau,
                            ThoiGianKetThuc = s.ThoiGianKetThuc,
                            GiaVeCoBan = s.GiaVeCoBan,
                            SoGheDaDat = Math.Min(capacity, soldTickets + activeHolds),
                            TongSoGhe = capacity,
                            TrangThai = s.TrangThai
                        };
                    })
                    .ToList();

                return new PhongChieuSuatChieuGroupDto
                {
                    PhongChieuId = g.Key.PhongChieuId,
                    TenPhong = g.Key.TenPhong,
                    SucChua = capacity,
                    SuatChieus = items
                };
            })
            .ToList();

        return new PhimSuatChieuTheoNgayDto
        {
            PhimId = movie.PhimId,
            TenPhim = movie.TenPhim,
            NgayChieu = selectedDate,
            NgayKhoiChieu = movie.NgayKhoiChieu,
            NgayKetThuc = movie.NgayKetThuc,
            TongSuatTrongNgay = showtimes.Count,
            TongPhongTrongNgay = roomGroups.Count,
            TongVeDaDat = roomGroups.Sum(r => r.SuatChieus.Sum(s => s.SoGheDaDat)),
            PhongChieus = roomGroups
        };
    }

    public async Task<List<PhimDanhGiaDto>> GetDanhGiasAsync(int phimId)
    {
        var movie = await _phimRepository.GetByIdWithDetailsAsync(phimId)
            ?? throw new KeyNotFoundException("Không tìm thấy phim.");

        var reviews = await _phimRepository.GetDanhGiasByPhimIdAsync(movie.PhimId);
        return reviews.Select(r => new PhimDanhGiaDto
        {
            DanhGiaId = r.DanhGiaId,
            TenKhachHang = r.KhachHang?.HoTen ?? "Khách hàng",
            SoSao = r.SoSao,
            NoiDung = r.NoiDung,
            NgayDanhGia = r.NgayDanhGia,
            PhanHoiAdmin = r.PhanHoiAdmin,
            NgayPhanHoi = r.NgayPhanHoi
        }).ToList();
    }

    public async Task<PhimDto> CreateAsync(CreateUpdatePhimDto request)
    {
        var normalizedStatus = NormalizeTrangThai(request.TrangThai);
        ValidateMovieBusinessRules(request, normalizedStatus);

        var distinctGenreIds = request.TheLoaiIds.Distinct().ToList();
        var theLoais = await _phimRepository.GetTheLoaisByIdsAsync(distinctGenreIds);
        if (theLoais.Count != distinctGenreIds.Count)
        {
            throw new ArgumentException("Có thể loại không tồn tại trong hệ thống.");
        }

        var hiddenGenres = theLoais.Where(t => !t.TrangThai).Select(t => t.TenTheLoai).ToList();
        if (hiddenGenres.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể gán thể loại đang bị ẩn cho phim mới: {string.Join(", ", hiddenGenres)}.");
        }

        var entity = new Phim
        {
            TenPhim = request.TenPhim.Trim(),
            MoTa = TrimOrNull(request.MoTa),
            DaoDien = TrimOrNull(request.DaoDien),
            DienVien = TrimOrNull(request.DienVien),
            ThoiLuong = request.ThoiLuong,
            NgayKhoiChieu = request.NgayKhoiChieu,
            NgayKetThuc = request.NgayKetThuc,
            GioiHanDoTuoi = request.GioiHanDoTuoi,
            Poster = TrimOrNull(request.Poster),
            AnhNen = TrimOrNull(request.AnhNen),
            Trailer = TrimOrNull(request.Trailer),
            NgonNgu = TrimOrNull(request.NgonNgu),
            TrangThai = normalizedStatus,
            TheLoais = theLoais
        };

        var created = await _phimRepository.AddAsync(entity);
        return MapToDto(created);
    }

    public async Task<PhimDto> UpdateAsync(int id, CreateUpdatePhimDto request)
    {
        var entity = await _phimRepository.GetByIdWithDetailsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy phim.");

        var normalizedStatus = NormalizeTrangThai(request.TrangThai);
        ValidateMovieBusinessRules(request, normalizedStatus, entity.SuatChieus);

        var distinctGenreIds = request.TheLoaiIds.Distinct().ToList();
        var theLoais = await _phimRepository.GetTheLoaisByIdsAsync(distinctGenreIds);
        if (theLoais.Count != distinctGenreIds.Count)
        {
            throw new ArgumentException("Có thể loại không tồn tại trong hệ thống.");
        }

        var existingGenreIds = entity.TheLoais.Select(t => t.TheLoaiId).ToHashSet();
        var newlyAddedHiddenGenres = theLoais
            .Where(t => !t.TrangThai && !existingGenreIds.Contains(t.TheLoaiId))
            .Select(t => t.TenTheLoai)
            .ToList();
        if (newlyAddedHiddenGenres.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể gán thêm thể loại đang bị ẩn: {string.Join(", ", newlyAddedHiddenGenres)}.");
        }

        var now = DateTime.Now;
        var upcomingActiveShowtimes = entity.SuatChieus
            .Where(s =>
                !string.Equals(s.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
                s.ThoiGianKetThuc > now)
            .ToList();

        if (normalizedStatus == "Ngung chieu" && upcomingActiveShowtimes.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể chuyển phim \"{entity.TenPhim}\" sang \"Ngừng chiếu\" vì vẫn còn {upcomingActiveShowtimes.Count} suất chiếu chưa kết thúc. Vui lòng hủy hoặc chờ các suất chiếu hoàn tất trước.");
        }

        if (request.ThoiLuong != entity.ThoiLuong && upcomingActiveShowtimes.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể đổi thời lượng phim từ {entity.ThoiLuong} phút sang {request.ThoiLuong} phút vì đang có {upcomingActiveShowtimes.Count} suất chiếu chưa kết thúc (sẽ làm lệch giờ kết thúc và trùng lịch phòng chiếu).");
        }

        var oldAge = entity.GioiHanDoTuoi ?? 0;
        var newAge = request.GioiHanDoTuoi ?? 0;
        if (newAge > oldAge && upcomingActiveShowtimes.Count > 0)
        {
            var hasUpcomingBookings = upcomingActiveShowtimes.Any(s =>
                s.Ves.Any(v =>
                    !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase)) ||
                s.GiuGhes.Any(h => h.ThoiGianHetHan > now));

            if (hasUpcomingBookings)
            {
                var oldLabel = oldAge == 0 ? "P" : $"T{oldAge}";
                throw new InvalidOperationException(
                    $"Không thể nâng giới hạn độ tuổi từ {oldLabel} lên T{newAge} vì phim đang có vé đã bán hoặc ghế đang giữ ở các suất chưa chiếu.");
            }
        }

        entity.TenPhim = request.TenPhim.Trim();
        entity.MoTa = TrimOrNull(request.MoTa);
        entity.DaoDien = TrimOrNull(request.DaoDien);
        entity.DienVien = TrimOrNull(request.DienVien);
        entity.ThoiLuong = request.ThoiLuong;
        entity.NgayKhoiChieu = request.NgayKhoiChieu;
        entity.NgayKetThuc = request.NgayKetThuc;
        entity.GioiHanDoTuoi = request.GioiHanDoTuoi;
        entity.Poster = TrimOrNull(request.Poster);
        entity.AnhNen = TrimOrNull(request.AnhNen);
        entity.Trailer = TrimOrNull(request.Trailer);
        entity.NgonNgu = TrimOrNull(request.NgonNgu);
        entity.TrangThai = normalizedStatus;

        entity.TheLoais.Clear();
        foreach (var genre in theLoais)
        {
            entity.TheLoais.Add(genre);
        }

        await _phimRepository.UpdateAsync(entity);
        return MapToDto(entity);
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _phimRepository.GetByIdWithDetailsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy phim.");

        if (entity.SuatChieus.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể xóa phim \"{entity.TenPhim}\" vì đang có {entity.SuatChieus.Count} suất chiếu liên kết. Hãy chuyển trạng thái sang Ngừng chiếu.");
        }

        if (entity.DanhGia.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể xóa phim \"{entity.TenPhim}\" vì đã có {entity.DanhGia.Count} đánh giá từ khán giả. Hãy chuyển trạng thái sang Ngừng chiếu.");
        }

        await _phimRepository.DeleteAsync(entity);
    }

    private static DateOnly ResolveDefaultDate(Phim movie)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var start = movie.NgayKhoiChieu;
        var end = movie.NgayKetThuc;

        var isWithinSchedule =
            (!start.HasValue || today >= start.Value) &&
            (!end.HasValue || today <= end.Value);

        if (isWithinSchedule)
        {
            return today;
        }

        return start ?? today;
    }

    private static readonly HashSet<int> AllowedAges = new() { 0, 13, 16, 18 };

    private static void ValidateMovieBusinessRules(
        CreateUpdatePhimDto request,
        string normalizedStatus,
        ICollection<SuatChieu>? existingShowtimes = null)
    {
        if (string.IsNullOrWhiteSpace(request.TenPhim))
        {
            throw new ArgumentException("Vui lòng nhập tên phim.");
        }

        if (request.TheLoaiIds == null || request.TheLoaiIds.Count == 0)
        {
            throw new ArgumentException("Vui lòng chọn ít nhất 1 thể loại cho phim.");
        }

        if (request.ThoiLuong <= 0 || request.ThoiLuong > 600)
        {
            throw new ArgumentException("Thời lượng phim phải từ 1 đến 600 phút.");
        }

        if (request.GioiHanDoTuoi.HasValue && !AllowedAges.Contains(request.GioiHanDoTuoi.Value))
        {
            throw new ArgumentException("Giới hạn độ tuổi chỉ nhận: P (0), T13 (13), T16 (16), T18 (18).");
        }

        if (!request.NgayKhoiChieu.HasValue)
        {
            throw new ArgumentException("Vui lòng chọn ngày khởi chiếu.");
        }

        var start = request.NgayKhoiChieu.Value;
        var end = request.NgayKetThuc;
        var today = DateOnly.FromDateTime(DateTime.Today);

        // 1. Ngày khởi chiếu không được lớn hơn ngày kết thúc
        if (end.HasValue && start > end.Value)
        {
            throw new ArgumentException("Ngày khởi chiếu không được lớn hơn ngày kết thúc.");
        }

        // 2. Ràng buộc giữa ngày chiếu và trạng thái phim
        if (start > today)
        {
            // Chưa tới ngày khởi chiếu -> bắt buộc là Sắp chiếu
            if (normalizedStatus != "Sap chieu")
            {
                throw new ArgumentException(
                    $"Ngày khởi chiếu ({start:dd/MM/yyyy}) lớn hơn hôm nay nên trạng thái bắt buộc phải là \"Sắp chiếu\".");
            }
        }
        else if (end.HasValue && end.Value < today)
        {
            // Đã qua ngày kết thúc -> bắt buộc là Ngừng chiếu
            if (normalizedStatus != "Ngung chieu")
            {
                throw new ArgumentException(
                    $"Ngày kết thúc ({end.Value:dd/MM/yyyy}) đã qua nên trạng thái bắt buộc phải là \"Ngừng chiếu\".");
            }
        }
        else
        {
            // Đang trong khoảng thời gian chiếu (start <= today <= end) -> chỉ được Đang chiếu hoặc Ngừng chiếu sớm
            if (normalizedStatus == "Sap chieu")
            {
                throw new ArgumentException(
                    $"Phim đã đến hoặc qua ngày khởi chiếu ({start:dd/MM/yyyy}) nên không thể để trạng thái \"Sắp chiếu\".");
            }
        }

        // 3. Kiểm tra URL Poster, Ảnh nền & Trailer nếu có nhập
        var poster = TrimOrNull(request.Poster);
        if (poster != null &&
            !poster.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase) &&
            !IsValidHttpUrl(poster))
        {
            throw new ArgumentException("Đường dẫn Poster phải là ảnh tải lên (/uploads/...) hoặc URL http(s) hợp lệ.");
        }

        var anhNen = TrimOrNull(request.AnhNen);
        if (anhNen != null &&
            !anhNen.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase) &&
            !IsValidHttpUrl(anhNen))
        {
            throw new ArgumentException("Đường dẫn Ảnh nền phải là ảnh tải lên (/uploads/...) hoặc URL http(s) hợp lệ.");
        }

        var trailer = TrimOrNull(request.Trailer);
        if (trailer != null && !IsValidHttpUrl(trailer))
        {
            throw new ArgumentException("Đường dẫn Trailer phải là URL http:// hoặc https:// hợp lệ.");
        }

        // 4. Khi sửa phim: đảm bảo lịch chiếu mới không cắt mất các suất chiếu hiện có
        if (existingShowtimes != null && existingShowtimes.Count > 0)
        {
            var activeShowtimes = existingShowtimes
                .Where(s => !string.Equals(s.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var s in activeShowtimes)
            {
                var showDate = DateOnly.FromDateTime(s.ThoiGianBatDau);
                if (showDate < start)
                {
                    throw new ArgumentException(
                        $"Không thể đổi ngày khởi chiếu sang {start:dd/MM/yyyy} vì phim đã có suất chiếu vào ngày {showDate:dd/MM/yyyy}.");
                }

                if (end.HasValue && showDate > end.Value)
                {
                    throw new ArgumentException(
                        $"Không thể đổi ngày kết thúc sang {end.Value:dd/MM/yyyy} vì phim đã có suất chiếu vào ngày {showDate:dd/MM/yyyy}.");
                }
            }
        }
    }

    private static bool IsValidHttpUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    private static string NormalizeTrangThai(string status)
    {
        var cleaned = status.Trim().ToLowerInvariant();
        return cleaned switch
        {
            "dang chieu" or "đang chiếu" => "Dang chieu",
            "sap chieu" or "sắp chiếu" => "Sap chieu",
            "ngung chieu" or "ngừng chiếu" => "Ngung chieu",
            _ => throw new ArgumentException("Trạng thái phim không hợp lệ (chỉ nhận Đang chiếu, Sắp chiếu, Ngừng chiếu).")
        };
    }

    private static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PhimDto MapToDto(Phim entity)
    {
        var visibleReviews = entity.DanhGia.Where(d => d.TrangThai).ToList();
        var reviewCount = visibleReviews.Count;
        var avgRating = reviewCount > 0
            ? Math.Round(visibleReviews.Average(d => d.SoSao), 1)
            : 0;
        var soldTickets = entity.SuatChieus.Sum(s =>
            s.Ves.Count(v =>
                !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase)));

        return new PhimDto
        {
            PhimId = entity.PhimId,
            TenPhim = entity.TenPhim,
            MoTa = entity.MoTa,
            DaoDien = entity.DaoDien,
            DienVien = entity.DienVien,
            ThoiLuong = entity.ThoiLuong,
            NgayKhoiChieu = entity.NgayKhoiChieu,
            NgayKetThuc = entity.NgayKetThuc,
            GioiHanDoTuoi = entity.GioiHanDoTuoi,
            Poster = entity.Poster,
            AnhNen = entity.AnhNen,
            Trailer = entity.Trailer,
            NgonNgu = entity.NgonNgu,
            TrangThai = entity.TrangThai,
            TheLoais = entity.TheLoais
                .OrderBy(t => t.TenTheLoai)
                .Select(t => new PhimTheLoaiItemDto
                {
                    TheLoaiId = t.TheLoaiId,
                    TenTheLoai = t.TenTheLoai
                })
                .ToList(),
            DiemTrungBinh = avgRating,
            SoLuotDanhGia = reviewCount,
            TongSuatChieu = entity.SuatChieus.Count,
            SoVeDaDat = soldTickets
        };
    }
}
