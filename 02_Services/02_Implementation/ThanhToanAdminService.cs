using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class ThanhToanAdminService : IThanhToanAdminService
{
    private readonly IThanhToanAdminRepository _repository;

    public ThanhToanAdminService(IThanhToanAdminRepository repository)
    {
        _repository = repository;
    }

    public Task<AdminThanhToanResponseDto> GetReconciliationAsync(
        string? search,
        string? trangThai,
        string? phuongThuc,
        DateOnly? tuNgay,
        DateOnly? denNgay,
        bool chiLech)
    {
        return _repository.GetReconciliationAsync(search, trangThai, phuongThuc, tuNgay, denNgay, chiLech);
    }
}
