using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface ITheLoaiService
{
    Task<List<TheLoaiDto>> GetAllAsync(string? search = null, bool? trangThai = null);
    Task<TheLoaiSummaryDto> GetSummaryAsync();
    Task<TheLoaiDto?> GetByIdAsync(int id);
    Task<TheLoaiDto> CreateAsync(CreateUpdateTheLoaiDto request);
    Task<TheLoaiDto> UpdateAsync(int id, CreateUpdateTheLoaiDto request);
    Task<TheLoaiDto> UpdateStatusAsync(int id, bool trangThai);
    Task DeleteAsync(int id);
}
