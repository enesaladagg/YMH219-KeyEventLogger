using System.Windows.Forms;
using YMH219_KeyEventLogger.Models;

namespace YMH219_KeyEventLogger.Services;

/// <summary>
/// Oturum istatistiklerini tutan değer nesnesi (record).
/// </summary>
public record SessionStats(
    double WPM,
    double KPM,
    int TotalKeyPresses,
    int BackspaceCount,
    double BackspaceRatio,
    List<(string Key, int Count)> Top5Keys,
    Dictionary<string, int> KeyFrequency,
    TimeSpan SessionDuration
)
{
    public static readonly SessionStats Empty = new(
        0, 0, 0, 0, 0,
        new List<(string, int)>(),
        new Dictionary<string, int>(),
        TimeSpan.Zero
    );
}

/// <summary>
/// Kayıtlı tuş olaylarından gerçek zamanlı istatistik üreten servis sınıfı.
/// </summary>
public class KeySessionAnalyzer
{
    /// <summary>
    /// Verilen giriş listesini analiz eder ve istatistik döndürür.
    /// Yalnızca KeyDown olayları sayılır (fiziksel tuş basımı).
    /// </summary>
    public SessionStats Analyze(IReadOnlyList<KeyLogEntry> entries)
    {
        var keyDowns = entries
            .Where(e => e.EventType == KeyEventType.KeyDown)
            .ToList();

        int total = keyDowns.Count;
        if (total == 0) return SessionStats.Empty;

        // Oturum süresi
        var first = keyDowns.First().Timestamp;
        var last  = keyDowns.Last().Timestamp;
        var duration = last - first;

        // KPM / WPM hesabı (minimum 1 saniye)
        double minutes = Math.Max(duration.TotalMinutes, 1.0 / 60.0);
        double kpm = Math.Round(total / minutes, 1);
        double wpm = Math.Round(kpm / 5.0, 1); // ortalama kelime = 5 karakter

        // Silme (Backspace) oranı
        int backspaceCount = keyDowns.Count(e => e.KeyCode == Keys.Back);
        double backspaceRatio = Math.Round((double)backspaceCount / total * 100, 1);

        // Tuş frekans sözlüğü
        var freq = keyDowns
            .GroupBy(e => e.KeyName)
            .ToDictionary(g => g.Key, g => g.Count());

        // İlk 5 tuş sıralaması
        var top5 = freq
            .OrderByDescending(kv => kv.Value)
            .Take(5)
            .Select(kv => (kv.Key, kv.Value))
            .ToList();

        return new SessionStats(wpm, kpm, total, backspaceCount, backspaceRatio, top5, freq, duration);
    }
}
