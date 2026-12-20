using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IPhongChieuService
{
    Task<List<PhongChieuDto>> GetAllAsync(string? search = null, bool? trangThai = null);
    Task<List<LoaiGheDto>> GetLoaiGhesAsync();
    Task<PhongChieuSeatMapDto?> GetSeatMapAsync(int id);
    Task<PhongChieuSeatMapDto> CreateAsync(CreateUpdatePhongChieuDto request);
    Task<PhongChieuSeatMapDto> UpdateAsync(int id, CreateUpdatePhongChieuDto request);
    Task<PhongChieuSeatMapDto> UpdateSeatMapAsync(int id, UpdateSeatMapRequestDto request);
    Task DeleteAsync(int id);
}
