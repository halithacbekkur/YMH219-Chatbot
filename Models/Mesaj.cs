using System.Text.Json.Serialization;

namespace YMH219_Chatbot.Models;

/// <summary>
/// Sohbetteki mesajın kim tarafından üretildiğini belirtir.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MesajRolu
{
    Kullanici,
    Bot,
    Sistem
}

/// <summary>
/// Tek bir sohbet mesajını temsil eden veri modeli.
/// </summary>
public sealed class Mesaj
{
    public MesajRolu Rol { get; init; }
    public string Metin { get; init; } = string.Empty;
    public DateTime Zaman { get; init; } = DateTime.Now;
    public string? Model { get; init; }

    public static Mesaj KullaniciOlustur(string metin) => new()
    {
        Rol = MesajRolu.Kullanici,
        Metin = metin.Trim(),
        Zaman = DateTime.Now
    };

    public static Mesaj BotOlustur(string metin, string? model = null) => new()
    {
        Rol = MesajRolu.Bot,
        Metin = metin.Trim(),
        Zaman = DateTime.Now,
        Model = model
    };

    public static Mesaj SistemOlustur(string metin) => new()
    {
        Rol = MesajRolu.Sistem,
        Metin = metin.Trim(),
        Zaman = DateTime.Now
    };
}
