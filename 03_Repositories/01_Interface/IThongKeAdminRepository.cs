using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;

public interface IThongKeAdminRepository
{
    Task<ThongKeDoanhThuOverviewDto> GetDoanhThuOverviewAsync(
        string period,
        DateTime? fromDate,
        DateTime? toDate);
}
