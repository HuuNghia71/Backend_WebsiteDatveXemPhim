using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IThanhToanAdminRepository
{
    Task<AdminThanhToanResponseDto> GetReconciliationAsync(
        string? search,
        string? trangThai,
        string? phuongThuc,
        DateOnly? tuNgay,
        DateOnly? denNgay,
        bool chiLech);
}
