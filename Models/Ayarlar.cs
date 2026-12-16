using System.Text.Json;

namespace YMH219_Chatbot.Models;

/// <summary>
/// Arayüzde seçilebilen Gemini model seçeneklerini tanımlar.
/// </summary>
public sealed record ModelSecenegi(string Kod, string GorunenAd)
{
    public override string ToString() => GorunenAd;
}

/// <summary>
/// Uygulama ve Gemini API yapılandırma ayarlarını yönetir.
/// API anahtarı öncelikle GEMINI_API_KEY ortam değişkeninden, yoksa yerel appsettings.json dosyasından okunur.
/// </summary>
public sealed class Ayarlar
{
    public const string VarsayilanModel = "gemini-4-hydrogen";
    public const string OrnekAnahtarMetni = "BURAYA_GEMINI_API_ANAHTARINIZI_YAZIN";
    public const string VarsayilanSistemTalimati =
        "Sen YMH219 Nesne Tabanlı Programlama dersi için yardımcı bir yapay zeka asistanısın. Yanıtlarını anlaşılır, düzenli ve Türkçe ver.";

    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static IReadOnlyList<ModelSecenegi> DesteklenenModeller { get; } =
    [
        new("gemini-4-hydrogen", "Gemini 4 Hydrogen (Hızlı & Varsayılan)"),
        new("gemini-4-argon", "Gemini 4 Argon (Verimli Akıl Yürütme)"),
        new("gemini-4-neon", "Gemini 4 Neon (Gelişmiş Akıl Yürütme)"),
        new("gemini-4-carbon", "Gemini 4 Carbon (En Güçlü Model)"),
        new("gemini-3.8-flash", "Gemini 3.8 Flash (Dengeli)"),
        new("gemini-3.5-flash-lite", "Gemini 3.5 Flash-Lite (Ultra Hafif)")
    ];

    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = VarsayilanModel;
    public string SystemInstruction { get; set; } = VarsayilanSistemTalimati;
    public int TimeoutSaniye { get; set; } = 60;

    /// <summary>
    /// Geçerli ve yer tutucu olmayan bir API anahtarının tanımlı olup olmadığını döndürür.
    /// </summary>
    public bool ApiAnahtariTanimliMi =>
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !string.Equals(ApiKey.Trim(), OrnekAnahtarMetni, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Ortam değişkeni ve appsettings.json dosyasından ayarları yükler.
    /// </summary>
    public static Ayarlar Yukle(string? ozelDosyaYolu = null)
    {
        Ayarlar ayarlar = new();
        string dosyaYolu = ozelDosyaYolu ?? AyarDosyasiYoluBul();

        if (File.Exists(dosyaYolu))
        {
            try
            {
                string icerik = File.ReadAllText(dosyaYolu);
                Ayarlar? okunan = JsonSerializer.Deserialize<Ayarlar>(icerik, JsonAyarlari);
                if (okunan is not null)
                {
                    ayarlar = okunan;
                }
            }
            catch
            {
                // Bozuk yapılandırma dosyası uygulamayı çökertmemeli; varsayılanlarla devam edilir.
            }
        }

        // Güvenlik önceliği: GEMINI_API_KEY ortam değişkeni varsa appsettings.json'ı ezer.
        string? ortamAnahtari = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(ortamAnahtari))
        {
            ayarlar.ApiKey = ortamAnahtari.Trim();
        }

        if (string.IsNullOrWhiteSpace(ayarlar.Model))
        {
            ayarlar.Model = VarsayilanModel;
        }

        if (ayarlar.TimeoutSaniye is < 5 or > 300)
        {
            ayarlar.TimeoutSaniye = 60;
        }

        return ayarlar;
    }

    /// <summary>
    /// Ayarları yerel appsettings.json dosyasına kaydeder (.gitignore ile repo dışında tutulur).
    /// </summary>
    public void Kaydet(string? ozelDosyaYolu = null)
    {
        string dosyaYolu = ozelDosyaYolu ?? Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        string json = JsonSerializer.Serialize(this, JsonAyarlari);
        File.WriteAllText(dosyaYolu, json);
    }

    private static string AyarDosyasiYoluBul()
    {
        string exeYaninda = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(exeYaninda))
        {
            return exeYaninda;
        }

        string calismaDizininde = Path.Combine(Environment.CurrentDirectory, "appsettings.json");
        return File.Exists(calismaDizininde) ? calismaDizininde : exeYaninda;
    }
}
