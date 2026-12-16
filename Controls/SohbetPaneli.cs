using System.Drawing.Drawing2D;
using System.Drawing.Text;
using YMH219_Chatbot.Models;

namespace YMH219_Chatbot.Controls;

/// <summary>
/// Mesajları modern balon görünümünde çizen, kaydırılabilir ve çift tamponlu özel sohbet paneli.
/// Kullanıcı mesajları sağda (mor), bot yanıtları solda (koyu gri), bilgi/hata mesajları ortada gösterilir.
/// </summary>
public sealed class SohbetPaneli : Panel
{
    private sealed record GorselMesaj(Mesaj Mesaj, bool HataMi);

    private readonly List<GorselMesaj> _ogeler = [];
    private readonly List<Rectangle> _yerlesim = [];
    private int _toplamYukseklik;
    private bool _botYaziyor;
    private string _yaziyorMetni = "Bot yazıyor...";
    private int _seciliIndeks = -1;

    private readonly Font _metinFont = new("Segoe UI", 10f);
    private readonly Font _baslikFont = new("Segoe UI", 8.5f, FontStyle.Bold);
    private readonly Font _zamanFont = new("Segoe UI", 7.5f);
    private readonly Font _sistemFont = new("Segoe UI", 8.8f);
    private readonly Font _avatarFont = new("Segoe UI", 8.5f, FontStyle.Bold);
    private readonly Font _bosDurumBaslik = new("Segoe UI", 13f, FontStyle.Bold);
    private readonly Font _bosDurumAlt = new("Segoe UI", 9.5f);

    public static readonly Color ArkaPlan = Color.FromArgb(17, 17, 23);
    private static readonly Color KullaniciBalon = Color.FromArgb(79, 70, 229);
    private static readonly Color BotBalon = Color.FromArgb(30, 30, 42);
    private static readonly Color BotCerceve = Color.FromArgb(52, 52, 72);
    private static readonly Color SistemBalon = Color.FromArgb(28, 28, 38);
    private static readonly Color SistemYazi = Color.FromArgb(156, 163, 190);
    private static readonly Color HataBalon = Color.FromArgb(58, 24, 30);
    private static readonly Color HataCerceve = Color.FromArgb(153, 48, 60);
    private static readonly Color HataYazi = Color.FromArgb(252, 165, 165);
    private static readonly Color Yazi = Color.FromArgb(238, 238, 250);
    private static readonly Color SolukYazi = Color.FromArgb(165, 165, 195);
    private static readonly Color BotAvatarBg = Color.FromArgb(99, 102, 241);

    private const int DisBosluk = 16;
    private const int BalonArasi = 12;
    private const int IcBosluk = 12;
    private const int AvatarBoyut = 32;

    private readonly ContextMenuStrip _sagTikMenu;

    public SohbetPaneli()
    {
        DoubleBuffered = true;
        AutoScroll = true;
        BackColor = ArkaPlan;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);

