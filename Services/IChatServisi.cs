using YMH219_Chatbot.Models;

namespace YMH219_Chatbot.Services;

/// <summary>
/// Sohbet mantığını, konuşma geçmişini ve model ayarlarını kapsülleyen servis arayüzü.
/// </summary>
public interface IChatServisi
{
    IReadOnlyList<Mesaj> Gecmis { get; }
    string SeciliModel { get; set; }
    string SistemTalimati { get; set; }
    string ApiAnahtari { get; set; }
    bool ApiAnahtariTanimliMi { get; }
    int? SonToplamToken { get; }

    Task<Mesaj> MesajGonderAsync(string kullaniciMetni, CancellationToken iptal = default);
    void GecmisiTemizle();
    void GecmisYukle(IEnumerable<Mesaj> mesajlar);
}
