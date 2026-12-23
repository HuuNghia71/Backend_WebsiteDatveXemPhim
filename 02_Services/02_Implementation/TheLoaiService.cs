using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Backend_WebsiteDatveXemPhim.Models;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class TheLoaiService : ITheLoaiService
{
    private readonly ITheLoaiRepository _theLoaiRepository;

    public TheLoaiService(ITheLoaiRepository theLoaiRepository)
    {
        _theLoaiRepository = theLoaiRepository;
    }

    public async Task<List<TheLoaiDto>> GetAllAsync(string? search = null, bool? trangThai = null)
    {
        var list = await _theLoaiRepository.GetAllWithPhimsAsync(search, trangThai);
        return list.Select(MapToDto).ToList();
    }

    public async Task<TheLoaiSummaryDto> GetSummaryAsync()
    {
        var all = await _theLoaiRepository.GetAllWithPhimsAsync();
        var topGenre = all
            .OrderByDescending(t => t.Phims.Count)
            .ThenBy(t => t.TheLoaiId)
            .FirstOrDefault();

        return new TheLoaiSummaryDto
        {
            TongSoTheLoai = all.Count,
            DangHienThi = all.Count(t => t.TrangThai),
            TheLoaiNhieuPhimNhatTen = topGenre?.TenTheLoai,
            TheLoaiNhieuPhimNhatSoPhim = topGenre?.Phims.Count ?? 0
        };
    }

    public async Task<TheLoaiDto?> GetByIdAsync(int id)
    {
        var entity = await _theLoaiRepository.GetByIdWithPhimsAsync(id);
        return entity == null ? null : MapToDto(entity);
    }

    public async Task<TheLoaiDto> CreateAsync(CreateUpdateTheLoaiDto request)
    {
        var ten = request.TenTheLoai.Trim();
        var slug = NormalizeSlug(string.IsNullOrWhiteSpace(request.Slug) ? ten : request.Slug);

        if (await _theLoaiRepository.ExistsByTenAsync(ten))
        {
            throw new InvalidOperationException($"Thể loại \"{ten}\" đã tồn tại.");
        }

        if (!string.IsNullOrEmpty(slug) && await _theLoaiRepository.ExistsBySlugAsync(slug))
        {
            throw new InvalidOperationException($"Đường dẫn (slug) \"{slug}\" đã được sử dụng.");
        }

        var entity = new TheLoai
        {
            TenTheLoai = ten,
            Slug = slug,
            MoTa = string.IsNullOrWhiteSpace(request.MoTa) ? null : request.MoTa.Trim(),
            TrangThai = request.TrangThai
        };

        var created = await _theLoaiRepository.AddAsync(entity);
        return MapToDto(created);
    }

    public async Task<TheLoaiDto> UpdateAsync(int id, CreateUpdateTheLoaiDto request)
    {
        var entity = await _theLoaiRepository.GetByIdWithPhimsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy thể loại.");

        var ten = request.TenTheLoai.Trim();
        var slug = NormalizeSlug(string.IsNullOrWhiteSpace(request.Slug) ? ten : request.Slug);

        if (await _theLoaiRepository.ExistsByTenAsync(ten, excludeId: id))
        {
            throw new InvalidOperationException($"Thể loại \"{ten}\" đã tồn tại.");
        }

        if (!string.IsNullOrEmpty(slug) && await _theLoaiRepository.ExistsBySlugAsync(slug, excludeId: id))
        {
            throw new InvalidOperationException($"Đường dẫn (slug) \"{slug}\" đã được sử dụng.");
        }

        if (entity.TrangThai && !request.TrangThai)
        {
            ValidateCanHideGenre(entity);
        }

        entity.TenTheLoai = ten;
        entity.Slug = slug;
        entity.MoTa = string.IsNullOrWhiteSpace(request.MoTa) ? null : request.MoTa.Trim();
        entity.TrangThai = request.TrangThai;

        await _theLoaiRepository.UpdateAsync(entity);
        return MapToDto(entity);
    }

    public async Task<TheLoaiDto> UpdateStatusAsync(int id, bool trangThai)
    {
        var entity = await _theLoaiRepository.GetByIdWithPhimsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy thể loại.");

        if (entity.TrangThai && !trangThai)
        {
            ValidateCanHideGenre(entity);
        }

        entity.TrangThai = trangThai;
        await _theLoaiRepository.UpdateAsync(entity);
        return MapToDto(entity);
    }

    private static void ValidateCanHideGenre(TheLoai entity)
    {
        var soleActiveMovies = entity.Phims
            .Where(p =>
                !string.Equals(p.TrangThai, "Ngung chieu", StringComparison.OrdinalIgnoreCase) &&
                !p.TheLoais.Any(other => other.TheLoaiId != entity.TheLoaiId && other.TrangThai))
            .ToList();

        if (soleActiveMovies.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể ẩn thể loại \"{entity.TenTheLoai}\" vì đây là thể loại hiển thị duy nhất của {soleActiveMovies.Count} phim đang/sắp chiếu (ví dụ: \"{soleActiveMovies[0].TenPhim}\"). Vui lòng gán thêm thể loại khác cho phim trước.");
        }
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _theLoaiRepository.GetByIdWithPhimsAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy thể loại.");

        if (entity.Phims.Count > 0)
        {
            throw new InvalidOperationException(
                $"Không thể xóa thể loại \"{entity.TenTheLoai}\" vì đang có {entity.Phims.Count} phim liên kết. Vui lòng ẩn thể loại hoặc gỡ phim trước.");
        }

        await _theLoaiRepository.DeleteAsync(entity);
    }

    private static TheLoaiDto MapToDto(TheLoai entity)
    {
        var slug = string.IsNullOrWhiteSpace(entity.Slug)
            ? NormalizeSlug(entity.TenTheLoai)
            : entity.Slug;

        var posters = entity.Phims
            .Where(p => !string.IsNullOrWhiteSpace(p.Poster))
            .OrderByDescending(p => p.PhimId)
            .Select(p => p.Poster!)
            .Take(3)
            .ToList();

        return new TheLoaiDto
        {
            TheLoaiId = entity.TheLoaiId,
            TenTheLoai = entity.TenTheLoai,
            Slug = slug,
            MoTa = entity.MoTa,
            TrangThai = entity.TrangThai,
            SoLuongPhim = entity.Phims.Count,
            Posters = posters
        };
    }

    private static string NormalizeSlug(string input)
    {
        var trimmed = input.Trim().ToLowerInvariant()
            .Replace('đ', 'd');

        var normalized = trimmed.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in normalized)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (unicodeCategory != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }

        var ascii = sb.ToString().Normalize(NormalizationForm.FormC);
        var slug = Regex.Replace(ascii, @"[^a-z0-9]+", "-").Trim('-');
        return slug;
    }
}
