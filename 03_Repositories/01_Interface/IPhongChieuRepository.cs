using Backend_WebsiteDatveXemPhim.Models;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IPhongChieuRepository
{
    Task<List<PhongChieu>> GetAllWithDetailsAsync(string? search = null, bool? trangThai = null);
    Task<PhongChieu?> GetByIdWithSeatsAsync(int id);
    Task<bool> ExistsByTenPhongAsync(string tenPhong, int? excludeId = null);
    Task<List<LoaiGhe>> EnsureAndGetLoaiGhesAsync();
    Task<PhongChieu> AddAsync(PhongChieu entity);
    void RemoveSeats(IEnumerable<Ghe> seats);
    Task SaveChangesAsync();
    Task ExecuteInTransactionAsync(Func<Task> action);
    Task DeleteWithSeatsAsync(PhongChieu entity);
}
