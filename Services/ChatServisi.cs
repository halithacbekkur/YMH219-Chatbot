using System.Net;
using System.Text.Json;
using YMH219_Chatbot.Exceptions;
using YMH219_Chatbot.Models;

namespace YMH219_Chatbot.Services;

/// <summary>
/// Konuşma geçmişini bellek içi koleksiyonda (List&lt;Mesaj&gt;) tutarak bağlamı yöneten,
/// tüm ağ/API hatalarını kullanıcı dostu Türkçe mesajlara çeviren servis sınıfı.
/// </summary>
public sealed class ChatServisi : IChatServisi
{
    private readonly IGeminiIstemcisi _istemci;
    private readonly Ayarlar _ayarlar;
    private readonly List<Mesaj> _gecmis = [];

    public ChatServisi(Ayarlar ayarlar, IGeminiIstemcisi? istemci = null)
    {
        _ayarlar = ayarlar ?? throw new ArgumentNullException(nameof(ayarlar));
        _istemci = istemci ?? new GeminiIstemcisi();
    }

    public IReadOnlyList<Mesaj> Gecmis => _gecmis.AsReadOnly();

    public string SeciliModel
    {
        get => _ayarlar.Model;
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                _ayarlar.Model = value.Trim();
            }
        }
    }

    public string SistemTalimati
    {
        get => _ayarlar.SystemInstruction;
        set => _ayarlar.SystemInstruction = value?.Trim() ?? string.Empty;
    }

    public string ApiAnahtari
    {
        get => _ayarlar.ApiKey;
        set => _ayarlar.ApiKey = value?.Trim() ?? string.Empty;
    }

    public bool ApiAnahtariTanimliMi => _ayarlar.ApiAnahtariTanimliMi;

    public int? SonToplamToken { get; private set; }

    public async Task<Mesaj> MesajGonderAsync(string kullaniciMetni, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciMetni))
        {
            throw new ChatServisiException(
                ChatHataTuru.GecersizGirdi,
                "Lütfen göndermek için bir mesaj yazın.");
        }

        if (!_ayarlar.ApiAnahtariTanimliMi)
        {
            throw new ChatServisiException(
                ChatHataTuru.ApiAnahtariEksik,
                "API anahtarı tanımlı değil. Sol paneldeki 'API Anahtarı' butonundan anahtarınızı girebilir veya GEMINI_API_KEY ortam değişkenini ayarlayabilirsiniz.");
        }

        Mesaj kullaniciMesaji = Mesaj.KullaniciOlustur(kullaniciMetni);

        // Hata durumunda geçmişin bozulmaması için kopya liste üzerinden istek atılır.
        List<Mesaj> gonderilecekBaglam = [.. _gecmis, kullaniciMesaji];

        try
        {
            GeminiYanit yanit = await _istemci.EtkilesimOlusturAsync(
                apiKey: _ayarlar.ApiKey,
                model: _ayarlar.Model,
                gecmis: gonderilecekBaglam,
                sistemTalimati: _ayarlar.SystemInstruction,
                timeoutSaniye: _ayarlar.TimeoutSaniye,
                iptal: iptal);

            Mesaj botMesaji = Mesaj.BotOlustur(yanit.Metin, _ayarlar.Model);

            _gecmis.Add(kullaniciMesaji);
            _gecmis.Add(botMesaji);
            SonToplamToken = yanit.ToplamToken;

            return botMesaji;
        }
        catch (ChatServisiException)
        {
            throw;
        }
        catch (OperationCanceledException ex) when (iptal.IsCancellationRequested)
        {
            throw new ChatServisiException(
                ChatHataTuru.IptalEdildi,
                "İstek iptal edildi.",
                ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new ChatServisiException(
                ChatHataTuru.ZamanAsimi,
                $"İstek zaman aşımına uğradı ({_ayarlar.TimeoutSaniye} sn). Bağlantınızı kontrol edip tekrar deneyin.",
                ex);
        }
        catch (HttpRequestException ex)
        {
            throw HttpHatasiniCevir(ex);
        }
        catch (JsonException ex)
        {
            throw new ChatServisiException(
                ChatHataTuru.GecersizYanit,
                "API'den beklenmeyen bir JSON yanıtı alındı.",
                ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new ChatServisiException(
                ChatHataTuru.SunucuHatasi,
                $"Model yanıt üretemedi: {ex.Message}",
                ex);
        }
        catch (Exception ex)
        {
            throw new ChatServisiException(
                ChatHataTuru.Bilinmeyen,
                $"Beklenmeyen bir hata oluştu: {ex.Message}",
                ex);
        }
    }

    public void GecmisiTemizle()
    {
        _gecmis.Clear();
        SonToplamToken = null;
    }

    public void GecmisYukle(IEnumerable<Mesaj> mesajlar)
    {
        _gecmis.Clear();
        if (mesajlar is null)
        {
            return;
        }

        foreach (Mesaj mesaj in mesajlar)
        {
            if (mesaj.Rol is MesajRolu.Kullanici or MesajRolu.Bot &&
                !string.IsNullOrWhiteSpace(mesaj.Metin))
            {
                _gecmis.Add(mesaj);
            }
        }
    }

    private static ChatServisiException HttpHatasiniCevir(HttpRequestException ex) => ex.StatusCode switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => new ChatServisiException(
            ChatHataTuru.YetkilendirmeHatasi,
            "API anahtarı geçersiz veya yetkisiz (401/403). Lütfen Gemini API anahtarınızı kontrol edin.",
            ex),
        HttpStatusCode.NotFound => new ChatServisiException(
            ChatHataTuru.ModelBulunamadi,
            "Seçili model API tarafında bulunamadı (404). Farklı bir Gemini modeli seçip tekrar deneyin.",
            ex),
        HttpStatusCode.TooManyRequests => new ChatServisiException(
            ChatHataTuru.KotaAsildi,
            "API istek limiti aşıldı (429). Kısa süre bekleyin veya Flash-Lite modelini seçin.",
            ex),
        HttpStatusCode.BadRequest => new ChatServisiException(
            ChatHataTuru.GecersizGirdi,
            $"API isteği reddetti (400): {ex.Message}",
            ex),
        HttpStatusCode.ServiceUnavailable => new ChatServisiException(
            ChatHataTuru.SunucuHatasi,
            "Gemini sunucusu şu an yoğun (503). Birkaç saniye sonra tekrar deneyin.",
            ex),
        >= HttpStatusCode.InternalServerError => new ChatServisiException(
            ChatHataTuru.SunucuHatasi,
            $"Gemini sunucusunda geçici bir hata oluştu ({(int)ex.StatusCode}): {ex.Message}",
            ex),
        _ => new ChatServisiException(
            ChatHataTuru.AgHatasi,
            "Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edin.",
            ex)
    };
}
