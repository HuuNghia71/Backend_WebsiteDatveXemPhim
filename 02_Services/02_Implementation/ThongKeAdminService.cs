using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class ThongKeAdminService : IThongKeAdminService
{
    private readonly IThongKeAdminRepository _repository;

    public ThongKeAdminService(IThongKeAdminRepository repository)
    {
        _repository = repository;
    }

    public Task<ThongKeDoanhThuOverviewDto> GetDoanhThuOverviewAsync(
        string? period,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var normalized = string.IsNullOrWhiteSpace(period) ? "30d" : period.Trim().ToLowerInvariant();
        if (normalized == "custom" && (!fromDate.HasValue || !toDate.HasValue))
        {
            throw new ArgumentException("Vui lòng chọn đầy đủ Từ ngày và Đến ngày.");
        }

        return _repository.GetDoanhThuOverviewAsync(normalized, fromDate, toDate);
    }
}
