using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface ISuatChieuService
{
    Task<List<SuatChieuDetailDto>> GetAllAsync(
        string? search = null,
        DateOnly? ngay = null,
        int? phongChieuId = null,
        int? phimId = null,
        string? trangThai = null);
    Task<SuatChieuDetailDto?> GetByIdAsync(int id);
    Task<SuatChieuSeatMapDto?> GetSeatMapAsync(int id);
    Task<CheckSuatChieuConflictResponseDto> CheckConflictAsync(CheckSuatChieuConflictRequestDto request);
    Task<SuatChieuDetailDto> CreateAsync(CreateUpdateSuatChieuDto request);
    Task<SuatChieuDetailDto> UpdateAsync(int id, CreateUpdateSuatChieuDto request);
    Task DeleteAsync(int id);
}
