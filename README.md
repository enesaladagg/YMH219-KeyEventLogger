# YMH219-KeyEventLogger
### Klavye Olay Analizörü ve Yazım Telemetri Stüdyosu

> **Nesne Tabanlı Programlama (YMH 219)** dersi kapsamında geliştirilmiştir.  
> Platform: **Visual Studio 2022 · C# 12 · .NET 8.0 · Windows Forms**

---

## Proje Açıklaması

Bu uygulama, **yalnızca kendi penceresi odaktayken** klavye olaylarını yakalayan, gerçek zamanlı istatistik üreten ve
kayıtları birden fazla formatta dışa aktarabilen eğitsel bir klavye olay analizörüdür.

> **Güvenlik Notu:** Bu uygulama gerçek sistem keylogger'ı **değildir**.  
> `SetWindowsHookEx` (global hook) **kesinlikle kullanılmamıştır**.  
> Kayıt yalnızca form odaktayken yapılır; form odak kaybettiğinde otomatik duraklatılır.

---

## Özellikler

| Özellik | Açıklama |
|---------|----------|
| **Olay yakalama** | `KeyDown` / `KeyUp` olayları, tuş adı, zaman damgası |
| **OOP Modeli** | `KeyLogEntry`, `KeySessionAnalyzer`, `LogExporter` ayrı sınıflar |
| **Canlı WPM / KPM** | Gerçek zamanlı dakikadaki kelime ve tuş sayısı |
| **Top 5 Tuş** | En sık kullanılan 5 tuşun sıralaması |
| **GDI+ Grafik** | Canlı tuş frekans çubuk grafiği (top 10) |
| **Filtreleme** | Tuş adı, olay türü ve kategori bazlı filtre |
| **3 Dışa Aktarım** | `.txt`, `.csv`, `.json` çıktısı + SaveFileDialog |
| **Focus Guard** | Pencere odak kaybedince kayıt otomatik duraklar |
| **Kategori tespiti** | Harf / Rakam / Özel / Niteleyici / Navigasyon / Fonksiyon / Kombinasyon |

---

## Proje Yapısı

```
YMH219-KeyEventLogger/
├── Models/
│   └── KeyLogEntry.cs          # Olay verisi + kategori/isim yardımcı metotları
├── Services/
│   ├── KeySessionAnalyzer.cs   # WPM, KPM, Top5, frekans analizi
│   └── LogExporter.cs          # TXT / CSV / JSON dışa aktarım
├── UI/
│   └── FrequencyChartPanel.cs  # GDI+ çubuk grafik bileşeni
├── MainForm.cs                 # Ana form mantığı ve olay işleyicileri
├── MainForm.Designer.cs        # UI bileşen tanımlamaları
├── Program.cs                  # Giriş noktası
└── YMH219-KeyEventLogger.csproj
```

---

## Kullanılan Teknolojiler

- **C# 12 / .NET 8.0 Windows Forms**
- **GDI+** — `System.Drawing` ile özel grafik çizimi
- **System.Text.Json** — JSON dışa aktarım
- **System.IO** — Dosya yazma işlemleri
- NuGet paketi kullanılmamıştır (saf .NET API)

---

## Kurulum ve Çalıştırma

### Gereksinimler
- Visual Studio 2022 (v17.8+) veya `dotnet` CLI
- .NET 8.0 SDK

### Visual Studio ile
1. `YMH219-KeyEventLogger.csproj` dosyasına çift tıkla
2. `Ctrl+F5` ile çalıştır

### Komut satırı ile
```powershell
cd YMH219-KeyEventLogger
dotnet run
```

---

## Olay Yakalama Yaşam Döngüsü (Sözlü Savunma Özeti)

| Olay | Ne Zaman Ateşlenir | Kullanım Amacı |
|------|--------------------|----------------|
| `KeyDown` | Tuşa basıldığında (ilk tetikleme) | Fiziksel basım kaydı, WPM/KPM sayımı |
| `KeyUp` | Tuş bırakıldığında | Basım süresi takibi, kombinasyon tespiti |
| `KeyPress` | Karakter üretildiğinde (char) | Bu projede kullanılmadı (KeyDown yeterli) |

**`this.KeyPreview = true`** ile form, odaklı kontrolden önce klavye olaylarını alır.  
Bu sayede `DataGridView` odaktayken bile olaylar yakalanır.

---

## Sınıf Tasarımı

```
KeyLogEntry          → Model: Id, Timestamp, EventType, KeyCode, KeyName,
                               Modifiers, IntervalMs, Category
KeySessionAnalyzer   → Service: SessionStats Analyze(entries) döndürür
LogExporter          → Service: ExportTxt / ExportCsv / ExportJson
FrequencyChartPanel  → UI: Panel override, OnPaint → GDI+ çubuk grafik
MainForm             → Controller: olay yakalama, filtre, durum yönetimi
```

---

## Git Commit Geçmişi Planı

| # | Commit Mesajı | İçerik |
|---|---------------|--------|
| 1 | `feat: proje iskeleti ve model sınıfı eklendi` | .csproj, Program.cs, KeyLogEntry.cs |
| 2 | `feat: KeyDown/KeyUp olay yakalama ve temel UI` | MainForm, ToolStrip, DataGridView, kayıt döngüsü |
| 3 | `feat: istatistik servisi ve canlı panel eklendi` | KeySessionAnalyzer, stats grupkutusu, timer |
| 4 | `feat: GDI+ grafik ve filtreleme tamamlandı` | FrequencyChartPanel, filtre paneli, ApplyFilter |
| 5 | `feat: TXT/CSV/JSON dışa aktarım ve Focus Guard` | LogExporter, SaveFileDialog, Deactivate/Activate |

---

## Bilinen Sınırlamalar

- Yalnızca Windows platformunda çalışır (Windows Forms)
- Zaman aralığına göre gelişmiş filtreleme mevcut değildir
- Ekran görüntüleri `screenshots/` klasörüne eklenmelidir

---

## Ekran Görüntüleri

> `screenshots/` klasörüne en az 2 ekran görüntüsü ekleyiniz.

---

## Öğrenci Bilgileri

| Alan | Değer |
|------|-------|
| **Ad Soyad** | Enes ALADAĞ |
| **Öğrenci No** | 250541128 |
| **Ders** | Nesne Tabanlı Programlama — YMH 219 |
| **Teslim** | 30 Kasım 2026 |
