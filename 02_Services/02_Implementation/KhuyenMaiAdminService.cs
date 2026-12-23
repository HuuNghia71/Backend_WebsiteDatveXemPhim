using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class KhuyenMaiAdminService : IKhuyenMaiAdminService
{
    private readonly IKhuyenMaiAdminRepository _repository;

    public KhuyenMaiAdminService(IKhuyenMaiAdminRepository repository)
    {
        _repository = repository;
    }

    public Task<KhuyenMaiAdminOverviewDto> GetOverviewAsync()
        => _repository.GetOverviewAsync();

    public Task<KhuyenMaiAdminItemDto?> GetByIdAsync(int id)
        => _repository.GetByIdAsync(id);

    public Task<KhuyenMaiAdminItemDto> CreateAsync(CreateUpdateKhuyenMaiDto request)
        => _repository.CreateAsync(request);

    public Task<KhuyenMaiAdminItemDto> UpdateAsync(int id, CreateUpdateKhuyenMaiDto request)
        => _repository.UpdateAsync(id, request);

    public Task<KhuyenMaiAdminItemDto> ToggleStatusAsync(int id, bool trangThai)
        => _repository.ToggleStatusAsync(id, trangThai);

    public Task DeleteAsync(int id)
        => _repository.DeleteAsync(id);
}
