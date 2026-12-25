using System.Text.RegularExpressions;
using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class KhachHangAdminService : IKhachHangAdminService
{
    private static readonly Regex PhoneRegex = new(@"^[0-9+\-\s]{9,15}$", RegexOptions.Compiled);
    private readonly IKhachHangAdminRepository _repository;

    public KhachHangAdminService(IKhachHangAdminRepository repository)
    {
        _repository = repository;
    }

    public Task<KhachHangAdminOverviewDto> GetOverviewAsync()
        => _repository.GetOverviewAsync();

    public Task<KhachHangAdminDetailDto?> GetDetailByIdAsync(int khachHangId)
        => _repository.GetDetailByIdAsync(khachHangId);

    public Task<KhachHangAdminItemDto> UpdateAsync(int khachHangId, UpdateKhachHangAdminRequestDto request)
    {
        if (request == null)
        {
            throw new ArgumentException("Dữ liệu cập nhật không hợp lệ.");
        }

        var fullName = (request.HoTen ?? string.Empty).Trim();
        if (fullName.Length < 2 || fullName.Length > 100)
        {
            throw new ArgumentException("Họ tên khách hàng phải từ 2 đến 100 ký tự.");
        }

        if (!string.IsNullOrWhiteSpace(request.SoDienThoai) && !PhoneRegex.IsMatch(request.SoDienThoai.Trim()))
        {
            throw new ArgumentException("Số điện thoại không hợp lệ (cần từ 9 đến 15 chữ số).");
        }

        if (request.NgaySinh.HasValue)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (request.NgaySinh.Value > today)
            {
                throw new ArgumentException("Ngày sinh không thể lớn hơn ngày hiện tại.");
            }
            if (request.NgaySinh.Value < today.AddYears(-120))
            {
                throw new ArgumentException("Ngày sinh không hợp lệ.");
            }
        }

        if (!string.IsNullOrWhiteSpace(request.DiaChi) && request.DiaChi.Trim().Length > 255)
        {
            throw new ArgumentException("Địa chỉ không được vượt quá 255 ký tự.");
        }

        return _repository.UpdateAsync(khachHangId, request);
    }

    public Task<KhachHangAdminItemDto> ToggleStatusAsync(int khachHangId, bool trangThai)
        => _repository.ToggleStatusAsync(khachHangId, trangThai);

    public Task ResetPasswordAsync(int khachHangId, ResetKhachHangPasswordDto request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.MatKhauMoi))
        {
            throw new ArgumentException("Vui lòng nhập mật khẩu mới.");
        }

        var newPass = request.MatKhauMoi.Trim();
        if (newPass.Length < 6 || newPass.Length > 100)
        {
            throw new ArgumentException("Mật khẩu mới phải có từ 6 đến 100 ký tự.");
        }

        return _repository.ResetPasswordAsync(khachHangId, newPass);
    }
}
