using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class SanPhamService : ISanPhamService
{
    private readonly ISanPhamRepository _repository;

    public SanPhamService(ISanPhamRepository repository)
    {
        _repository = repository;
    }

    // ==================== SAN PHAM ====================

    public async Task<List<SanPhamDto>> GetAllSanPhamsAsync(
        string? search = null,
        string? loai = null,
        bool? trangThai = null)
    {
        var normalizedLoai = string.IsNullOrWhiteSpace(loai) ? null : NormalizeLoaiSanPham(loai);
        var items = await _repository.GetAllSanPhamsAsync(search, normalizedLoai, trangThai);
        return items.Select(MapSanPhamToDto).ToList();
    }

    public async Task<SanPhamDto?> GetSanPhamByIdAsync(int id)
    {
        var entity = await _repository.GetSanPhamByIdAsync(id);
        return entity == null ? null : MapSanPhamToDto(entity);
    }

    public async Task<SanPhamDto> CreateSanPhamAsync(CreateUpdateSanPhamDto request)
    {
        var ten = request.TenSanPham.Trim();
        if (string.IsNullOrWhiteSpace(ten))
        {
            throw new ArgumentException("Vui lòng nhập tên sản phẩm.");
        }

        if (request.DonGia < 0)
        {
            throw new ArgumentException("Đơn giá phải lớn hơn hoặc bằng 0.");
        }

        if (request.SoLuongTon < 0)
        {
            throw new ArgumentException("Số lượng tồn phải lớn hơn hoặc bằng 0.");
        }

        if (await _repository.ExistsSanPhamNameAsync(ten))
        {
            throw new InvalidOperationException($"Sản phẩm \"{ten}\" đã tồn tại.");
        }

        var normalizedLoai = NormalizeLoaiSanPham(request.LoaiSanPham);

        var entity = new SanPham
        {
            TenSanPham = ten,
            LoaiSanPham = normalizedLoai,
            MoTa = string.IsNullOrWhiteSpace(request.MoTa) ? null : request.MoTa.Trim(),
            HinhAnh = string.IsNullOrWhiteSpace(request.HinhAnh) ? null : request.HinhAnh.Trim(),
            DonGia = request.DonGia,
            SoLuongTon = request.SoLuongTon,
            TrangThai = request.TrangThai
        };

        var created = await _repository.AddSanPhamAsync(entity);
        var reloaded = await _repository.GetSanPhamByIdAsync(created.SanPhamId) ?? created;
        return MapSanPhamToDto(reloaded);
    }

    public async Task<SanPhamDto> UpdateSanPhamAsync(int id, CreateUpdateSanPhamDto request)
    {
        var entity = await _repository.GetSanPhamByIdAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy sản phẩm.");

        var ten = request.TenSanPham.Trim();
        if (string.IsNullOrWhiteSpace(ten))
        {
            throw new ArgumentException("Vui lòng nhập tên sản phẩm.");
        }

        if (request.DonGia < 0)
        {
            throw new ArgumentException("Đơn giá phải lớn hơn hoặc bằng 0.");
        }

        if (request.SoLuongTon < 0)
        {
            throw new ArgumentException("Số lượng tồn phải lớn hơn hoặc bằng 0.");
        }

        if (await _repository.ExistsSanPhamNameAsync(ten, id))
        {
            throw new InvalidOperationException($"Sản phẩm \"{ten}\" đã tồn tại.");
        }

        entity.TenSanPham = ten;
        entity.LoaiSanPham = NormalizeLoaiSanPham(request.LoaiSanPham);
        entity.MoTa = string.IsNullOrWhiteSpace(request.MoTa) ? null : request.MoTa.Trim();
        entity.HinhAnh = string.IsNullOrWhiteSpace(request.HinhAnh) ? null : request.HinhAnh.Trim();
        entity.DonGia = request.DonGia;
        entity.SoLuongTon = request.SoLuongTon;
        entity.TrangThai = request.TrangThai;

        await _repository.SaveChangesAsync();

        var reloaded = await _repository.GetSanPhamByIdAsync(id) ?? entity;
        return MapSanPhamToDto(reloaded);
    }

    public async Task<SanPhamDto> UpdateSanPhamTrangThaiAsync(int id, bool trangThai)
    {
        var entity = await _repository.GetSanPhamByIdAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy sản phẩm.");

        entity.TrangThai = trangThai;
        await _repository.SaveChangesAsync();
        return MapSanPhamToDto(entity);
    }

    public async Task DeleteSanPhamAsync(int id)
    {
        var entity = await _repository.GetSanPhamByIdAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy sản phẩm.");

        if (entity.ChiTietCombos.Count > 0)
        {
            var comboNames = string.Join(", ", entity.ChiTietCombos
                .Select(ct => ct.Combo?.TenCombo)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct());
            throw new InvalidOperationException(
                $"Không thể xóa sản phẩm \"{entity.TenSanPham}\" vì đang nằm trong combo ({comboNames}). Hãy gỡ khỏi combo hoặc chuyển sang \"Tạm hết\".");
        }

        if (entity.ChiTietDonHangs.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể xóa sản phẩm \"{entity.TenSanPham}\" vì đã có trong lịch sử đơn hàng. Hãy chuyển trạng thái sang \"Tạm hết\".");
        }

        await _repository.DeleteSanPhamAsync(entity);
    }

    // ==================== COMBO ====================

    public async Task<List<ComboDto>> GetAllCombosAsync(string? search = null, bool? trangThai = null)
    {
        var items = await _repository.GetAllCombosAsync(search, trangThai);
        return items.Select(MapComboToDto).ToList();
    }

    public async Task<ComboDto?> GetComboByIdAsync(int id)
    {
        var entity = await _repository.GetComboByIdAsync(id);
        return entity == null ? null : MapComboToDto(entity);
    }

    public async Task<ComboDto> CreateComboAsync(CreateUpdateComboDto request)
    {
        var ten = request.TenCombo.Trim();
        if (string.IsNullOrWhiteSpace(ten))
        {
            throw new ArgumentException("Vui lòng nhập tên combo.");
        }

        if (request.GiaCombo < 0)
        {
            throw new ArgumentException("Giá combo phải lớn hơn hoặc bằng 0.");
        }

        if (await _repository.ExistsComboNameAsync(ten))
        {
            throw new InvalidOperationException($"Combo \"{ten}\" đã tồn tại.");
        }

        var mergedItems = ValidateAndMergeComboItems(request.ChiTietCombos);
        var products = await _repository.GetSanPhamsByIdsAsync(mergedItems.Select(x => x.SanPhamId));
        if (products.Count != mergedItems.Count)
        {
            throw new KeyNotFoundException("Một hoặc nhiều sản phẩm trong combo không tồn tại.");
        }

        var autoDescription = string.IsNullOrWhiteSpace(request.MoTa)
            ? BuildComboDescription(mergedItems, products)
            : request.MoTa.Trim();

        var entity = new Combo
        {
            TenCombo = ten,
            MoTa = autoDescription,
            HinhAnh = string.IsNullOrWhiteSpace(request.HinhAnh) ? null : request.HinhAnh.Trim(),
            GiaCombo = request.GiaCombo,
            TrangThai = request.TrangThai,
            ChiTietCombos = mergedItems.Select(item => new ChiTietCombo
            {
                SanPhamId = item.SanPhamId,
                SoLuong = item.SoLuong
            }).ToList()
        };

        var created = await _repository.AddComboAsync(entity);
        var reloaded = await _repository.GetComboByIdAsync(created.ComboId) ?? created;
        return MapComboToDto(reloaded);
    }

    public async Task<ComboDto> UpdateComboAsync(int id, CreateUpdateComboDto request)
    {
        var entity = await _repository.GetComboByIdAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy combo.");

        var ten = request.TenCombo.Trim();
        if (string.IsNullOrWhiteSpace(ten))
        {
            throw new ArgumentException("Vui lòng nhập tên combo.");
        }

        if (request.GiaCombo < 0)
        {
            throw new ArgumentException("Giá combo phải lớn hơn hoặc bằng 0.");
        }

        if (await _repository.ExistsComboNameAsync(ten, id))
        {
            throw new InvalidOperationException($"Combo \"{ten}\" đã tồn tại.");
        }

        var mergedItems = ValidateAndMergeComboItems(request.ChiTietCombos);
        var products = await _repository.GetSanPhamsByIdsAsync(mergedItems.Select(x => x.SanPhamId));
        if (products.Count != mergedItems.Count)
        {
            throw new KeyNotFoundException("Một hoặc nhiều sản phẩm trong combo không tồn tại.");
        }

        entity.TenCombo = ten;
        entity.MoTa = string.IsNullOrWhiteSpace(request.MoTa)
            ? BuildComboDescription(mergedItems, products)
            : request.MoTa.Trim();
        entity.HinhAnh = string.IsNullOrWhiteSpace(request.HinhAnh) ? null : request.HinhAnh.Trim();
        entity.GiaCombo = request.GiaCombo;
        entity.TrangThai = request.TrangThai;

        await _repository.SaveChangesAsync();

        var newDetails = mergedItems.Select(item => new ChiTietCombo
        {
            ComboId = entity.ComboId,
            SanPhamId = item.SanPhamId,
            SoLuong = item.SoLuong
        }).ToList();

        await _repository.ReplaceComboItemsAsync(entity, newDetails);

        var reloaded = await _repository.GetComboByIdAsync(id) ?? entity;
        return MapComboToDto(reloaded);
    }

    public async Task<ComboDto> UpdateComboTrangThaiAsync(int id, bool trangThai)
    {
        var entity = await _repository.GetComboByIdAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy combo.");

        entity.TrangThai = trangThai;
        await _repository.SaveChangesAsync();
        return MapComboToDto(entity);
    }

    public async Task DeleteComboAsync(int id)
    {
        var entity = await _repository.GetComboByIdAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy combo.");

        if (entity.ChiTietDonHangs.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể xóa combo \"{entity.TenCombo}\" vì đã có trong lịch sử đơn hàng. Hãy chuyển trạng thái sang \"Tạm hết\".");
        }

        await _repository.DeleteComboAsync(entity);
    }

    // ==================== HELPERS ====================

    private static string NormalizeLoaiSanPham(string loai)
    {
        var cleaned = loai.Trim().ToLowerInvariant();
        return cleaned switch
        {
            "bap" or "bắp" or "bắp rang" => "Bap",
            "nuoc" or "nước" or "nước uống" => "Nuoc",
            "do an" or "đồ ăn" or "đồ ăn nhẹ" => "Do an",
            "qua uu dai" or "quà ưu đãi" or "qua tang" or "quà tặng" or "qua" => "Qua uu dai",
            "khac" or "khác" => "Khac",
            _ => throw new ArgumentException("Loại sản phẩm không hợp lệ (chỉ chấp nhận: Bap, Nuoc, Do an, Qua uu dai, Khac).")
        };
    }

    private static List<ComboThanhPhanInputDto> ValidateAndMergeComboItems(List<ComboThanhPhanInputDto>? items)
    {
        if (items == null || items.Count == 0)
        {
            throw new ArgumentException("Vui lòng chọn ít nhất 1 sản phẩm thành phần cho combo.");
        }

        var merged = new Dictionary<int, int>();
        foreach (var item in items)
        {
            if (item.SanPhamId <= 0)
            {
                throw new ArgumentException("Sản phẩm trong combo không hợp lệ.");
            }
            if (item.SoLuong <= 0)
            {
                throw new ArgumentException("Số lượng mỗi sản phẩm trong combo phải lớn hơn 0.");
            }

            merged[item.SanPhamId] = merged.TryGetValue(item.SanPhamId, out var current)
                ? current + item.SoLuong
                : item.SoLuong;
        }

        return merged.Select(kv => new ComboThanhPhanInputDto
        {
            SanPhamId = kv.Key,
            SoLuong = kv.Value
        }).ToList();
    }

    private static string BuildComboDescription(
        List<ComboThanhPhanInputDto> items,
        List<SanPham> products)
    {
        var lookup = products.ToDictionary(p => p.SanPhamId, p => p.TenSanPham);
        var parts = items.Select(i => $"{i.SoLuong} {lookup.GetValueOrDefault(i.SanPhamId, "Sản phẩm")}");
        return string.Join(" + ", parts);
    }

    private static IEnumerable<ChiTietDonHang> PaidOrderItems(ICollection<ChiTietDonHang> orderItems)
    {
        return orderItems.Where(ct =>
            ct.DonHang != null &&
            string.Equals(ct.DonHang.TrangThai, "Da thanh toan", StringComparison.OrdinalIgnoreCase));
    }

    private static int CountValidSoldQuantity(ICollection<ChiTietDonHang> orderItems)
        => PaidOrderItems(orderItems).Sum(ct => ct.SoLuong);

    private static decimal SumPaidRevenue(ICollection<ChiTietDonHang> orderItems)
        => PaidOrderItems(orderItems).Sum(ct => ct.ThanhTien);

    private static int CountPaidOrders(ICollection<ChiTietDonHang> orderItems)
        => PaidOrderItems(orderItems).Select(ct => ct.DonHangId).Distinct().Count();

    private static SanPhamDto MapSanPhamToDto(SanPham s)
    {
        return new SanPhamDto
        {
            SanPhamId = s.SanPhamId,
            TenSanPham = s.TenSanPham,
            LoaiSanPham = s.LoaiSanPham,
            MoTa = s.MoTa,
            HinhAnh = s.HinhAnh,
            DonGia = s.DonGia,
            SoLuongTon = s.SoLuongTon,
            TrangThai = s.TrangThai,
            SoLuongDaBan = CountValidSoldQuantity(s.ChiTietDonHangs),
            TongDoanhThu = SumPaidRevenue(s.ChiTietDonHangs),
            SoDonHang = CountPaidOrders(s.ChiTietDonHangs),
            SoComboSuDung = s.ChiTietCombos.Count
        };
    }

    private static ComboDto MapComboToDto(Combo c)
    {
        var details = c.ChiTietCombos
            .Where(ct => ct.SanPham != null)
            .Select(ct => new ComboThanhPhanDto
            {
                SanPhamId = ct.SanPhamId,
                TenSanPham = ct.SanPham.TenSanPham,
                LoaiSanPham = ct.SanPham.LoaiSanPham,
                DonGia = ct.SanPham.DonGia,
                SoLuong = ct.SoLuong,
                HinhAnh = ct.SanPham.HinhAnh
            })
            .OrderBy(d => d.SanPhamId)
            .ToList();

        var giaGoc = details.Sum(d => d.DonGia * d.SoLuong);

        return new ComboDto
        {
            ComboId = c.ComboId,
            TenCombo = c.TenCombo,
            MoTa = c.MoTa,
            HinhAnh = c.HinhAnh,
            GiaCombo = c.GiaCombo,
            GiaGoc = giaGoc,
            TrangThai = c.TrangThai,
            SoLuongDaBan = CountValidSoldQuantity(c.ChiTietDonHangs),
            TongDoanhThu = SumPaidRevenue(c.ChiTietDonHangs),
            SoDonHang = CountPaidOrders(c.ChiTietDonHangs),
            ChiTietCombos = details
        };
    }
}
