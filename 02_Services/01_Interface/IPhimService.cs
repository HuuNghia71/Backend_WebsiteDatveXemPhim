using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IPhimService
{
    Task<PagedPhimResultDto> GetPagedAsync(
        string? search = null,
        string? trangThai = null,
        int? theLoaiId = null,
        int page = 1,
        int pageSize = 9);
    Task<PhimDto?> GetByIdAsync(int id);
    Task<List<PhimDto>> GetFeaturedAsync(int top = 3);
    Task<PhimSuatChieuTheoNgayDto> GetSuatChieusByDateAsync(int phimId, DateOnly? ngay = null);
    Task<List<PhimDanhGiaDto>> GetDanhGiasAsync(int phimId);
    Task<PhimDto> CreateAsync(CreateUpdatePhimDto request);
    Task<PhimDto> UpdateAsync(int id, CreateUpdatePhimDto request);
    Task DeleteAsync(int id);
}