        _sagTikMenu = new ContextMenuStrip();
        ToolStripMenuItem kopyalaItem = new("Mesajı Kopyala");
        kopyalaItem.Click += (_, _) => SeciliMesajiKopyala();
        _sagTikMenu.Items.Add(kopyalaItem);
    }

    public int MesajSayisi => _ogeler.Count;

    public void MesajEkle(Mesaj mesaj, bool hataMi = false)
    {
        _ogeler.Add(new GorselMesaj(mesaj, hataMi));
        Yerlestir();
        EnAltaKaydir();
        Invalidate();
    }

    public void HataEkle(string hataMesaji)
    {
        MesajEkle(Mesaj.SistemOlustur($"⚠ {hataMesaji}"), hataMi: true);
    }

    public void BilgiEkle(string bilgiMesaji)
    {
        MesajEkle(Mesaj.SistemOlustur(bilgiMesaji), hataMi: false);
    }

    public void GecmisiYukle(IEnumerable<Mesaj> mesajlar)
    {
        _ogeler.Clear();
        foreach (Mesaj m in mesajlar)
        {
            _ogeler.Add(new GorselMesaj(m, false));
        }

        Yerlestir();
        EnAltaKaydir();
        Invalidate();
    }

    public void Temizle()
    {
        _ogeler.Clear();
        _botYaziyor = false;
        Yerlestir();
        Invalidate();
    }

    public void BotYaziyorAyarla(bool aktif, string? metin = null)
    {
        _botYaziyor = aktif;
        if (!string.IsNullOrWhiteSpace(metin))
        {
            _yaziyorMetni = metin;
        }

        Yerlestir();
        if (aktif)
        {
            EnAltaKaydir();
        }

        Invalidate();
    }

    private void EnAltaKaydir()
    {
        if (_toplamYukseklik > ClientSize.Height)
        {
            AutoScrollPosition = new Point(0, _toplamYukseklik);
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Yerlestir();
        if (_ogeler.Count > 0)
        {
            EnAltaKaydir();
        }

        Invalidate();
    }

    protected override void OnScroll(ScrollEventArgs se)
    {
        base.OnScroll(se);
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Right)
        {
            return;
        }

        int oy = AutoScrollPosition.Y;
        _seciliIndeks = -1;
        for (int i = 0; i < _yerlesim.Count && i < _ogeler.Count; i++)
        {
            Rectangle r = _yerlesim[i];
            r.Offset(0, oy);
            if (r.Contains(e.Location))
            {
                _seciliIndeks = i;
                break;
            }
        }

        if (_seciliIndeks >= 0)
        {
            _sagTikMenu.Show(this, e.Location);
        }
    }

    private void SeciliMesajiKopyala()
    {
        if (_seciliIndeks >= 0 && _seciliIndeks < _ogeler.Count)
        {
            string metin = _ogeler[_seciliIndeks].Mesaj.Metin;
            if (!string.IsNullOrEmpty(metin))
            {
                Clipboard.SetText(metin);
            }
        }
    }

    private int MaksBalonGenisligi => Math.Max(220, (int)(ClientSize.Width * 0.72));

    private void Yerlestir()
    {
        _yerlesim.Clear();
        int y = DisBosluk;
        int w = Math.Max(300, ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4);
        TextFormatFlags olcumBayraklari = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix;

        foreach (GorselMesaj oge in _ogeler)
        {
            if (oge.Mesaj.Rol == MesajRolu.Sistem)
            {
                int maksSistem = Math.Max(200, w - 64);
                Size sz = TextRenderer.MeasureText(oge.Mesaj.Metin, _sistemFont, new Size(maksSistem, int.MaxValue), olcumBayraklari);
                int bw = Math.Min(maksSistem + 32, sz.Width + 32);
                int bh = sz.Height + 16;
                Rectangle rect = new((w - bw) / 2, y, bw, bh);
                _yerlesim.Add(rect);
                y += bh + BalonArasi;
                continue;
            }

            bool kullaniciMi = oge.Mesaj.Rol == MesajRolu.Kullanici;
            int icMaks = Math.Max(160, MaksBalonGenisligi - 2 * IcBosluk);
            Size metinBoyut = TextRenderer.MeasureText(oge.Mesaj.Metin, _metinFont, new Size(icMaks, int.MaxValue), olcumBayraklari);

            string baslik = kullaniciMi ? "Sen" : BotBasligi(oge.Mesaj.Model);
            Size baslikBoyut = TextRenderer.MeasureText(baslik, _baslikFont);
            Size zamanBoyut = TextRenderer.MeasureText("00:00", _zamanFont);

            int baslikSatirGenisligi = baslikBoyut.Width + zamanBoyut.Width + 24;
            int icGenislik = Math.Min(icMaks, Math.Max(metinBoyut.Width + 6, baslikSatirGenisligi));
            int balonGenislik = icGenislik + 2 * IcBosluk;

            // Nihai iç genişliğe göre yüksekliği yeniden ölçerek satır kırpılmasını tamamen önle
            Size kesinMetinBoyut = TextRenderer.MeasureText(
                oge.Mesaj.Metin,
                _metinFont,
                new Size(icGenislik, int.MaxValue),
                olcumBayraklari);

            int baslikYukseklik = Math.Max(20, baslikBoyut.Height + 4);
            int balonYukseklik = baslikYukseklik + 6 + kesinMetinBoyut.Height + 2 * IcBosluk + 4;
            int x = kullaniciMi
                ? w - balonGenislik - DisBosluk
                : DisBosluk + AvatarBoyut + 10;

            _yerlesim.Add(new Rectangle(x, y, balonGenislik, balonYukseklik));
            y += balonYukseklik + BalonArasi;
        }

        if (_botYaziyor)
        {
            Size sz = TextRenderer.MeasureText(_yaziyorMetni, _sistemFont);
            int bw = sz.Width + 28;
            int bh = sz.Height + 16;
            _yerlesim.Add(new Rectangle(DisBosluk + AvatarBoyut + 10, y, bw, bh));
            y += bh + BalonArasi;
        }

        _toplamYukseklik = y + DisBosluk;
        AutoScrollMinSize = new Size(0, _toplamYukseklik);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(ArkaPlan);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        if (_ogeler.Count == 0 && !_botYaziyor)
        {
            BosDurumCiz(g);
            return;
        }

        int oy = AutoScrollPosition.Y;
        TextFormatFlags cizimBayraklari = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix;

        for (int i = 0; i < _ogeler.Count; i++)
        {
            GorselMesaj oge = _ogeler[i];
            Rectangle rect = _yerlesim[i];
            rect.Offset(0, oy);

            if (rect.Bottom < -40 || rect.Top > ClientSize.Height + 40)
            {
                continue;
            }

            if (oge.Mesaj.Rol == MesajRolu.Sistem)
            {
                Color bg = oge.HataMi ? HataBalon : SistemBalon;
                Color fg = oge.HataMi ? HataYazi : SistemYazi;
                using GraphicsPath path = YuvarlakKutu(rect, 10);
                using SolidBrush firca = new(bg);
                g.FillPath(firca, path);

                if (oge.HataMi)
                {
                    using Pen kalem = new(HataCerceve, 1f);
                    g.DrawPath(kalem, path);
                }

                Rectangle metinAlan = Rectangle.Inflate(rect, -14, -7);
                TextRenderer.DrawText(g, oge.Mesaj.Metin, _sistemFont, metinAlan, fg,
                    cizimBayraklari | TextFormatFlags.HorizontalCenter);
                continue;
            }

            bool kullaniciMi = oge.Mesaj.Rol == MesajRolu.Kullanici;

            if (!kullaniciMi)
            {
                Rectangle avatarRect = new(DisBosluk, rect.Top + 2, AvatarBoyut, AvatarBoyut);
                using SolidBrush avatarFirca = new(BotAvatarBg);
                g.FillEllipse(avatarFirca, avatarRect);
                TextRenderer.DrawText(g, "AI", _avatarFont, avatarRect, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            using GraphicsPath balonPath = YuvarlakKutu(rect, 14);
            using SolidBrush balonFirca = new(kullaniciMi ? KullaniciBalon : BotBalon);
            g.FillPath(balonFirca, balonPath);

            if (!kullaniciMi)
            {
                using Pen cerceve = new(BotCerceve, 1f);
                g.DrawPath(cerceve, balonPath);
            }

            string baslik = kullaniciMi ? "Sen" : BotBasligi(oge.Mesaj.Model);
            string zaman = oge.Mesaj.Zaman.ToString("HH:mm");

            Rectangle baslikRect = new(rect.Left + IcBosluk, rect.Top + IcBosluk, rect.Width - 2 * IcBosluk, 18);
            TextRenderer.DrawText(g, baslik, _baslikFont, baslikRect,
                kullaniciMi ? Color.FromArgb(224, 231, 255) : Color.FromArgb(165, 180, 252),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, zaman, _zamanFont, baslikRect,
                kullaniciMi ? Color.FromArgb(199, 210, 254) : SolukYazi,
                TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPadding);

            Rectangle metinRect = new(
                rect.Left + IcBosluk,
                rect.Top + IcBosluk + 24,
                rect.Width - 2 * IcBosluk,
                rect.Height - 2 * IcBosluk - 24);

            TextRenderer.DrawText(g, oge.Mesaj.Metin, _metinFont, metinRect, Yazi, cizimBayraklari);
        }

        if (_botYaziyor && _yerlesim.Count > _ogeler.Count)
        {
            Rectangle rect = _yerlesim[_ogeler.Count];
            rect.Offset(0, oy);

            Rectangle avatarRect = new(DisBosluk, rect.Top + 2, AvatarBoyut, AvatarBoyut);
            using SolidBrush avatarFirca = new(BotAvatarBg);
            g.FillEllipse(avatarFirca, avatarRect);
            TextRenderer.DrawText(g, "AI", _avatarFont, avatarRect, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            using GraphicsPath path = YuvarlakKutu(rect, 12);
            using SolidBrush bg = new(BotBalon);
            using Pen border = new(BotCerceve, 1f);
            g.FillPath(bg, path);
            g.DrawPath(border, path);

            TextRenderer.DrawText(g, _yaziyorMetni, _sistemFont, rect, SolukYazi,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private void BosDurumCiz(Graphics g)
    {
        int ortaY = ClientSize.Height / 2 - 28;
        Rectangle baslikAlan = new(24, ortaY, ClientSize.Width - 48, 30);
        Rectangle altAlan = new(24, ortaY + 34, ClientSize.Width - 48, 48);

        TextRenderer.DrawText(g, "YMH219 Gemini Sohbet Botu", _bosDurumBaslik, baslikAlan, Yazi,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g,
            "Aşağıdaki kutuya bir mesaj yazıp Enter'a basarak sohbete başlayabilirsiniz.\nKonuşma geçmişiniz otomatik olarak korunur.",
            _bosDurumAlt, altAlan, SistemYazi,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
    }

    private static string BotBasligi(string? model) =>
        string.IsNullOrWhiteSpace(model) ? "Gemini" : $"Gemini  •  {model}";

    private static GraphicsPath YuvarlakKutu(Rectangle r, int cap)
    {
        GraphicsPath path = new();
        int d = cap * 2;
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _metinFont.Dispose();
            _baslikFont.Dispose();
            _zamanFont.Dispose();
            _sistemFont.Dispose();
            _avatarFont.Dispose();
            _bosDurumBaslik.Dispose();
            _bosDurumAlt.Dispose();
            _sagTikMenu.Dispose();
        }

        base.Dispose(disposing);
    }
}
