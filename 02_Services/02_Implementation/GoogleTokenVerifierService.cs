using System.Net.Http.Headers;
using System.Text.Json;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public sealed record GoogleVerifiedUser(string Email, string FullName, bool EmailVerified);

public class GoogleTokenVerifierService
{
    private readonly HttpClient _httpClient;

    public GoogleTokenVerifierService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<GoogleVerifiedUser> VerifyAsync(GoogleAuthRequestDto request, string expectedClientId)
    {
        if (request == null ||
            (string.IsNullOrWhiteSpace(request.AccessToken) && string.IsNullOrWhiteSpace(request.IdToken)))
        {
            throw new ArgumentException("Thiếu mã xác thực từ Google.");
        }

        if (!string.IsNullOrWhiteSpace(request.IdToken))
        {
            return await VerifyIdTokenAsync(request.IdToken.Trim(), expectedClientId);
        }

        return await VerifyAccessTokenAsync(request.AccessToken!.Trim(), expectedClientId);
    }

    private async Task<GoogleVerifiedUser> VerifyIdTokenAsync(string idToken, string expectedClientId)
    {
        var url = $"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(idToken)}";
        using var response = await _httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            throw new UnauthorizedAccessException("Phiên xác thực Google không hợp lệ hoặc đã hết hạn. Vui lòng thử lại.");
        }

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        var root = doc.RootElement;

        var aud = GetString(root, "aud");
        var iss = GetString(root, "iss");

        if (!string.Equals(aud, expectedClientId, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("Google Client ID không khớp với cấu hình hệ thống.");
        }

        if (!string.Equals(iss, "https://accounts.google.com", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(iss, "accounts.google.com", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Nguồn phát hành token Google không hợp lệ.");
        }

        var email = GetString(root, "email")?.Trim().ToLowerInvariant();
        var emailVerified = GetBool(root, "email_verified");
        var name = GetString(root, "name")?.Trim();

        if (string.IsNullOrWhiteSpace(email) || !emailVerified)
        {
            throw new UnauthorizedAccessException("Tài khoản Google chưa xác minh địa chỉ email.");
        }

        var fallbackName = email.Split('@')[0];
        return new GoogleVerifiedUser(
            email,
            string.IsNullOrWhiteSpace(name) ? fallbackName : name,
            true);
    }

    private async Task<GoogleVerifiedUser> VerifyAccessTokenAsync(string accessToken, string expectedClientId)
    {
        // Bước 1: Kiểm tra tokeninfo để xác nhận access_token thuộc đúng Google OAuth ClientId của ứng dụng
        var tokenInfoUrl = $"https://oauth2.googleapis.com/tokeninfo?access_token={Uri.EscapeDataString(accessToken)}";
        using var tokenInfoResp = await _httpClient.GetAsync(tokenInfoUrl);

        if (!tokenInfoResp.IsSuccessStatusCode)
        {
            throw new UnauthorizedAccessException("Mã truy cập Google không hợp lệ hoặc đã hết hạn. Vui lòng thử lại.");
        }

        await using (var infoStream = await tokenInfoResp.Content.ReadAsStreamAsync())
        using (var infoDoc = await JsonDocument.ParseAsync(infoStream))
        {
            var infoRoot = infoDoc.RootElement;
            var aud = GetString(infoRoot, "aud");
            var azp = GetString(infoRoot, "azp");

            var clientMatched =
                string.Equals(aud, expectedClientId, StringComparison.Ordinal) ||
                string.Equals(azp, expectedClientId, StringComparison.Ordinal);

            if (!clientMatched)
            {
                throw new UnauthorizedAccessException("Mã truy cập Google không khớp với Client ID của ứng dụng.");
            }
        }

        // Bước 2: Gọi Google UserInfo API chính thức để lấy email và họ tên đã xác minh
        using var userReq = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v3/userinfo");
        userReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var userResp = await _httpClient.SendAsync(userReq);
        if (!userResp.IsSuccessStatusCode)
        {
            throw new UnauthorizedAccessException("Không thể lấy thông tin hồ sơ từ Google.");
        }

        await using var userStream = await userResp.Content.ReadAsStreamAsync();
        using var userDoc = await JsonDocument.ParseAsync(userStream);
        var userRoot = userDoc.RootElement;

        var email = GetString(userRoot, "email")?.Trim().ToLowerInvariant();
        var emailVerified = GetBool(userRoot, "email_verified");
        var name = GetString(userRoot, "name")?.Trim();

        if (string.IsNullOrWhiteSpace(email) || !emailVerified)
        {
            throw new UnauthorizedAccessException("Tài khoản Google chưa xác minh địa chỉ email.");
        }

        var fallbackName = email.Split('@')[0];
        return new GoogleVerifiedUser(
            email,
            string.IsNullOrWhiteSpace(name) ? fallbackName : name,
            true);
    }

    private static string? GetString(JsonElement root, string prop)
    {
        if (!root.TryGetProperty(prop, out var el)) return null;
        return el.ValueKind == JsonValueKind.String ? el.GetString() : el.ToString();
    }

    private static bool GetBool(JsonElement root, string prop)
    {
        if (!root.TryGetProperty(prop, out var el)) return false;
        if (el.ValueKind == JsonValueKind.True) return true;
        if (el.ValueKind == JsonValueKind.False) return false;
        if (el.ValueKind == JsonValueKind.String)
        {
            return bool.TryParse(el.GetString(), out var b) && b;
        }
        return false;
    }
}
