using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface ISuatChieuRepository
{
    Task<List<SuatChieu>> GetAllWithDetailsAsync(
        string? search = null,
        DateOnly? ngay = null,
        int? phongChieuId = null,
        int? phimId = null,
        string? trangThai = null);
    Task<SuatChieu?> GetByIdWithDetailsAsync(int id);
    Task<SuatChieu?> GetByIdWithSeatMapAsync(int id);
    Task<List<SuatChieu>> GetRoomShowtimesAroundDateAsync(int phongChieuId, DateTime centerDate, int? excludeSuatChieuId = null);
    Task<Phim?> GetPhimByIdAsync(int phimId);
    Task<PhongChieu?> GetPhongChieuByIdAsync(int phongChieuId);
    Task<List<LoaiGhe>> GetLoaiGhesAsync();
    Task<SuatChieu> AddAsync(SuatChieu entity);
    Task SaveChangesAsync();
    Task DeleteAsync(SuatChieu entity);
}
