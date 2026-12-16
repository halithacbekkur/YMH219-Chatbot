using System.Text.Json;
using YMH219_Chatbot.Models;

namespace YMH219_Chatbot.Services;

/// <summary>
/// Sohbet geçmişinin JSON dosyasına kaydedilmesi ve okunması için depo arayüzü.
/// </summary>
public interface IGecmisDeposu
{
    string VarsayilanDosyaYolu { get; }
    void Kaydet(IReadOnlyList<Mesaj> gecmis, string? ozelDosyaYolu = null);
    IReadOnlyList<Mesaj> Yukle(string? ozelDosyaYolu = null);
    void Sil(string? ozelDosyaYolu = null);
}

/// <summary>
/// Sohbet geçmişini System.Text.Json ile UTF-8 JSON dosyası olarak saklayan ve geri yükleyen depo sınıfı.
/// </summary>
public sealed class GecmisDeposu : IGecmisDeposu
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string VarsayilanDosyaYolu { get; }

    public GecmisDeposu(string? varsayilanDosyaYolu = null)
    {
        VarsayilanDosyaYolu = varsayilanDosyaYolu
            ?? Path.Combine(AppContext.BaseDirectory, "sohbet-gecmisi.json");
    }

    public void Kaydet(IReadOnlyList<Mesaj> gecmis, string? ozelDosyaYolu = null)
    {
        string hedef = ozelDosyaYolu ?? VarsayilanDosyaYolu;
        string? klasor = Path.GetDirectoryName(hedef);
        if (!string.IsNullOrEmpty(klasor) && !Directory.Exists(klasor))
        {
            Directory.CreateDirectory(klasor);
        }

        List<Mesaj> saklanacaklar = gecmis
            .Where(m => m.Rol is MesajRolu.Kullanici or MesajRolu.Bot)
            .ToList();

        string json = JsonSerializer.Serialize(saklanacaklar, JsonAyarlari);
        File.WriteAllText(hedef, json);
    }

    public IReadOnlyList<Mesaj> Yukle(string? ozelDosyaYolu = null)
    {
        string kaynak = ozelDosyaYolu ?? VarsayilanDosyaYolu;
        if (!File.Exists(kaynak))
        {
            return [];
        }

        string json = File.ReadAllText(kaynak);
        List<Mesaj>? mesajlar = JsonSerializer.Deserialize<List<Mesaj>>(json, JsonAyarlari);
        if (mesajlar is null)
        {
            return [];
        }

        return mesajlar
            .Where(m => m.Rol is MesajRolu.Kullanici or MesajRolu.Bot && !string.IsNullOrWhiteSpace(m.Metin))
            .ToList();
    }

    public void Sil(string? ozelDosyaYolu = null)
    {
        string hedef = ozelDosyaYolu ?? VarsayilanDosyaYolu;
        if (File.Exists(hedef))
        {
            File.Delete(hedef);
        }
    }
}
