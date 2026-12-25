using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._01_Interface;

public interface IThongKeAdminService
{
    Task<ThongKeDoanhThuOverviewDto> GetDoanhThuOverviewAsync(
        string? period,
        DateTime? fromDate,
        DateTime? toDate);
}
