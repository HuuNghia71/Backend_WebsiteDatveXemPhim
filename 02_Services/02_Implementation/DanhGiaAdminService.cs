using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class DanhGiaAdminService : IDanhGiaAdminService
{
    private readonly IDanhGiaAdminRepository _repository;

    public DanhGiaAdminService(IDanhGiaAdminRepository repository)
    {
        _repository = repository;
    }

    public Task<DanhGiaAdminOverviewDto> GetOverviewAsync()
        => _repository.GetOverviewAsync();

    public Task<DanhGiaAdminItemDto> ToggleStatusAsync(int danhGiaId, bool trangThai)
        => _repository.ToggleStatusAsync(danhGiaId, trangThai);

    public Task<DanhGiaAdminItemDto> ReplyAsync(int danhGiaId, ReplyDanhGiaRequestDto request)
    {
        var content = request?.PhanHoiAdmin?.Trim();
        if (!string.IsNullOrEmpty(content) && content.Length > 1000)
        {
            throw new ArgumentException("Nội dung phản hồi không được vượt quá 1.000 ký tự.");
        }

        return _repository.ReplyAsync(danhGiaId, content);
    }

    public Task DeleteAsync(int danhGiaId)
        => _repository.DeleteAsync(danhGiaId);
}
