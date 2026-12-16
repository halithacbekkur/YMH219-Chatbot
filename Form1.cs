using YMH219_Chatbot.Controls;
using YMH219_Chatbot.Exceptions;
using YMH219_Chatbot.Models;
using YMH219_Chatbot.Services;

namespace YMH219_Chatbot;

/// <summary>
/// Ana sohbet penceresi. İş mantığı içermez; tüm sohbet işlemlerini IChatServisi üzerinden yürütür.
/// </summary>
public sealed class Form1 : Form
{
    private readonly Ayarlar _ayarlar;
    private readonly IChatServisi _chatServisi;
    private CancellationTokenSource? _istekIptal;
    private bool _istekSuruyor;

    // ── Renk Paleti ──────────────────────────────────────────────────────────
    private static readonly Color Arka = Color.FromArgb(17, 17, 23);
    private static readonly Color UstBar = Color.FromArgb(24, 24, 34);
    private static readonly Color Kutu = Color.FromArgb(34, 34, 46);
    private static readonly Color Cizgi = Color.FromArgb(48, 48, 66);
    private static readonly Color Vurgu = Color.FromArgb(99, 102, 241);
    private static readonly Color Yesil = Color.FromArgb(52, 211, 153);
    private static readonly Color Sari = Color.FromArgb(251, 191, 36);
    private static readonly Color Kirmizi = Color.FromArgb(248, 113, 113);
    private static readonly Color Yazi = Color.FromArgb(238, 238, 250);
    private static readonly Color Soluk = Color.FromArgb(142, 142, 172);

    // ── Kontroller ───────────────────────────────────────────────────────────
    private Label _baslikLbl = null!;
    private Label _altBaslikLbl = null!;
    private Label _durumLbl = null!;
    private SohbetPaneli _sohbetPaneli = null!;
    private TextBox _mesajTxt = null!;
    private Button _gonderBtn = null!;

    public Form1() : this(Ayarlar.Yukle())
    {
    }

    public Form1(Ayarlar ayarlar, IChatServisi? chatServisi = null)
    {
        _ayarlar = ayarlar;
        _chatServisi = chatServisi ?? new ChatServisi(_ayarlar);

        ArayuzuOlustur();
        DurumuGuncelle();

        if (!_chatServisi.ApiAnahtariTanimliMi)
        {
            _sohbetPaneli.BilgiEkle(
                "Başlamak için GEMINI_API_KEY ortam değişkenini tanımlayın veya appsettings.json dosyasına Gemini API anahtarınızı ekleyin.");
        }
    }

    private void ArayuzuOlustur()
    {
        Text = "YMH219 Chatbot — Gemini Interactions API";
        Size = new Size(1060, 720);
        MinimumSize = new Size(780, 540);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Arka;
        ForeColor = Yazi;
        Font = new Font("Segoe UI", 9.5f);

        // ── Üst Başlık Çubuğu ────────────────────────────────────────────────
        Panel ustPanel = new()
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = UstBar,
            Padding = new Padding(20, 10, 20, 10)
        };
        ustPanel.Paint += (_, e) =>
        {
            using Pen p = new(Cizgi);
            e.Graphics.DrawLine(p, 0, ustPanel.Height - 1, ustPanel.Width, ustPanel.Height - 1);
        };

        _baslikLbl = new Label
        {
            Text = "YMH219 Gemini Sohbet Botu",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = Yazi,
            AutoSize = true,
            Location = new Point(20, 10)
        };

        _altBaslikLbl = new Label
        {
            Text = $"Model: {_chatServisi.SeciliModel}  •  Bağlam: 0 mesaj",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Soluk,
            AutoSize = true,
            Location = new Point(21, 37)
        };

