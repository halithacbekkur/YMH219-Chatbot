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
    private static readonly Color YanPanel = Color.FromArgb(24, 24, 34);
    private static readonly Color Kutu = Color.FromArgb(34, 34, 46);
    private static readonly Color Cizgi = Color.FromArgb(48, 48, 66);
    private static readonly Color Vurgu = Color.FromArgb(99, 102, 241);
    private static readonly Color Yesil = Color.FromArgb(52, 211, 153);
    private static readonly Color Sari = Color.FromArgb(251, 191, 36);
    private static readonly Color Kirmizi = Color.FromArgb(248, 113, 113);
    private static readonly Color Yazi = Color.FromArgb(238, 238, 250);
    private static readonly Color Soluk = Color.FromArgb(142, 142, 172);

    // ── Hazır Sistem Rolleri ─────────────────────────────────────────────────
    private static readonly (string Ad, string Talimat)[] HazirRoller =
    [
        ("NTP Ders Asistanı", Ayarlar.VarsayilanSistemTalimati),
        ("Kod İnceleyici", "Sen deneyimli bir C# ve .NET yazılım mimarısın. Kodları OOP, SOLID ve temiz kod ilkelerine göre incele; kısa ve somut öneriler ver."),
        ("Özetleyici", "Sen net ve öz anlatan bir asistansın. Soruları maddeler halinde, gereksiz uzatmadan Türkçe yanıtla.")
    ];

    // ── Kontroller ───────────────────────────────────────────────────────────
    private Label _baslikLbl = null!;
    private Label _altBaslikLbl = null!;
    private Label _durumLbl = null!;
    private TextBox _sistemRolTxt = null!;
    private Button _rolUygulaBtn = null!;
    private Button _apiAnahtarBtn = null!;
    private Button _temizleBtn = null!;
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
                "Başlamak için sol panelden 'API Anahtarı Ayarla' butonuna tıklayın veya GEMINI_API_KEY ortam değişkenini tanımlayın.");
        }
    }

    private void ArayuzuOlustur()
    {
        Text = "YMH219 Chatbot — Gemini Interactions API";
        Size = new Size(1160, 740);
        MinimumSize = new Size(900, 580);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Arka;
        ForeColor = Yazi;
        Font = new Font("Segoe UI", 9.5f);

        // ── Sol Kontrol Paneli ───────────────────────────────────────────────
        Panel solPanel = new()
        {
            Dock = DockStyle.Left,
            Width = 285,
            BackColor = YanPanel,
            Padding = new Padding(18, 16, 18, 16)
        };
        solPanel.Paint += (_, e) =>
        {
            using Pen p = new(Cizgi);
            e.Graphics.DrawLine(p, solPanel.Width - 1, 0, solPanel.Width - 1, solPanel.Height);
        };

        Label logoLbl = new()
        {
            Text = "YMH219 Chatbot",
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = Yazi,
            AutoSize = true,
            Location = new Point(18, 18)
        };

        Label altLogoLbl = new()
        {
            Text = "Gemini Interactions API • C# WinForms",
            Font = new Font("Segoe UI", 8.2f),
            ForeColor = Soluk,
            AutoSize = true,
            Location = new Point(19, 46)
        };

        int y = 84;
        Label rolBaslik = BolumEtiketi("SİSTEM TALİMATI / ROL", y);
        y += 20;

        FlowLayoutPanel rolCipPanel = new()
        {
            Location = new Point(18, y),
            Size = new Size(249, 34),
            BackColor = Color.Transparent,
            WrapContents = true,
            Margin = Padding.Empty
        };

        foreach ((string ad, string talimat) in HazirRoller)
        {
            Button cip = new()
            {
                Text = ad,
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                BackColor = Kutu,
                ForeColor = Soluk,
                Font = new Font("Segoe UI", 7.8f),
                Cursor = Cursors.Hand,
                Padding = new Padding(4, 2, 4, 2),
                Margin = new Padding(0, 0, 4, 4)
            };
            cip.FlatAppearance.BorderColor = Cizgi;
            cip.Click += (_, _) =>
            {
                _sistemRolTxt.Text = talimat;
                SistemRolunuUygula();
            };
            rolCipPanel.Controls.Add(cip);
        }

        y += 58;
        _sistemRolTxt = new TextBox
        {
            Location = new Point(18, y),
            Size = new Size(249, 108),
            Multiline = true,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Kutu,
            ForeColor = Yazi,
            Font = new Font("Segoe UI", 9f),
            ScrollBars = ScrollBars.Vertical,
            Text = _chatServisi.SistemTalimati
        };
        y += 116;

        _rolUygulaBtn = YanButon("Sistem Rolünü Uygula", y, Kutu, Yazi);
        _rolUygulaBtn.Click += (_, _) => SistemRolunuUygula();
        y += 44;

        Label islemBaslik = BolumEtiketi("OTURUM & BAĞLANTI", y);
        y += 22;

        _apiAnahtarBtn = YanButon("API Anahtarı Ayarla", y, Kutu, Yazi);
        _apiAnahtarBtn.Click += (_, _) => ApiAnahtariDiyaloguAc();
        y += 42;

        _temizleBtn = YanButon("Geçmişi Temizle", y, Color.FromArgb(56, 28, 34), Kirmizi);
        _temizleBtn.FlatAppearance.BorderColor = Color.FromArgb(120, 46, 56);
        _temizleBtn.Click += (_, _) => GecmisiTemizle();

        solPanel.Controls.AddRange([
            logoLbl, altLogoLbl, rolBaslik, rolCipPanel,
            _sistemRolTxt, _rolUygulaBtn, islemBaslik, _apiAnahtarBtn, _temizleBtn
        ]);

        // ── Sağ Ana Alan (Üst Bar + Sohbet + Alt Giriş) ──────────────────────
        Panel sagAlan = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Arka
        };

        Panel ustPanel = new()
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = YanPanel,
            Padding = new Padding(20, 10, 20, 10)
        };
        ustPanel.Paint += (_, e) =>
        {
            using Pen p = new(Cizgi);
            e.Graphics.DrawLine(p, 0, ustPanel.Height - 1, ustPanel.Width, ustPanel.Height - 1);
        };

        _baslikLbl = new Label
        {
            Text = "Sohbet Oturumu",
            Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
            ForeColor = Yazi,
            AutoSize = true,
            Location = new Point(20, 10)
        };

        _altBaslikLbl = new Label
        {
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Soluk,
            AutoSize = true,
            Location = new Point(21, 37)
        };

        _durumLbl = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        ustPanel.Controls.AddRange([_baslikLbl, _altBaslikLbl, _durumLbl]);
        ustPanel.Resize += (_, _) =>
        {
            _durumLbl.Location = new Point(ustPanel.Width - _durumLbl.Width - 20, 22);
        };

        Panel altPanel = new()
        {
            Dock = DockStyle.Bottom,
            Height = 96,
            BackColor = YanPanel,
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
            Width = 124,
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

        _sohbetPaneli = new SohbetPaneli
        {
            Dock = DockStyle.Fill
        };

        sagAlan.Controls.Add(_sohbetPaneli);
        sagAlan.Controls.Add(altPanel);
        sagAlan.Controls.Add(ustPanel);

        Controls.Add(sagAlan);
        Controls.Add(solPanel);
    }

    private static Label BolumEtiketi(string metin, int y) => new()
    {
        Text = metin,
        Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
        ForeColor = Soluk,
        AutoSize = true,
        Location = new Point(18, y)
    };

    private static Button YanButon(string metin, int y, Color arka, Color yazi)
    {
        Button btn = new()
        {
            Text = metin,
            Location = new Point(18, y),
            Size = new Size(249, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = arka,
            ForeColor = yazi,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderColor = Cizgi;
        return btn;
    }

    private void SistemRolunuUygula()
    {
        _chatServisi.SistemTalimati = _sistemRolTxt.Text;
        _ayarlar.Kaydet();
        _sohbetPaneli.BilgiEkle("Sistem talimatı güncellendi ve sonraki mesajlarda geçerli olacak.");
    }

    private void GecmisiTemizle()
    {
        if (_istekSuruyor)
        {
            return;
        }

        _chatServisi.GecmisiTemizle();
        _sohbetPaneli.Temizle();
        _sohbetPaneli.BilgiEkle("Konuşma geçmişi temizlendi. Yeni bir bağlamla sohbete başlayabilirsiniz.");
        DurumuGuncelle();
    }

    private void ApiAnahtariDiyaloguAc()
    {
        using Form dialog = new()
        {
            Text = "Gemini API Anahtarı",
            Size = new Size(460, 210),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = YanPanel,
            ForeColor = Yazi,
            Font = new Font("Segoe UI", 9.5f)
        };

        Label bilgi = new()
        {
            Text = "Gemini API anahtarınızı girin (aistudio.google.com).\nAnahtar yalnızca yerel appsettings.json dosyasına kaydedilir (.gitignore kapsamındadır).",
            Location = new Point(18, 16),
            Size = new Size(410, 42),
            ForeColor = Soluk,
            Font = new Font("Segoe UI", 8.5f)
        };

        TextBox anahtarTxt = new()
        {
            Location = new Point(18, 68),
            Size = new Size(410, 28),
            BackColor = Kutu,
            ForeColor = Yazi,
            BorderStyle = BorderStyle.FixedSingle,
            UseSystemPasswordChar = true,
            Text = _chatServisi.ApiAnahtariTanimliMi ? _chatServisi.ApiAnahtari : string.Empty
        };

        CheckBox gosterChk = new()
        {
            Text = "Anahtarı göster",
            Location = new Point(18, 102),
            AutoSize = true,
            ForeColor = Soluk
        };
        gosterChk.CheckedChanged += (_, _) => anahtarTxt.UseSystemPasswordChar = !gosterChk.Checked;

        Button kaydetBtn = new()
        {
            Text = "Kaydet",
            DialogResult = DialogResult.OK,
            Location = new Point(256, 128),
            Size = new Size(82, 32),
            FlatStyle = FlatStyle.Flat,
            BackColor = Vurgu,
            ForeColor = Color.White
        };
        kaydetBtn.FlatAppearance.BorderSize = 0;

        Button iptalBtn = new()
        {
            Text = "İptal",
            DialogResult = DialogResult.Cancel,
            Location = new Point(346, 128),
            Size = new Size(82, 32),
            FlatStyle = FlatStyle.Flat,
            BackColor = Kutu,
            ForeColor = Yazi
        };
        iptalBtn.FlatAppearance.BorderColor = Cizgi;

        dialog.Controls.AddRange([bilgi, anahtarTxt, gosterChk, kaydetBtn, iptalBtn]);
        dialog.AcceptButton = kaydetBtn;
        dialog.CancelButton = iptalBtn;

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _chatServisi.ApiAnahtari = anahtarTxt.Text.Trim();
            _ayarlar.Kaydet();
            DurumuGuncelle();
            _sohbetPaneli.BilgiEkle(_chatServisi.ApiAnahtariTanimliMi
                ? "API anahtarı yerel olarak kaydedildi."
                : "API anahtarı temizlendi.");
        }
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
        _temizleBtn.Enabled = !suruyor;
        _rolUygulaBtn.Enabled = !suruyor;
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
