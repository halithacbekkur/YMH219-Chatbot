# YMH219 — LLM ile Sohbet Botu (Chatbot)

**Ders:** Nesne Tabanlı Programlama (YMH 219) — Ek Uygulama Ödevi  
**Öğrenci:** Halid Hacbekkur — 250541608

---

## Proje Açıklaması

**YMH219-Chatbot**, Google'ın güncel **Gemini Interactions API** (`v1beta/interactions`) servisine asenkron HTTP POST istekleriyle bağlanan, konuşma geçmişini bellek içi koleksiyonda (`List<Mesaj>`) tutarak bağlamı koruyan bir **C# / .NET Windows Forms** sohbet uygulamasıdır.

Proje, Nesne Tabanlı Programlama ve SOLID ilkelerine uygun olarak katmanlı tasarlanmıştır:
- **HTTP ve JSON katmanı (`GeminiIstemcisi`):** `HttpClient` ve `System.Text.Json` kullanarak Gemini Interactions API'nin stateless `steps` şemasına uygun JSON istek gövdesi hazırlar ve yanıtı çözümler.
- **Servis ve bağlam katmanı (`IChatServisi` / `ChatServisi`):** Sohbet geçmişini kapsüller; başarısız bir istekte kullanıcı mesajını geçmişe eklemeden geri alarak bağlam tutarlılığını korur.
- **Hata yönetimi (`ChatServisiException`):** Ağ kesintisi, zaman aşımı, 401/403 yetkilendirme, 404 model hatası, 429 kota aşımı, 5xx sunucu hatası ve geçersiz JSON yanıtlarını anlaşılır Türkçe mesajlara çevirir; uygulama çökmez.
- **Kalıcılık katmanı (`IGecmisDeposu` / `GecmisDeposu`):** Sohbet geçmişini JSON dosyasına otomatik yedekler, açılışta geri yükler ve isteğe bağlı dışa/içe aktarma sunar.

---

## Kullanılan Teknolojiler ve Paketler

- **Dil & Platform:** C# / .NET 10 (`net10.0-windows`) — Windows Forms
- **LLM Servisi (Tercih):** Bulut tabanlı **Google Gemini Interactions API** (`POST https://generativelanguage.googleapis.com/v1beta/interactions`, `Api-Revision: 2026-05-20`)
- **HTTP & Asenkron Programlama:** `System.Net.Http.HttpClient`, `async/await`, `CancellationTokenSource`
- **JSON Serileştirme / Çözümleme:** `System.Text.Json` (.NET 10 yerleşik)
- **NuGet Paketleri:** Harici NuGet bağımlılığı yoktur; tüm ağ, JSON ve arayüz bileşenleri .NET 10 SDK ile yerleşik gelir.

---

## Uygulamanın Temel ve İsteğe Bağlı Özellikleri

### Temel Özellikler
- Modern koyu temalı, GDI+ özel çizimli sohbet balonları (`SohbetPaneli`) — sağ tık ile mesaj kopyalama destekli.
- İstemci taraflı konuşma geçmişi (`List<Mesaj>`) ile çok turlu bağlam koruma (`user_input` ve `model_output` step dizisi).
- Asenkron istek sırasında arayüz donmaz; `"<model> yazıyor..."` göstergesi ve aktif isteği durdurmak için **İptal** butonu sunulur.
- Tüm API/ağ hatalarında sohbet alanında kırmızı uyarı balonu gösterilir; uygulama çökmez.

### İsteğe Bağlı Geliştirmeler (Tamamı Eklendi)
- **Model Seçimi:** Ücretsiz katman dostu Flash ve Flash-Lite modelleri (`gemini-3.5-flash-lite`, `gemini-3.6-flash`, `gemini-3.8-flash`) arasında anlık geçiş ve geçici `503` yoğunluğunda otomatik tekrar deneme.
- **Sistem Talimatı / Rol Verme:** Özelleştirilebilir sistem rolü alanı ve hazır roller (*NTP Ders Asistanı*, *Kod İnceleyici*, *Özetleyici*).
- **Sohbet Geçmişini Dosyaya Kaydetme / Okuma:** Otomatik yerel JSON yedekleme + açılışta yükleme + `Kaydet (.json)` / `Yükle (.json)` ile dışa ve içe aktarma.
- **Geçmişi Temizleme:** Tek tıkla hem bellek içi bağlamı hem yerel geçmiş kaydını sıfırlama.

---

## Kurulum ve Çalıştırma Adımları

### 1. Depoyu Klonlayın
```bash
git clone https://github.com/halithacbekkur/YMH219-Chatbot.git
cd YMH219-Chatbot
```

