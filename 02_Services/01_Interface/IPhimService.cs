using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IPhimService
{
    Task<List<PhimDto>> GetAllAsync(string? search = null, string? trangThai = null, int? theLoaiId = null);
    Task<PhimDto?> GetByIdAsync(int id);
    Task<PhimSuatChieuTheoNgayDto> GetSuatChieusByDateAsync(int phimId, DateOnly? ngay = null);
    Task<List<PhimDanhGiaDto>> GetDanhGiasAsync(int phimId);
    Task<PhimDto> CreateAsync(CreateUpdatePhimDto request);
    Task<PhimDto> UpdateAsync(int id, CreateUpdatePhimDto request);
    Task DeleteAsync(int id);
}
