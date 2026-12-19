using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IPhimRepository
{
    Task<List<Phim>> GetAllWithDetailsAsync(string? search = null, string? trangThai = null, int? theLoaiId = null);
    Task<Phim?> GetByIdWithDetailsAsync(int id);
    Task<List<SuatChieu>> GetSuatChieusByPhimAndDateAsync(int phimId, DateOnly ngay);
    Task<List<DanhGium>> GetDanhGiasByPhimIdAsync(int phimId);
    Task<List<TheLoai>> GetTheLoaisByIdsAsync(List<int> ids);
    Task<Phim> AddAsync(Phim entity);
    Task UpdateAsync(Phim entity);
    Task DeleteAsync(Phim entity);
}
