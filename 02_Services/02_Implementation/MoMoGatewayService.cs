using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Backend_WebsiteDatveXemPhim._04_DOT;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

public class MoMoCreateResult
{
    public bool Success { get; set; }
    public string? PayUrl { get; set; }
    public string? QrCodeUrl { get; set; }
    public string? Message { get; set; }
}

public class MoMoGatewayService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly ILogger<MoMoGatewayService> _logger;

    public MoMoGatewayService(
        HttpClient httpClient,
        IConfiguration config,
        ILogger<MoMoGatewayService> logger)
    {
        _httpClient = httpClient;
        _config = config;
        _logger = logger;
    }

    private string PartnerCode => _config["MoMo:PartnerCode"] ?? "MOMO";
    private string AccessKey => _config["MoMo:AccessKey"] ?? "F8BBA842ECF85";
    private string SecretKey => _config["MoMo:SecretKey"] ?? "K951B6PE1waDMi640xX08PD3vg6EkVlz";
    private string CreateEndpoint => _config["MoMo:CreateEndpoint"] ?? "https://test-payment.momo.vn/v2/gateway/api/create";
    private string RedirectUrl => _config["MoMo:RedirectUrl"] ?? "http://localhost:4200/thanh-toan/ket-qua";
    private string IpnUrl => _config["MoMo:IpnUrl"] ?? "https://localhost:7015/api/thanh-toan/momo-ipn";
    private string PreferredRequestType => _config["MoMo:RequestType"] ?? "payWithMethod";

    /// <summary>
    /// Gọi MoMo Sandbox API v2 (/v2/gateway/api/create) có chữ ký HMAC-SHA256.
    /// Tự động thử payWithMethod (hỗ trợ cả QR & Thẻ test trên web) và fallback sang captureWallet nếu cần.
    /// </summary>
    public async Task<MoMoCreateResult> CreatePaymentAsync(
        int donHangId,
        string maDonHang,
        string maGiaoDich,
        long amount,
        string tenPhim)
    {
        var extraPayload = JsonSerializer.Serialize(new { donHangId, maDonHang });
        var extraData = Convert.ToBase64String(Encoding.UTF8.GetBytes(extraPayload));
        var orderInfo = $"Thanh toan ve Aura Cinema - {maDonHang}";
        if (orderInfo.Length > 150) orderInfo = orderInfo[..150];

        var firstTry = await SendCreateRequestAsync(maGiaoDich, amount, orderInfo, extraData, PreferredRequestType);
        if (firstTry.Success)
        {
            return firstTry;
        }

        // Nếu tài khoản test chỉ mở captureWallet -> thử lại 1 lần với captureWallet
        if (!string.Equals(PreferredRequestType, "captureWallet", StringComparison.OrdinalIgnoreCase))
        {
            var retry = await SendCreateRequestAsync(maGiaoDich, amount, orderInfo, extraData, "captureWallet");
            if (retry.Success)
            {
                return retry;
            }
        }

        return firstTry;
    }

    private async Task<MoMoCreateResult> SendCreateRequestAsync(
        string orderId,
        long amount,
        string orderInfo,
        string extraData,
        string requestType)
    {
        try
        {
            var requestId = orderId;
            var rawHash =
                $"accessKey={AccessKey}" +
                $"&amount={amount}" +
                $"&extraData={extraData}" +
                $"&ipnUrl={IpnUrl}" +
                $"&orderId={orderId}" +
                $"&orderInfo={orderInfo}" +
                $"&partnerCode={PartnerCode}" +
                $"&redirectUrl={RedirectUrl}" +
                $"&requestId={requestId}" +
                $"&requestType={requestType}";

            var signature = ComputeHmacSha256(rawHash, SecretKey);

            var payload = new
            {
                partnerCode = PartnerCode,
                partnerName = "AURA CINEMA",
                storeId = "AuraCinemaQ1",
                requestId,
                amount,
                orderId,
                orderInfo,
                redirectUrl = RedirectUrl,
                ipnUrl = IpnUrl,
                lang = "vi",
                extraData,
                requestType,
                autoCapture = true,
                signature
            };

            using var content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using var response = await _httpClient.PostAsync(CreateEndpoint, content);
            var body = await response.Content.ReadAsStringAsync();

            var parsed = JsonSerializer.Deserialize<MoMoApiResponse>(body, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (response.IsSuccessStatusCode && parsed != null && parsed.ResultCode == 0 && !string.IsNullOrWhiteSpace(parsed.PayUrl))
            {
                return new MoMoCreateResult
                {
                    Success = true,
                    PayUrl = parsed.PayUrl,
                    QrCodeUrl = parsed.QrCodeUrl,
                    Message = parsed.Message
                };
            }

            _logger.LogWarning("MoMo create failed ({RequestType}): Status={Status}, Body={Body}",
                requestType, response.StatusCode, body);

            return new MoMoCreateResult
            {
                Success = false,
                Message = parsed?.Message ?? $"MoMo trả về mã lỗi HTTP {(int)response.StatusCode}."
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không kết nối được cổng MoMo Sandbox.");
            return new MoMoCreateResult
            {
                Success = false,
                Message = "Không thể kết nối tới máy chủ MoMo Sandbox."
            };
        }
    }

    public bool VerifyCallbackSignature(MoMoCallbackRequestDto cb)
    {
        if (string.IsNullOrWhiteSpace(cb.Signature)) return false;

        var rawHash =
            $"accessKey={AccessKey}" +
            $"&amount={cb.Amount}" +
            $"&extraData={cb.ExtraData}" +
            $"&message={cb.Message}" +
            $"&orderId={cb.OrderId}" +
            $"&orderInfo={cb.OrderInfo}" +
            $"&orderType={cb.OrderType}" +
            $"&partnerCode={cb.PartnerCode}" +
            $"&payType={cb.PayType}" +
            $"&requestId={cb.RequestId}" +
            $"&responseTime={cb.ResponseTime}" +
            $"&resultCode={cb.ResultCode}" +
            $"&transId={cb.TransId}";

        var expected = ComputeHmacSha256(rawHash, SecretKey);
        return string.Equals(expected, cb.Signature, StringComparison.OrdinalIgnoreCase);
    }

    public static (int? DonHangId, string? MaDonHang) TryParseExtraData(string? extraData)
    {
        if (string.IsNullOrWhiteSpace(extraData)) return (null, null);
        try
        {
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(extraData));
            using var doc = JsonDocument.Parse(json);
            int? donHangId = doc.RootElement.TryGetProperty("donHangId", out var idEl) && idEl.TryGetInt32(out var id)
                ? id
                : null;
            string? maDonHang = doc.RootElement.TryGetProperty("maDonHang", out var codeEl)
                ? codeEl.GetString()
                : null;
            return (donHangId, maDonHang);
        }
        catch
        {
            return (null, null);
        }
    }

    private static string ComputeHmacSha256(string message, string secretKey)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secretKey);
        var messageBytes = Encoding.UTF8.GetBytes(message);
        using var hmac = new HMACSHA256(keyBytes);
        var hashBytes = hmac.ComputeHash(messageBytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private sealed class MoMoApiResponse
    {
        [JsonPropertyName("resultCode")]
        public int ResultCode { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("payUrl")]
        public string? PayUrl { get; set; }

        [JsonPropertyName("qrCodeUrl")]
        public string? QrCodeUrl { get; set; }
    }
}
