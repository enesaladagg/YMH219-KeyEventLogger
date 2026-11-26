using System.Text;
using System.Text.Json;
using YMH219_KeyEventLogger.Models;

namespace YMH219_KeyEventLogger.Services;

/// <summary>
/// Kayıtları farklı formatlarda dile aktaran servis sınıfı.
/// TXT, CSV ve JSON çıktı desteklenir.
/// </summary>
public class LogExporter
{
    public void ExportTxt(IEnumerable<KeyLogEntry> entries, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("╔══════════════════════════════════════════════════════════════════════╗");
        sb.AppendLine("║      YMH219-KeyEventLogger — Klavye Olay Kayıt Raporu              ║");
        sb.AppendLine("╚══════════════════════════════════════════════════════════════════════╝");
        sb.AppendLine($"  Oluşturma : {DateTime.Now:dd.MM.yyyy  HH:mm:ss}");
        sb.AppendLine($"  Bilgisayar: {Environment.MachineName}");
        sb.AppendLine(new string('─', 72));
        sb.AppendLine();
        sb.AppendLine("  #  [Zaman]          Olay    Tuş              Mod.         Aralık  Kategori");
        sb.AppendLine(new string('─', 72));

        int count = 0;
        foreach (var e in entries)
        {
            sb.AppendLine($"  {e.Id,4}  {e.ToString()}");
            count++;
        }

        sb.AppendLine();
        sb.AppendLine(new string('─', 72));
        sb.AppendLine($"  Toplam kayıt: {count}");
        File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
    }

    public void ExportCsv(IEnumerable<KeyLogEntry> entries, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Id,Timestamp,EventType,KeyCode,KeyName,Modifiers,IntervalMs,Category");

        foreach (var e in entries)
        {
            sb.AppendLine(
                $"{e.Id}," +
                $"{e.Timestamp:yyyy-MM-dd HH:mm:ss.fff}," +
                $"{e.EventType}," +
                $"{(int)e.KeyCode}," +
                $"\"{e.KeyName}\"," +
                $"\"{e.Modifiers}\"," +
                $"{e.IntervalMs}," +
                $"{e.Category}");
        }

        File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
    }

    public void ExportJson(IEnumerable<KeyLogEntry> entries, string filePath)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        var list = entries.ToList();

        var export = new
        {
            ExportedAt  = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            EntryCount  = list.Count,
            MachineName = Environment.MachineName,
            Entries = list.Select(e => new
            {
                e.Id,
                Timestamp  = e.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                EventType  = e.EventType.ToString(),
                KeyCode    = (int)e.KeyCode,
                e.KeyName,
                e.Modifiers,
                e.IntervalMs,
                Category   = e.Category.ToString()
            })
        };

        File.WriteAllText(filePath, JsonSerializer.Serialize(export, options), Encoding.UTF8);
    }
}
