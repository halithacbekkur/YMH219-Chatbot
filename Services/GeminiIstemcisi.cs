using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using YMH219_Chatbot.Models;

namespace YMH219_Chatbot.Services;

/// <summary>
/// Gemini API çağrısından dönen yanıt ve kullanım bilgilerini taşır.
/// </summary>
public sealed record GeminiYanit(string Metin, int? ToplamToken = null);

/// <summary>
/// Gemini Interactions API ile HTTP/JSON haberleşmesini kapsülleyen istemci arayüzü.
/// </summary>
public interface IGeminiIstemcisi
{
    Task<GeminiYanit> EtkilesimOlusturAsync(
        string apiKey,
        string model,
        IReadOnlyList<Mesaj> gecmis,
        string? sistemTalimati = null,
        int timeoutSaniye = 60,
        CancellationToken iptal = default);
}

/// <summary>
/// Gemini Interactions API (v1beta/interactions) ile yalnızca HTTP ve JSON iletişiminden sorumlu istemci sınıfı.
/// </summary>
public sealed class GeminiIstemcisi : IGeminiIstemcisi
{
    public const string InteractionsEndpoint = "https://generativelanguage.googleapis.com/v1beta/interactions";
    public const string ApiRevision = "2026-05-20";

    private static readonly HttpClient VarsayilanHttpClient = new()
    {
        Timeout = Timeout.InfiniteTimeSpan
    };

    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private readonly HttpClient _httpClient;

    public GeminiIstemcisi(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? VarsayilanHttpClient;
    }

