using YMH219_Chatbot.Models;

namespace YMH219_Chatbot.Services;

/// <summary>
/// Konuşma geçmişini bellek içi koleksiyonda (List&lt;Mesaj&gt;) tutarak bağlamı yöneten
/// ve GeminiIstemcisi üzerinden asenkron sohbet akışını yürüten servis sınıfı.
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
            throw new ArgumentException("Gönderilecek mesaj boş olamaz.", nameof(kullaniciMetni));
        }

        Mesaj kullaniciMesaji = Mesaj.KullaniciOlustur(kullaniciMetni);

        // API'ye gönderilecek geçici bağlam listesi: hata olursa _gecmis bozulmaz.
        List<Mesaj> gonderilecekBaglam = [.. _gecmis, kullaniciMesaji];

        GeminiYanit yanit = await _istemci.EtkilesimOlusturAsync(
            apiKey: _ayarlar.ApiKey,
            model: _ayarlar.Model,
            gecmis: gonderilecekBaglam,
            sistemTalimati: _ayarlar.SystemInstruction,
            timeoutSaniye: _ayarlar.TimeoutSaniye,
            iptal: iptal);

        Mesaj botMesaji = Mesaj.BotOlustur(yanit.Metin, _ayarlar.Model);

        // Yalnızca başarılı yanıttan sonra hem kullanıcı hem bot mesajı geçmişe işlenir.
        _gecmis.Add(kullaniciMesaji);
        _gecmis.Add(botMesaji);
        SonToplamToken = yanit.ToplamToken;

        return botMesaji;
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
}
