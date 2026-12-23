using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class PhongChieuService : IPhongChieuService
{
    private const string RowLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private readonly IPhongChieuRepository _phongChieuRepository;

    public PhongChieuService(IPhongChieuRepository phongChieuRepository)
    {
        _phongChieuRepository = phongChieuRepository;
    }

    public async Task<List<PhongChieuDto>> GetAllAsync(string? search = null, bool? trangThai = null)
    {
        var list = await _phongChieuRepository.GetAllWithDetailsAsync(search, trangThai);
        return list.Select(MapToRoomDto).ToList();
    }

    public async Task<List<LoaiGheDto>> GetLoaiGhesAsync()
    {
        var loaiGhes = await _phongChieuRepository.EnsureAndGetLoaiGhesAsync();
        return loaiGhes.Select(l => new LoaiGheDto
        {
            LoaiGheId = l.LoaiGheId,
            TenLoaiGhe = l.TenLoaiGhe,
            PhuThu = l.PhuThu
        }).ToList();
    }

    public async Task<PhongChieuSeatMapDto?> GetSeatMapAsync(int id)
    {
        var room = await _phongChieuRepository.GetByIdWithSeatsAsync(id);
        if (room == null)
        {
            return null;
        }

        // Nếu phòng cũ chưa có bản ghi Ghe nào trong DB, tự sinh sơ đồ mặc định và lưu lại
        if (room.Ghes.Count == 0 && room.SoHang > 0 && room.SoCot > 0)
        {
            var loaiGhes = await _phongChieuRepository.EnsureAndGetLoaiGhesAsync();
            GenerateDefaultSeats(room, loaiGhes);
            await _phongChieuRepository.SaveChangesAsync();
            room = await _phongChieuRepository.GetByIdWithSeatsAsync(id) ?? room;
        }

        return MapToSeatMapDto(room);
    }

    public async Task<PhongChieuSeatMapDto> CreateAsync(CreateUpdatePhongChieuDto request)
    {
        var tenPhong = request.TenPhong.Trim();
        if (string.IsNullOrWhiteSpace(tenPhong))
        {
            throw new ArgumentException("Vui lòng nhập tên phòng chiếu.");
        }

        ValidateDimensions(request.SoHang, request.SoCot);

        if (await _phongChieuRepository.ExistsByTenPhongAsync(tenPhong))
        {
            throw new InvalidOperationException($"Phòng chiếu \"{tenPhong}\" đã tồn tại.");
        }

        var loaiGhes = await _phongChieuRepository.EnsureAndGetLoaiGhesAsync();

        var room = new PhongChieu
        {
            TenPhong = tenPhong,
            SoHang = request.SoHang,
            SoCot = request.SoCot,
            TrangThai = request.TrangThai
        };

        GenerateDefaultSeats(room, loaiGhes);

        var created = await _phongChieuRepository.AddAsync(room);
        var reloaded = await _phongChieuRepository.GetByIdWithSeatsAsync(created.PhongChieuId) ?? created;
        return MapToSeatMapDto(reloaded);
    }

    public async Task<PhongChieuSeatMapDto> UpdateAsync(int id, CreateUpdatePhongChieuDto request)
    {
        var room = await _phongChieuRepository.GetByIdWithSeatsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy phòng chiếu.");

        var tenPhong = request.TenPhong.Trim();
        if (string.IsNullOrWhiteSpace(tenPhong))
        {
            throw new ArgumentException("Vui lòng nhập tên phòng chiếu.");
        }

        ValidateDimensions(request.SoHang, request.SoCot);

        if (await _phongChieuRepository.ExistsByTenPhongAsync(tenPhong, excludeId: id))
        {
            throw new InvalidOperationException($"Phòng chiếu \"{tenPhong}\" đã tồn tại.");
        }

        var now = DateTime.Now;
        if (room.TrangThai && !request.TrangThai)
        {
            var upcomingShowtimes = room.SuatChieus
                .Where(s =>
                    !string.Equals(s.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
                    s.ThoiGianKetThuc > now)
                .ToList();

            if (upcomingShowtimes.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Không thể chuyển phòng \"{room.TenPhong}\" sang Bảo trì vì đang có {upcomingShowtimes.Count} suất chiếu chưa kết thúc. Vui lòng hủy hoặc đổi lịch các suất chiếu trước.");
            }
        }

        var loaiGhes = await _phongChieuRepository.EnsureAndGetLoaiGhesAsync();
        var defaultStandardId = ResolveDefaultRoleId(loaiGhes, "thuong");

        await _phongChieuRepository.ExecuteInTransactionAsync(async () =>
        {
            ResizeRoomSeats(room, request.SoHang, request.SoCot, defaultStandardId);

            room.TenPhong = tenPhong;
            room.SoHang = request.SoHang;
            room.SoCot = request.SoCot;
            room.TrangThai = request.TrangThai;

            await RenumberSeatsSafelyAsync(room, now);
        });

        var reloaded = await _phongChieuRepository.GetByIdWithSeatsAsync(id) ?? room;
        return MapToSeatMapDto(reloaded);
    }

    public async Task<PhongChieuSeatMapDto> UpdateSeatMapAsync(int id, UpdateSeatMapRequestDto request)
    {
        var room = await _phongChieuRepository.GetByIdWithSeatsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy phòng chiếu.");

        ValidateDimensions(request.SoHang, request.SoCot);

        var now = DateTime.Now;
        var loaiGhes = await _phongChieuRepository.EnsureAndGetLoaiGhesAsync();
        var validLoaiGheIds = loaiGhes.Select(l => l.LoaiGheId).ToHashSet();
        var defaultStandardId = ResolveDefaultRoleId(loaiGhes, "thuong");

        await _phongChieuRepository.ExecuteInTransactionAsync(async () =>
        {
            ResizeRoomSeats(room, request.SoHang, request.SoCot, defaultStandardId);
            room.SoHang = request.SoHang;
            room.SoCot = request.SoCot;

            var seatLookup = room.Ghes.ToDictionary(
                g => $"{g.HangGhe.ToUpperInvariant()}_{g.CotGhe}",
                g => g);

            foreach (var cell in request.Ghes)
            {
                var key = $"{cell.HangGhe.Trim().ToUpperInvariant()}_{cell.CotGhe}";
                if (!seatLookup.TryGetValue(key, out var existingSeat))
                {
                    continue;
                }

                var isSeatLocked = HasActiveUpcomingTicketOrHold(existingSeat, now);

                // Không cho tắt ghế thành lối đi nếu ghế đang có vé chưa chiếu hoặc đang được khách giữ
                if (existingSeat.TrangThai && !cell.TrangThai && isSeatLocked)
                {
                    throw new InvalidOperationException(
                        $"Không thể chuyển ghế {existingSeat.TenGhe} thành lối đi vì ghế này đang có vé đã đặt hoặc đang được giữ cho suất chưa chiếu.");
                }

                // Không cho đổi loại ghế (Thường / VIP / Đôi) nếu ghế đang có vé chưa chiếu hoặc đang được khách giữ
                if (validLoaiGheIds.Contains(cell.LoaiGheId) &&
                    existingSeat.LoaiGheId != cell.LoaiGheId &&
                    isSeatLocked)
                {
                    throw new InvalidOperationException(
                        $"Không thể đổi loại ghế {existingSeat.TenGhe} vì ghế này đang có vé đã đặt hoặc đang được giữ cho suất chưa chiếu.");
                }

                if (validLoaiGheIds.Contains(cell.LoaiGheId))
                {
                    existingSeat.LoaiGheId = cell.LoaiGheId;
                }
                existingSeat.TrangThai = cell.TrangThai;
            }

            if (!room.Ghes.Any(g => g.TrangThai))
            {
                throw new InvalidOperationException(
                    "Phòng chiếu phải có ít nhất 1 ghế đang hoạt động (không thể chuyển toàn bộ ghế thành lối đi).");
            }

            await RenumberSeatsSafelyAsync(room, now);
        });

        var reloaded = await _phongChieuRepository.GetByIdWithSeatsAsync(id) ?? room;
        return MapToSeatMapDto(reloaded);
    }

    public async Task DeleteAsync(int id)
    {
        var room = await _phongChieuRepository.GetByIdWithSeatsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy phòng chiếu.");

        if (room.SuatChieus.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể xóa phòng \"{room.TenPhong}\" vì đang có {room.SuatChieus.Count} suất chiếu liên kết. Hãy chuyển trạng thái sang Bảo trì.");
        }

        var hasTickets = room.Ghes.Any(g => g.Ves.Count > 0 || g.GiuGhes.Count > 0);
        if (hasTickets)
        {
            throw new InvalidOperationException(
                $"Không thể xóa phòng \"{room.TenPhong}\" vì đã có lịch sử vé đặt ghế. Hãy chuyển trạng thái sang Bảo trì.");
        }

        await _phongChieuRepository.DeleteWithSeatsAsync(room);
    }

    private static void ValidateDimensions(int rows, int cols)
    {
        if (rows < 4 || rows > 12)
        {
            throw new ArgumentException("Số hàng ghế phải từ 4 đến 12.");
        }

        if (cols < 6 || cols > 14)
        {
            throw new ArgumentException("Số cột ghế phải từ 6 đến 14.");
        }
    }

    private static void GenerateDefaultSeats(PhongChieu room, List<LoaiGhe> loaiGhes)
    {
        var standardId = ResolveDefaultRoleId(loaiGhes, "thuong");
        var vipId = ResolveDefaultRoleId(loaiGhes, "vip", standardId);
        var coupleId = ResolveDefaultRoleId(loaiGhes, "doi", standardId);

        for (var r = 0; r < room.SoHang; r++)
        {
            var rowLetter = RowLetters[r].ToString();
            for (var c = 1; c <= room.SoCot; c++)
            {
                int loaiGheId;
                if (r == room.SoHang - 1)
                {
                    loaiGheId = coupleId;
                }
                else if (r >= (int)Math.Floor(room.SoHang * 0.45) && c >= 2 && c <= room.SoCot - 1)
                {
                    loaiGheId = vipId;
                }
                else
                {
                    loaiGheId = standardId;
                }

                room.Ghes.Add(new Ghe
                {
                    HangGhe = rowLetter,
                    CotGhe = c,
                    TenGhe = $"{rowLetter}{c}",
                    LoaiGheId = loaiGheId,
                    TrangThai = true
                });
            }
        }
    }

    private void ResizeRoomSeats(PhongChieu room, int newRows, int newCols, int defaultStandardId)
    {
        var allowedRows = new HashSet<string>(
            Enumerable.Range(0, newRows).Select(r => RowLetters[r].ToString()),
            StringComparer.OrdinalIgnoreCase);

        var toRemove = room.Ghes
            .Where(g => !allowedRows.Contains(g.HangGhe) || g.CotGhe < 1 || g.CotGhe > newCols)
            .ToList();

        foreach (var seat in toRemove)
        {
            if (seat.Ves.Count > 0 || seat.GiuGhes.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Không thể thu nhỏ phòng vì ghế {seat.TenGhe} đã có lịch sử đặt vé/giữ ghế.");
            }
        }

        if (toRemove.Count > 0)
        {
            foreach (var seat in toRemove)
            {
                room.Ghes.Remove(seat);
            }
            _phongChieuRepository.RemoveSeats(toRemove);
        }

        var existingKeys = room.Ghes
            .Select(g => $"{g.HangGhe.ToUpperInvariant()}_{g.CotGhe}")
            .ToHashSet();

        for (var r = 0; r < newRows; r++)
        {
            var rowLetter = RowLetters[r].ToString();
            for (var c = 1; c <= newCols; c++)
            {
                var key = $"{rowLetter}_{c}";
                if (!existingKeys.Contains(key))
                {
                    room.Ghes.Add(new Ghe
                    {
                        PhongChieuId = room.PhongChieuId,
                        HangGhe = rowLetter,
                        CotGhe = c,
                        TenGhe = $"{rowLetter}{c}",
                        LoaiGheId = defaultStandardId,
                        TrangThai = true
                    });
                }
            }
        }
    }

    /// <summary>
    /// Đánh số lại TenGhe liên tục theo từng hàng (bỏ qua ô Lối đi TrangThai = false).
    /// Chặn đổi mã ghế nếu ghế đang có vé chưa chiếu / đang giữ ghế để không làm sai lệch vé QR của khách.
    /// Dùng cơ chế đổi tên 2 bước (~HangCot -> TenGhe cuối) để không bao giờ vi phạm UQ_Ghe_Phong_Ten.
    /// </summary>
    private async Task RenumberSeatsSafelyAsync(PhongChieu room, DateTime now)
    {
        var targetNames = new Dictionary<Ghe, string>();

        foreach (var rowGroup in room.Ghes.GroupBy(g => g.HangGhe.ToUpperInvariant()))
        {
            var activeIndex = 1;
            foreach (var seat in rowGroup.OrderBy(g => g.CotGhe))
            {
                var finalName = seat.TrangThai
                    ? $"{rowGroup.Key}{activeIndex++}"
                    : $"-{rowGroup.Key}{seat.CotGhe}";
                targetNames[seat] = finalName;
            }
        }

        // Bảo vệ tuyệt đối mã ghế trên vé khách đã mua / đang giữ ghế cho các suất chưa kết thúc
        foreach (var kv in targetNames)
        {
            var seat = kv.Key;
            var newName = kv.Value;
            if (seat.GheId > 0 &&
                !string.Equals(seat.TenGhe, newName, StringComparison.OrdinalIgnoreCase) &&
                HasActiveUpcomingTicketOrHold(seat, now))
            {
                throw new InvalidOperationException(
                    $"Không thể thay đổi lối đi ở hàng {seat.HangGhe} vì sẽ làm đổi mã ghế {seat.TenGhe} (đang có vé đã đặt hoặc đang giữ ghế) thành {newName}.");
            }
        }

        var seatsNeedingTemp = targetNames
            .Where(kv => kv.Key.GheId == 0 || kv.Key.TenGhe != kv.Value)
            .ToList();

        if (seatsNeedingTemp.Count > 0)
        {
            foreach (var kv in seatsNeedingTemp)
            {
                kv.Key.TenGhe = $"~{kv.Key.HangGhe.ToUpperInvariant()}{kv.Key.CotGhe}";
            }
            await _phongChieuRepository.SaveChangesAsync();
        }

        foreach (var kv in targetNames)
        {
            kv.Key.TenGhe = kv.Value;
        }

        await _phongChieuRepository.SaveChangesAsync();
    }

    private static bool HasActiveUpcomingTicketOrHold(Ghe seat, DateTime now)
    {
        var hasUpcomingTicket = seat.Ves.Any(v =>
            !string.Equals(v.TrangThai, "Da huy", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(v.TrangThai, "Hoan tien", StringComparison.OrdinalIgnoreCase) &&
            (v.SuatChieu == null || v.SuatChieu.ThoiGianKetThuc > now));

        if (hasUpcomingTicket)
        {
            return true;
        }

        return seat.GiuGhes.Any(h => h.ThoiGianHetHan > now);
    }

    private static int ResolveDefaultRoleId(List<LoaiGhe> loaiGhes, string keyword, int? fallbackId = null)
    {
        var matched = loaiGhes.FirstOrDefault(l =>
            l.TenLoaiGhe.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        if (matched != null)
        {
            return matched.LoaiGheId;
        }

        return fallbackId ?? loaiGhes.First().LoaiGheId;
    }

    private static PhongChieuDto MapToRoomDto(PhongChieu room)
    {
        var activeSeats = room.Ghes.Where(g => g.TrangThai).ToList();
        var vipCount = activeSeats.Count(g =>
            g.LoaiGhe != null && g.LoaiGhe.TenLoaiGhe.Contains("vip", StringComparison.OrdinalIgnoreCase));
        var coupleCount = activeSeats.Count(g =>
            g.LoaiGhe != null &&
            (g.LoaiGhe.TenLoaiGhe.Contains("doi", StringComparison.OrdinalIgnoreCase) ||
             g.LoaiGhe.TenLoaiGhe.Contains("đôi", StringComparison.OrdinalIgnoreCase)));
        var standardCount = Math.Max(0, activeSeats.Count - vipCount - coupleCount);

        return new PhongChieuDto
        {
            PhongChieuId = room.PhongChieuId,
            TenPhong = room.TenPhong,
            SoHang = room.SoHang,
            SoCot = room.SoCot,
            TrangThai = room.TrangThai,
            TongSoGhe = activeSeats.Count > 0 ? activeSeats.Count : room.SoHang * room.SoCot,
            SoGheThuong = standardCount,
            SoGheVip = vipCount,
            SoGheDoi = coupleCount,
            SoSuatChieu = room.SuatChieus.Count
        };
    }

    private static PhongChieuSeatMapDto MapToSeatMapDto(PhongChieu room)
    {
        var seats = room.Ghes
            .OrderBy(g => g.HangGhe)
            .ThenBy(g => g.CotGhe)
            .Select(g => new GheDto
            {
                GheId = g.GheId,
                PhongChieuId = g.PhongChieuId,
                LoaiGheId = g.LoaiGheId,
                TenLoaiGhe = g.LoaiGhe?.TenLoaiGhe ?? "Thuong",
                PhuThu = g.LoaiGhe?.PhuThu ?? 0,
                TenGhe = g.TenGhe,
                HangGhe = g.HangGhe,
                CotGhe = g.CotGhe,
                TrangThai = g.TrangThai
            })
            .ToList();

        return new PhongChieuSeatMapDto
        {
            PhongChieu = MapToRoomDto(room),
            Ghes = seats
        };
    }
}
