using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IPhimRepository
{
    Task<(List<Phim> Items, int TotalCount, int TotalAllCount)> GetPagedWithDetailsAsync(
        string? search = null,
        string? trangThai = null,
        int? theLoaiId = null,
        int page = 1,
        int pageSize = 9);
    Task<Phim?> GetByIdWithDetailsAsync(int id);
    Task<List<Phim>> GetFeaturedCandidatesAsync();
    Task<List<SuatChieu>> GetSuatChieusByPhimAndDateAsync(int phimId, DateOnly ngay);
    Task<List<DanhGium>> GetDanhGiasByPhimIdAsync(int phimId);
    Task<List<TheLoai>> GetTheLoaisByIdsAsync(List<int> ids);
    Task<Phim> AddAsync(Phim entity);
    Task UpdateAsync(Phim entity);
    Task DeleteAsync(Phim entity);
}
