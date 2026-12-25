using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MeowPlace.Api.Models.DTOs;

namespace MeowPlace.Api.Services;

public interface IMidtransService
{
    bool IsConfigured { get; }
    bool IsProduction { get; }
    string ClientKey { get; }
    string SnapJsUrl { get; }
    Task<MidtransSnapResponse> CreateSnapTokenAsync(OrderDto order, string? finishUrl = null);
    Task<MidtransStatusResult?> GetTransactionStatusAsync(string orderId);
    bool VerifySignature(string orderId, string statusCode, string grossAmount, string signatureKey);
}

public class MidtransStatusResult
{
    public string TransactionStatus { get; set; } = string.Empty;
    public string? PaymentMethodLabel { get; set; }
}

public class MidtransSnapResponse
{
    public string Token { get; set; } = string.Empty;
    public string RedirectUrl { get; set; } = string.Empty;
}

public class MidtransService : IMidtransService
{
    private readonly HttpClient _httpClient;
    private readonly string _serverKey;

    public bool IsProduction { get; }
    public string ClientKey { get; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_serverKey) &&
        !string.IsNullOrWhiteSpace(ClientKey) &&
        !_serverKey.Contains("XXXX", StringComparison.OrdinalIgnoreCase) &&
        !ClientKey.Contains("XXXX", StringComparison.OrdinalIgnoreCase);

    public string SnapJsUrl => IsProduction
        ? "https://app.midtrans.com/snap/snap.js"
        : "https://app.sandbox.midtrans.com/snap/snap.js";

    private string SnapApiUrl => IsProduction
        ? "https://app.midtrans.com/snap/v1/transactions"
        : "https://app.sandbox.midtrans.com/snap/v1/transactions";

    private string CoreApiBaseUrl => IsProduction
        ? "https://api.midtrans.com/v2"
        : "https://api.sandbox.midtrans.com/v2";

    public MidtransService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        IsProduction = configuration.GetValue<bool>("Midtrans:IsProduction");
        _serverKey = configuration["Midtrans:ServerKey"] ?? string.Empty;
        ClientKey = configuration["Midtrans:ClientKey"] ?? string.Empty;
    }

    public async Task<MidtransSnapResponse> CreateSnapTokenAsync(OrderDto order, string? finishUrl = null)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("Midtrans ServerKey / ClientKey belum dikonfigurasi di appsettings.json.");
        }

        var authBytes = Encoding.ASCII.GetBytes($"{_serverKey}:");
        var authHeader = Convert.ToBase64String(authBytes);

        var items = order.Items.Select(i => new
        {
            id = i.ProductId,
            price = (int)Math.Round(i.Product?.Price ?? 0),
            quantity = i.Qty,
            name = Truncate(i.Product?.Name ?? i.ProductId, 50)
        }).ToList();

        if (order.ShippingFee > 0)
        {
            items.Add(new
            {
                id = "SHIPPING",
                price = (int)Math.Round(order.ShippingFee),
                quantity = 1,
                name = Truncate($"Ongkir ({order.Courier})", 50)
            });
        }

        var grossAmount = items.Sum(i => i.price * i.quantity);

        var payload = new
        {
            transaction_details = new
            {
                order_id = order.Id,
                gross_amount = grossAmount
            },
            customer_details = new
            {
                first_name = order.CustomerName,
                email = order.Email,
                phone = order.Phone,
                shipping_address = new
                {
                    first_name = order.CustomerName,
                    phone = order.Phone,
                    address = order.Address
                }
            },
            item_details = items,
            callbacks = string.IsNullOrWhiteSpace(finishUrl) ? null : new
            {
                finish = finishUrl
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, SnapApiUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", authHeader);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Midtrans gagal membuat token ({(int)response.StatusCode}): {body}");
        }

        using var doc = JsonDocument.Parse(body);
        var token = doc.RootElement.TryGetProperty("token", out var tokenProp) ? tokenProp.GetString() ?? string.Empty : string.Empty;
        var redirectUrl = doc.RootElement.TryGetProperty("redirect_url", out var urlProp) ? urlProp.GetString() ?? string.Empty : string.Empty;

        return new MidtransSnapResponse
        {
            Token = token,
            RedirectUrl = redirectUrl
        };
    }

    public async Task<MidtransStatusResult?> GetTransactionStatusAsync(string orderId)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(orderId)) return null;

        var authBytes = Encoding.ASCII.GetBytes($"{_serverKey}:");
        var authHeader = Convert.ToBase64String(authBytes);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{CoreApiBaseUrl}/{Uri.EscapeDataString(orderId)}/status");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", authHeader);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;

        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        var txStatus = root.TryGetProperty("transaction_status", out var statusProp)
            ? statusProp.GetString() ?? string.Empty
            : string.Empty;

        return new MidtransStatusResult
        {
            TransactionStatus = txStatus,
            PaymentMethodLabel = FormatPaymentMethod(root)
        };
    }

    public static string? FormatPaymentMethod(JsonElement root)
    {
        var paymentType = root.TryGetProperty("payment_type", out var ptProp)
            ? (ptProp.GetString() ?? string.Empty).ToLowerInvariant()
            : string.Empty;

        if (string.IsNullOrEmpty(paymentType)) return null;

        if (paymentType == "bank_transfer")
        {
            if (root.TryGetProperty("va_numbers", out var vaArr) && vaArr.ValueKind == JsonValueKind.Array && vaArr.GetArrayLength() > 0)
            {
                var bank = vaArr[0].TryGetProperty("bank", out var bProp) ? bProp.GetString()?.ToUpperInvariant() : null;
                if (!string.IsNullOrWhiteSpace(bank)) return $"{bank} Virtual Account";
            }
            if (root.TryGetProperty("permata_va_number", out _)) return "Permata Virtual Account";
            return "Transfer Bank (VA)";
        }

        if (paymentType == "echannel") return "Mandiri Bill Payment";
        if (paymentType == "qris")
        {
            var acq = root.TryGetProperty("acquirer", out var acqProp) ? acqProp.GetString() : null;
            return string.IsNullOrWhiteSpace(acq) ? "QRIS" : $"QRIS ({acq.ToUpperInvariant()})";
        }
        if (paymentType == "gopay") return "GoPay";
        if (paymentType == "shopeepay") return "ShopeePay";
        if (paymentType == "credit_card")
        {
            var bank = root.TryGetProperty("bank", out var bProp) ? bProp.GetString()?.ToUpperInvariant() : null;
            return string.IsNullOrWhiteSpace(bank) ? "Kartu Kredit/Debit" : $"Kartu Kredit ({bank})";
        }
        if (paymentType == "cstore")
        {
            var store = root.TryGetProperty("store", out var sProp) ? sProp.GetString() : null;
            return string.IsNullOrWhiteSpace(store) ? "Minimarket" : char.ToUpper(store[0]) + store[1..];
        }
        if (paymentType == "akulaku") return "Akulaku PayLater";
        if (paymentType == "kredivo") return "Kredivo";

        return paymentType.Replace('_', ' ');
    }

    public bool VerifySignature(string orderId, string statusCode, string grossAmount, string signatureKey)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(signatureKey)) return false;
        var raw = $"{orderId}{statusCode}{grossAmount}{_serverKey}";
        var hash = SHA512.HashData(Encoding.UTF8.GetBytes(raw));
        var computed = Convert.ToHexString(hash).ToLowerInvariant();
        return computed == signatureKey.Trim().ToLowerInvariant();
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
