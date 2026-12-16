namespace YMH219_Chatbot.Exceptions;

/// <summary>
/// ChatServisi tarafından yakalanıp sınıflandırılan hata türleri.
/// </summary>
public enum ChatHataTuru
{
    ApiAnahtariEksik,
    GecersizGirdi,
    YetkilendirmeHatasi,
    ModelBulunamadi,
    KotaAsildi,
    SunucuHatasi,
    AgHatasi,
    ZamanAsimi,
    IptalEdildi,
    GecersizYanit,
    Bilinmeyen
}

/// <summary>
/// Arayüzde doğrudan kullanıcıya gösterilebilecek anlaşılır Türkçe hata mesajı taşıyan özel istisna sınıfı.
/// </summary>
public sealed class ChatServisiException : Exception
{
    public ChatHataTuru Tur { get; }
    public string? TeknikDetay { get; }

    public ChatServisiException(
        ChatHataTuru tur,
        string kullaniciMesaji,
        Exception? innerException = null,
        string? teknikDetay = null)
        : base(kullaniciMesaji, innerException)
    {
        Tur = tur;
        TeknikDetay = teknikDetay ?? innerException?.Message;
    }
}
