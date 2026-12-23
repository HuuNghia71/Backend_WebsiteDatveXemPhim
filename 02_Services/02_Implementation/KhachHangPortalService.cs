using System.Text.RegularExpressions;
using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class KhachHangPortalService : IKhachHangPortalService
{
    private readonly IKhachHangPortalRepository _repository;

    public KhachHangPortalService(IKhachHangPortalRepository repository)
    {
        _repository = repository;
    }

    public Task<KhachHangOverviewDto> GetOverviewAsync(int taiKhoanId)
    {
        return _repository.GetOverviewAsync(taiKhoanId);
    }

    public Task<KhachHangProfileDto> UpdateProfileAsync(int taiKhoanId, UpdateKhachHangProfileRequestDto request)
    {
        var hoTen = (request.HoTen ?? string.Empty).Trim();
        if (hoTen.Length < 2)
        {
            throw new ArgumentException("Họ và tên phải có ít nhất 2 ký tự.");
        }

        if (!string.IsNullOrWhiteSpace(request.SoDienThoai))
        {
            var cleanedPhone = Regex.Replace(request.SoDienThoai.Trim(), @"[\s.\-]", "");
            if (!Regex.IsMatch(cleanedPhone, @"^(0|\+84)[35789]\d{8}$"))
            {
                throw new ArgumentException("Số điện thoại không hợp lệ (VD: 0901234567).");
            }
            request.SoDienThoai = cleanedPhone;
        }

        if (request.NgaySinh.HasValue && request.NgaySinh.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            throw new ArgumentException("Ngày sinh không được lớn hơn ngày hiện tại.");
        }

        return _repository.UpdateProfileAsync(taiKhoanId, request);
    }

    public Task ChangePasswordAsync(int taiKhoanId, ChangePasswordRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.MatKhauCu))
        {
            throw new ArgumentException("Vui lòng nhập mật khẩu hiện tại.");
        }

        if (string.IsNullOrWhiteSpace(request.MatKhauMoi) || request.MatKhauMoi.Length < 6)
        {
            throw new ArgumentException("Mật khẩu mới phải có tối thiểu 6 ký tự.");
        }

        if (request.MatKhauMoi != request.XacNhanMatKhauMoi)
        {
            throw new ArgumentException("Xác nhận mật khẩu mới không trùng khớp.");
        }

        if (request.MatKhauCu == request.MatKhauMoi)
        {
            throw new ArgumentException("Mật khẩu mới phải khác mật khẩu hiện tại.");
        }

        return _repository.ChangePasswordAsync(taiKhoanId, request.MatKhauCu, request.MatKhauMoi);
    }

    public Task<(KhachHangOrderItemDto Order, int? BroadcastSuatChieuId)> CancelOwnOrderAsync(int taiKhoanId, int donHangId)
    {
        if (donHangId <= 0)
        {
            throw new ArgumentException("Mã đơn hàng không hợp lệ.");
        }
        return _repository.CancelOwnOrderAsync(taiKhoanId, donHangId);
    }

    public Task<KhachHangReviewItemDto> UpsertReviewAsync(int taiKhoanId, UpsertDanhGiaRequestDto request)
    {
        if (request.PhimId <= 0)
        {
            throw new ArgumentException("Phim không hợp lệ.");
        }

        if (request.SoSao < 1 || request.SoSao > 5)
        {
            throw new ArgumentException("Số sao đánh giá phải từ 1 đến 5.");
        }

        var comment = (request.NoiDung ?? string.Empty).Trim();
        if (comment.Length < 5)
        {
            throw new ArgumentException("Vui lòng nhập nhận xét tối thiểu 5 ký tự.");
        }

        request.NoiDung = comment;
        return _repository.UpsertReviewAsync(taiKhoanId, request);
    }

    public Task DeleteReviewAsync(int taiKhoanId, int danhGiaId)
    {
        if (danhGiaId <= 0)
        {
            throw new ArgumentException("Mã đánh giá không hợp lệ.");
        }
        return _repository.DeleteReviewAsync(taiKhoanId, danhGiaId);
    }
}