### 2. Gemini API Anahtarını Tanımlayın (Güvenlik Notu)
API anahtarını [Google AI Studio](https://aistudio.google.com/) üzerinden ücretsiz alabilirsiniz. **API anahtarı hiçbir zaman kaynak koda yazılmaz ve `appsettings.json` dosyası `.gitignore` ile repo dışında tutulur.**

Anahtarı şu üç yöntemden biriyle güvenli biçimde tanımlayabilirsiniz:

- **Yöntem A (Önerilen — Ortam Değişkeni):**
  ```powershell
  $env:GEMINI_API_KEY = "BURAYA_GERCEK_API_ANAHTARINIZ"
  ```
- **Yöntem B (Yerel Ayar Dosyası):**
  `appsettings.example.json` dosyasını `appsettings.json` adıyla kopyalayıp `"ApiKey"` alanına anahtarınızı yazın.
- **Yöntem C (Uygulama İçi Ayarlar):**
  Uygulamayı çalıştırdıktan sonra sol paneldeki **API Anahtarı Ayarla** butonuna tıklayarak anahtarınızı girin (yalnızca yerel `appsettings.json` dosyasına kaydedilir).

### 3. Derleyin ve Çalıştırın
Visual Studio 2022/2026 ile `YMH219-Chatbot.csproj` dosyasını açıp **F5** ile çalıştırabilir veya terminalden şu komutu kullanabilirsiniz:
```bash
dotnet run --project YMH219-Chatbot.csproj
```

---

## Mimari ve Proje Yapısı

```text
YMH219-Chatbot/
├── Controls/
│   └── SohbetPaneli.cs         # GDI+ özel çizimli sohbet balonları ve yazıyor göstergesi
├── Exceptions/
│   └── ChatServisiException.cs # Sınıflandırılmış Türkçe kullanıcı hata mesajları
├── Models/
│   ├── Mesaj.cs                # MesajRolu enum ve Mesaj veri modeli
│   └── Ayarlar.cs              # Model listesi ve güvenli API anahtarı yükleme/kaydetme
├── Services/
│   ├── IGeminiIstemcisi.cs / GeminiIstemcisi.cs  # Sadece HTTP POST & JSON Interactions API
│   ├── IChatServisi.cs / ChatServisi.cs          # Geçmiş, bağlam ve hata yönetimi kapsüllemesi
│   └── GecmisDeposu.cs                           # JSON dosyasına kaydetme/yükleme
├── Form1.cs                    # Yalnızca arayüz olayları (IChatServisi ve IGecmisDeposu çağırır)
├── Program.cs                  # Uygulama giriş noktası
├── appsettings.example.json    # Repoya giren şablon ayar dosyası (anahtar içermez)
├── screenshots/                # Uygulama ekran görüntüleri
└── .gitignore                  # bin/, obj/, .vs/, appsettings.json, sohbet-gecmisi.json hariç
```

---

## Ekran Görüntüleri

### 1. Başlangıç Ekranı (Model Seçimi, Sistem Rolü ve Ayarlar)
![Başlangıç Ekranı](screenshots/1-baslangic.png)

### 2. Çok Turlu Sohbet ve Bağlam Koruması
![Sohbet ve Bağlam Koruması](screenshots/2-sohbet-baglam.png)

### 3. Hata Yönetimi (401 Yetkilendirme ve Bağlantı Hataları)
![Hata Yönetimi](screenshots/3-hata-yonetimi.png)

---

## Test ve Doğrulama

- `GeminiIstemcisi`, `ChatServisi`, `ChatServisiException` ve `GecmisDeposu` sınıfları üzerinde **26 otomatik mantık ve hata testi** çalıştırılıp doğrulandı:
  - Interactions API uç noktası, `x-goog-api-key` ve `Api-Revision: 2026-05-20` başlıkları
  - Stateless `steps` dizisi (`user_input` / `model_output`), `thought` adımlarının filtrelenmesi ve token okuma
  - Çok turlu bağlam aktarımı ve hata durumunda geçmişin bozulmaması (rollback)
  - Boş mesaj, eksik/placeholder anahtar, HTTP 401/403/404/429/500, ağ hatası, zaman aşımı ve bozuk JSON senaryoları
  - JSON geçmiş kaydetme, geri yükleme ve silme döngüsü

---

## Bilinen Sınırlamalar ve Geliştirme Notları

- **İnternet ve API Kotası:** Bulut tabanlı Gemini API kullanıldığı için aktif internet bağlantısı ve geçerli bir Gemini API anahtarı gerekir; ücretsiz katman dakikadaki istek sayısını (429) sınırlayabilir.
- **Bağlam Uzunluğu:** Çok uzun sohbetlerde tüm geçmiş istemciden gönderildiği için token kullanımı artabilir; yeni konulara geçerken **Geçmişi Temizle** kullanılması önerilir.
- **Zengin Biçimlendirme:** Bot yanıtları düz metin olarak balon içinde gösterilir; gelecek sürümlerde Markdown/kod bloğu renklendirme ve SSE akışlı (streaming) yanıt desteği eklenebilir.

---

**Öğrenci:** Halid Hacbekkur  
**Öğrenci Numarası:** 250541608
