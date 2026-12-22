using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class GiuGheService : IGiuGheService
{
    private const int DefaultHoldMinutes = 5;
    private const int MaxSeatsPerOrder = 8;
    private readonly IGiuGheRepository _giuGheRepository;

    public GiuGheService(IGiuGheRepository giuGheRepository)
    {
        _giuGheRepository = giuGheRepository;
    }

    public async Task<GiuGheResponseDto> HoldSeatsAsync(CreateGiuGheRequestDto request, int? taiKhoanId = null)
    {
        if (request.SuatChieuId <= 0)
        {
            throw new ArgumentException("Suất chiếu không hợp lệ.");
        }

        var distinctSeatIds = (request.GheIds ?? new List<int>())
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        if (distinctSeatIds.Count == 0)
        {
            throw new ArgumentException("Vui lòng chọn ít nhất 1 ghế để giữ chỗ.");
        }

        if (distinctSeatIds.Count > MaxSeatsPerOrder)
        {
            throw new ArgumentException($"Bạn chỉ có thể giữ tối đa {MaxSeatsPerOrder} ghế trong một đơn đặt vé.");
        }

        return await _giuGheRepository.HoldSeatsAsync(
            request.SuatChieuId,
            distinctSeatIds,
            taiKhoanId,
            request.ExistingDonHangId,
            DefaultHoldMinutes);
    }

    public Task<GiuGheStatusDto?> GetHoldStatusAsync(int donHangId)
    {
        if (donHangId <= 0)
        {
            return Task.FromResult<GiuGheStatusDto?>(null);
        }

        return _giuGheRepository.GetHoldStatusAsync(donHangId);
    }

    public Task<ReleaseGiuGheResponseDto> ReleaseHoldAsync(int donHangId)
    {
        if (donHangId <= 0)
        {
            return Task.FromResult(new ReleaseGiuGheResponseDto
            {
                DonHangId = donHangId,
                SoGheDaNha = 0,
                Message = "Mã đơn giữ ghế không hợp lệ."
            });
        }

        return _giuGheRepository.ReleaseHoldAsync(donHangId);
    }

    public Task<CleanupExpiredHoldsResultDto> CleanupExpiredHoldsAsync(int? suatChieuId = null)
    {
        return _giuGheRepository.CleanupExpiredHoldsAsync(suatChieuId);
    }
}