    /// <summary>
    /// Konuşma geçmişini (stateless steps dizisi olarak) Gemini Interactions API'ye POST eder ve model yanıtını çözer.
    /// </summary>
    public async Task<GeminiYanit> EtkilesimOlusturAsync(
        string apiKey,
        string model,
        IReadOnlyList<Mesaj> gecmis,
        string? sistemTalimati = null,
        int timeoutSaniye = 60,
        CancellationToken iptal = default)
    {
        List<InteractionStepDto> adimlar = gecmis
            .Where(m => m.Rol is MesajRolu.Kullanici or MesajRolu.Bot && !string.IsNullOrWhiteSpace(m.Metin))
            .Select(m => new InteractionStepDto(
                Type: m.Rol == MesajRolu.Kullanici ? "user_input" : "model_output",
                Content: [new InteractionContentDto("text", m.Metin)]))
            .ToList();

        InteractionIstekDto govde = new(
            Model: model,
            Input: adimlar,
            SystemInstruction: string.IsNullOrWhiteSpace(sistemTalimati) ? null : sistemTalimati.Trim(),
            Store: false);

        string jsonGovde = JsonSerializer.Serialize(govde, JsonAyarlari);

        using CancellationTokenSource zamanAsimi = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        zamanAsimi.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(timeoutSaniye, 5, 300)));

        // Geçici 503/500 sunucu yoğunluğunda 1 kez kısa beklemeyle otomatik tekrar dene
        const int maksDeneme = 2;
        for (int deneme = 1; deneme <= maksDeneme; deneme++)
        {
            using HttpRequestMessage istek = new(HttpMethod.Post, InteractionsEndpoint)
            {
                Content = new StringContent(jsonGovde, Encoding.UTF8, "application/json")
            };
            istek.Headers.Add("x-goog-api-key", apiKey.Trim());
            istek.Headers.Add("Api-Revision", ApiRevision);

            using HttpResponseMessage yanit = await _httpClient.SendAsync(istek, zamanAsimi.Token);
            string yanitMetni = await yanit.Content.ReadAsStringAsync(zamanAsimi.Token);

            if (yanit.IsSuccessStatusCode)
            {
                return YanitiCozumle(yanitMetni);
            }

            bool geciciSunucuHatasi = yanit.StatusCode is HttpStatusCode.ServiceUnavailable or HttpStatusCode.InternalServerError;
            if (geciciSunucuHatasi && deneme < maksDeneme)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(1500), zamanAsimi.Token);
                continue;
            }

            string? sunucuHatasi = HataMesajiniCikar(yanitMetni);
            string aciklama = string.IsNullOrWhiteSpace(sunucuHatasi)
                ? $"HTTP {(int)yanit.StatusCode} ({yanit.ReasonPhrase})"
                : sunucuHatasi;

            throw new HttpRequestException(aciklama, inner: null, statusCode: yanit.StatusCode);
        }

        throw new HttpRequestException("Gemini sunucusundan yanıt alınamadı.");
    }

    internal static GeminiYanit YanitiCozumle(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement kok = doc.RootElement;

        // API status "failed" ise veya errors dizisi doluysa hata fırlat
        if (kok.TryGetProperty("status", out JsonElement durumEl) &&
            string.Equals(durumEl.GetString(), "failed", StringComparison.OrdinalIgnoreCase))
        {
            string detay = HataMesajiniCikar(kok) ?? "Model isteği başarısız durumla sonlandı.";
            throw new InvalidOperationException(detay);
        }

        StringBuilder metin = new();

        if (kok.TryGetProperty("steps", out JsonElement stepsEl) && stepsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement adim in stepsEl.EnumerateArray())
            {
                if (!adim.TryGetProperty("type", out JsonElement tipEl) ||
                    !string.Equals(tipEl.GetString(), "model_output", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!adim.TryGetProperty("content", out JsonElement icerikEl) ||
                    icerikEl.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement parca in icerikEl.EnumerateArray())
                {
                    if (parca.TryGetProperty("type", out JsonElement parcaTip) &&
                        string.Equals(parcaTip.GetString(), "text", StringComparison.OrdinalIgnoreCase) &&
                        parca.TryGetProperty("text", out JsonElement metinEl))
                    {
                        string? deger = metinEl.GetString();
                        if (!string.IsNullOrEmpty(deger))
                        {
                            metin.Append(deger);
                        }
                    }
                }
            }
        }

        // Yedek alan: bazı sürümlerde doğrudan output_text bulunabilir
        if (metin.Length == 0 &&
            kok.TryGetProperty("output_text", out JsonElement outputTextEl) &&
            outputTextEl.ValueKind == JsonValueKind.String)
        {
            metin.Append(outputTextEl.GetString());
        }

        string sonuc = metin.ToString().Trim();
        if (string.IsNullOrEmpty(sonuc))
        {
            throw new JsonException("API yanıtında metin içeriği bulunamadı.");
        }

        int? toplamToken = null;
        if (kok.TryGetProperty("usage", out JsonElement usageEl) &&
            usageEl.ValueKind == JsonValueKind.Object &&
            usageEl.TryGetProperty("total_tokens", out JsonElement totalTokensEl) &&
            totalTokensEl.TryGetInt32(out int tokenSayisi))
        {
            toplamToken = tokenSayisi;
        }

        return new GeminiYanit(sonuc, toplamToken);
    }

    private static string? HataMesajiniCikar(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            return HataMesajiniCikar(doc.RootElement);
        }
        catch
        {
            return null;
        }
    }

    private static string? HataMesajiniCikar(JsonElement kok)
    {
        if (kok.TryGetProperty("error", out JsonElement errorEl) &&
            errorEl.ValueKind == JsonValueKind.Object &&
            errorEl.TryGetProperty("message", out JsonElement msgEl))
        {
            return msgEl.GetString();
        }

        if (kok.TryGetProperty("errors", out JsonElement errorsEl) &&
            errorsEl.ValueKind == JsonValueKind.Array &&
            errorsEl.GetArrayLength() > 0)
        {
            JsonElement ilk = errorsEl[0];
            if (ilk.TryGetProperty("message", out JsonElement ilkMsg))
            {
                return ilkMsg.GetString();
            }
        }

        return null;
    }

    private sealed record InteractionIstekDto(
        string Model,
        List<InteractionStepDto> Input,
        string? SystemInstruction,
        bool Store);

    private sealed record InteractionStepDto(
        string Type,
        List<InteractionContentDto> Content);

    private sealed record InteractionContentDto(
        string Type,
        string Text);
}
