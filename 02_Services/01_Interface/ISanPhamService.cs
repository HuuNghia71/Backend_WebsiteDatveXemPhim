using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface ISanPhamService
{
    // SanPham
    Task<List<SanPhamDto>> GetAllSanPhamsAsync(string? search = null, string? loai = null, bool? trangThai = null);
    Task<SanPhamDto?> GetSanPhamByIdAsync(int id);
    Task<SanPhamDto> CreateSanPhamAsync(CreateUpdateSanPhamDto request);
    Task<SanPhamDto> UpdateSanPhamAsync(int id, CreateUpdateSanPhamDto request);
    Task<SanPhamDto> UpdateSanPhamTrangThaiAsync(int id, bool trangThai);
    Task DeleteSanPhamAsync(int id);

    // Combo    
    Task<List<ComboDto>> GetAllCombosAsync(string? search = null, bool? trangThai = null);
    Task<ComboDto?> GetComboByIdAsync(int id);
    Task<ComboDto> CreateComboAsync(CreateUpdateComboDto request);
    Task<ComboDto> UpdateComboAsync(int id, CreateUpdateComboDto request);
    Task<ComboDto> UpdateComboTrangThaiAsync(int id, bool trangThai);
    Task DeleteComboAsync(int id);
}
