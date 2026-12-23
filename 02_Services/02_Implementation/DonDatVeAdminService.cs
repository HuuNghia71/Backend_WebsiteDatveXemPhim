using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class DonDatVeAdminService : IDonDatVeAdminService
{
    private readonly IDonDatVeAdminRepository _repository;

    public DonDatVeAdminService(IDonDatVeAdminRepository repository)
    {
        _repository = repository;
    }

    public Task<AdminDonDatVeListResponseDto> GetAllAsync(string? search, string? trangThai, DateOnly? ngay)
    {
        return _repository.GetAllAsync(search, trangThai, ngay);
    }

    public Task<AdminDonDatVeItemDto?> GetByIdAsync(int donHangId)
    {
        if (donHangId <= 0) return Task.FromResult<AdminDonDatVeItemDto?>(null);
        return _repository.GetByIdAsync(donHangId);
    }

    public Task<AdminDonDatVeItemDto> CheckInAsync(int donHangId, int? veId, bool forceOverride = false)
    {
        if (donHangId <= 0)
        {
            throw new ArgumentException("Mã đơn hàng không hợp lệ.");
        }
        return _repository.CheckInAsync(donHangId, veId, forceOverride);
    }

    public Task<(AdminDonDatVeItemDto Order, int? BroadcastSuatChieuId)> CancelOrderAsync(int donHangId)
    {
        if (donHangId <= 0)
        {
            throw new ArgumentException("Mã đơn hàng không hợp lệ.");
        }
        return _repository.CancelOrderAsync(donHangId);
    }
}
