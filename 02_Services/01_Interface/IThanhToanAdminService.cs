using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IThanhToanAdminService
{
    Task<AdminThanhToanResponseDto> GetReconciliationAsync(
        string? search,
        string? trangThai,
        string? phuongThuc,
        DateOnly? tuNgay,
        DateOnly? denNgay,
        bool chiLech);
}
