using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace YMH219_KeyEventLogger.UI;

/// <summary>
/// GDI+ ile çizilen canlı tuş frekans grafiği.
/// OnPaint override ile çubuk grafik çizimi yapar.
/// </summary>
public sealed class FrequencyChartPanel : Panel
{
    private List<(string Key, int Count)> _data = [];

    private static readonly Color[] Palette =
    [
        Color.FromArgb(66,  133, 244),   // Google Blue
        Color.FromArgb(52,  168, 83),    // Google Green
        Color.FromArgb(251, 188, 4),     // Google Yellow
        Color.FromArgb(234, 67,  53),    // Google Red
        Color.FromArgb(170, 102, 204),   // Purple
        Color.FromArgb(0,   188, 212),   // Cyan
        Color.FromArgb(255, 152, 0),     // Orange
        Color.FromArgb(96,  125, 139),   // Blue-Grey
        Color.FromArgb(233, 30,  99),    // Pink
        Color.FromArgb(0,   150, 136),   // Teal
    ];

    public FrequencyChartPanel()
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(20, 20, 32);
        MinimumSize = new Size(200, 120);
    }

    public void UpdateData(IEnumerable<(string Key, int Count)> data)
    {
        _data = data.ToList();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        const int pL = 46, pR = 12, pT = 28, pB = 44;
        int cW = Math.Max(10, Width  - pL - pR);
        int cH = Math.Max(10, Height - pT - pB);
        var chart = new Rectangle(pL, pT, cW, cH);

        using var titleFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        g.DrawString("Tuş Frekans Grafiği (Top 10)", titleFont, Brushes.LightSteelBlue, pL, 5);

        if (_data.Count == 0)
        {
            using var noFont = new Font("Segoe UI", 9f);
            const string msg = "Veri bekleniyor...";
            var sz = g.MeasureString(msg, noFont);
            g.DrawString(msg, noFont, Brushes.DimGray,
                (Width - sz.Width) / 2f, (Height - sz.Height) / 2f);
            return;
        }

        int barCount  = Math.Min(_data.Count, 10);
        int maxCount  = _data.Take(barCount).Max(d => d.Count);
        if (maxCount == 0) maxCount = 1;

        const int gridLines = 4;
        using var gridPen  = new Pen(Color.FromArgb(50, 50, 70), 1f) { DashStyle = DashStyle.Dot };
        using var axisFont = new Font("Segoe UI", 7f);
        using var axisPen  = new Pen(Color.FromArgb(100, 100, 130), 1.5f);

        // Yatay kılavuz çizgileri + Y eksen etiketleri
        for (int i = 0; i <= gridLines; i++)
        {
            float y = chart.Bottom - (float)chart.Height / gridLines * i;
            g.DrawLine(gridPen, chart.Left, y, chart.Right, y);
            int val = (int)Math.Round((double)maxCount / gridLines * i);
            var valSz = g.MeasureString(val.ToString(), axisFont);
            g.DrawString(val.ToString(), axisFont, Brushes.Gray,
                chart.Left - valSz.Width - 3, y - valSz.Height / 2f);
        }

        float slotW = (float)chart.Width / barCount;
        float barW  = slotW * 0.65f;
        float gapW  = slotW * 0.35f;

        for (int i = 0; i < barCount; i++)
        {
            var (key, count) = _data[i];
            float x    = chart.Left + slotW * i + gapW / 2f;
            float barH = (float)chart.Height * count / maxCount;
            float y    = chart.Bottom - barH;
            var col    = Palette[i % Palette.Length];

            // Gradyan çubuk
            if (barH > 1)
            {
                using var brush = new LinearGradientBrush(
                    new RectangleF(x, y, barW, barH),
                    Color.FromArgb(200, col),
                    col,
                    LinearGradientMode.Vertical);
                g.FillRectangle(brush, x, y, barW, barH);

                // Üst kenarlık parlaması
                using var highlightPen = new Pen(Color.FromArgb(180, 255, 255, 255), 1f);
                g.DrawLine(highlightPen, x, y, x + barW, y);
            }

            // Sayı etiketi (çubuğun üstü)
            var cStr = count.ToString();
            var cSz  = g.MeasureString(cStr, axisFont);
            g.DrawString(cStr, axisFont, Brushes.White,
                x + barW / 2 - cSz.Width / 2, y - cSz.Height - 1);

            // Tuş adı (çubuğun altı)
            // Uzun isimleri kısalt
            string shortKey = key.Length > 6 ? key[..5] + "." : key;
            var kSz = g.MeasureString(shortKey, axisFont);
            g.DrawString(shortKey, axisFont, Brushes.LightGray,
                x + barW / 2 - kSz.Width / 2, chart.Bottom + 4);
        }

        // Eksen çizgileri
        g.DrawLine(axisPen, chart.Left, chart.Bottom, chart.Right, chart.Bottom);
        g.DrawLine(axisPen, chart.Left, chart.Top,    chart.Left,  chart.Bottom);
    }
}