        _durumLbl = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(ustPanel.Width - 220, 22)
        };

        ustPanel.Controls.AddRange([_baslikLbl, _altBaslikLbl, _durumLbl]);
        ustPanel.Resize += (_, _) =>
        {
            _durumLbl.Location = new Point(ustPanel.Width - _durumLbl.Width - 20, 22);
        };

        // ── Alt Mesaj Giriş Çubuğu ───────────────────────────────────────────
        Panel altPanel = new()
        {
            Dock = DockStyle.Bottom,
            Height = 96,
            BackColor = UstBar,
            Padding = new Padding(18, 14, 18, 14)
        };
        altPanel.Paint += (_, e) =>
        {
            using Pen p = new(Cizgi);
            e.Graphics.DrawLine(p, 0, 0, altPanel.Width, 0);
        };

        Panel girdiCerceve = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Kutu,
            Padding = new Padding(12, 10, 12, 10)
        };

        _mesajTxt = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            BorderStyle = BorderStyle.None,
            BackColor = Kutu,
            ForeColor = Yazi,
            Font = new Font("Segoe UI", 10f),
            PlaceholderText = "Mesajınızı yazın... (Enter: Gönder, Shift+Enter: Yeni satır)",
            ScrollBars = ScrollBars.Vertical
        };
        _mesajTxt.KeyDown += MesajTxt_KeyDown;
        girdiCerceve.Controls.Add(_mesajTxt);

        Panel butonSarici = new()
        {
            Dock = DockStyle.Right,
            Width = 128,
            Padding = new Padding(12, 0, 0, 0),
            BackColor = Color.Transparent
        };

        _gonderBtn = new Button
        {
            Text = "Gönder",
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = Vurgu,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _gonderBtn.FlatAppearance.BorderSize = 0;
        _gonderBtn.Click += async (_, _) => await GonderVeyaIptalAsync();
        butonSarici.Controls.Add(_gonderBtn);

        altPanel.Controls.Add(girdiCerceve);
        altPanel.Controls.Add(butonSarici);

        // ── Orta Sohbet Alanı ────────────────────────────────────────────────
        _sohbetPaneli = new SohbetPaneli
        {
            Dock = DockStyle.Fill
        };

        Controls.Add(_sohbetPaneli);
        Controls.Add(altPanel);
        Controls.Add(ustPanel);
    }

    private async void MesajTxt_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Shift)
        {
            e.SuppressKeyPress = true;
            if (!_istekSuruyor)
            {
                await MesajGonderAsync();
            }
        }
    }

    private async Task GonderVeyaIptalAsync()
    {
        if (_istekSuruyor)
        {
            _istekIptal?.Cancel();
            return;
        }

        await MesajGonderAsync();
    }

    private async Task MesajGonderAsync()
    {
        string metin = _mesajTxt.Text.Trim();
        if (string.IsNullOrEmpty(metin))
        {
            return;
        }

        _mesajTxt.Clear();
        _sohbetPaneli.MesajEkle(Mesaj.KullaniciOlustur(metin));
        IstekDurumunuAyarla(true);

        _istekIptal = new CancellationTokenSource();
        try
        {
            Mesaj botYaniti = await _chatServisi.MesajGonderAsync(metin, _istekIptal.Token);
            _sohbetPaneli.MesajEkle(botYaniti);
        }
        catch (ChatServisiException ex)
        {
            _sohbetPaneli.HataEkle(ex.Message);
        }
        catch (Exception ex)
        {
            _sohbetPaneli.HataEkle($"Beklenmeyen hata: {ex.Message}");
        }
        finally
        {
            _istekIptal.Dispose();
            _istekIptal = null;
            IstekDurumunuAyarla(false);
            DurumuGuncelle();
            _mesajTxt.Focus();
        }
    }

    private void IstekDurumunuAyarla(bool suruyor)
    {
        _istekSuruyor = suruyor;
        _mesajTxt.Enabled = !suruyor;
        _gonderBtn.Text = suruyor ? "İptal" : "Gönder";
        _gonderBtn.BackColor = suruyor ? Kirmizi : Vurgu;
        _sohbetPaneli.BotYaziyorAyarla(suruyor, $"{_chatServisi.SeciliModel} yazıyor...");
    }

    private void DurumuGuncelle()
    {
        string tokenBilgisi = _chatServisi.SonToplamToken is int t ? $"  •  Son istek: {t} token" : string.Empty;
        _altBaslikLbl.Text = $"Model: {_chatServisi.SeciliModel}  •  Bağlam: {_chatServisi.Gecmis.Count} mesaj{tokenBilgisi}";

        if (_chatServisi.ApiAnahtariTanimliMi)
        {
            _durumLbl.Text = "● API Hazır";
            _durumLbl.ForeColor = Yesil;
        }
        else
        {
            _durumLbl.Text = "● API Anahtarı Eksik";
            _durumLbl.ForeColor = Sari;
        }

        if (_durumLbl.Parent is Control ust)
        {
            _durumLbl.Location = new Point(ust.Width - _durumLbl.Width - 20, 22);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _istekIptal?.Cancel();
        base.OnFormClosing(e);
    }
}
