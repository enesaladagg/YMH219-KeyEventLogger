using System.Drawing;
using System.Windows.Forms;
using YMH219_KeyEventLogger.Models;
using YMH219_KeyEventLogger.Services;
using YMH219_KeyEventLogger.UI;

namespace YMH219_KeyEventLogger;

public partial class MainForm : Form
{
    // ── Kontroller ───────────────────────────────────────────────────────────
    private ToolStrip toolStrip1 = null!;
    private ToolStripButton tsbBaslat = null!, tsbDurdur = null!, tsbTemizle = null!;
    private ToolStripButton tsbExportTxt = null!, tsbExportCsv = null!, tsbExportJson = null!;

    private Panel panelFilter = null!;
    private TextBox txtSearch = null!;
    private ComboBox cmbEventType = null!, cmbCategory = null!;
    private Button btnApplyFilter = null!, btnClearFilter = null!;

    private SplitContainer splitMain = null!;
    private DataGridView grid = null!;

    private Label lblWPMValue = null!, lblKPMValue = null!, lblTotalValue = null!;
    private Label lblBackspaceValue = null!, lblDurationValue = null!, lblTop5Value = null!;
    private FrequencyChartPanel chartPanel = null!;

    private StatusStrip statusStrip1 = null!;
    private ToolStripStatusLabel tsslStatus = null!, tsslWPM = null!,
                                             tsslKPM = null!, tsslTotal = null!;

    // ── Durum ────────────────────────────────────────────────────────────────
    private readonly List<KeyLogEntry> _allEntries = [];
    private readonly KeySessionAnalyzer _analyzer  = new();
    private readonly LogExporter _exporter         = new();
    private readonly System.Windows.Forms.Timer _uiTimer = new() { Interval = 500 };

    private bool _isRecording          = false;
    private bool _isFocused            = true;
    private bool _wasPausedByFocusLoss = false;
    private DateTime? _lastKeyDownTime  = null;
    private int _nextId = 1;

    private readonly Dictionary<string, KeyEventType?> _eventTypeMap = new()
    {
        { "Tümü", null }, { "KeyDown", KeyEventType.KeyDown }, { "KeyUp", KeyEventType.KeyUp }
    };
    private readonly Dictionary<string, KeyCategory?> _categoryMap = new()
    {
        { "Tümü", null }, { "Harf", KeyCategory.Letter }, { "Rakam", KeyCategory.Digit },
        { "Özel", KeyCategory.Special }, { "Niteleyici", KeyCategory.Modifier },
        { "Navigasyon", KeyCategory.Navigation }, { "Fonksiyon", KeyCategory.Function },
        { "Kombinasyon", KeyCategory.Combination }
    };

    // ── Kurucu ───────────────────────────────────────────────────────────────
    public MainForm()
    {
        InitializeComponent();
        BuildUI();
        HookEvents();
        UpdateStatusBar();
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  UI İNŞASI
    // ══════════════════════════════════════════════════════════════════════════
    private void BuildUI()
    {
        BackColor = Color.FromArgb(28, 28, 44);

        // Dock sırası önemli: Fill → Bottom → Top (son eklenen Top en üste gider)
        BuildMainArea();     // Dock=Fill
        BuildStatusStrip();  // Dock=Bottom
        BuildFilterPanel();  // Dock=Top  → toolbar'ın hemen altı
        BuildToolStrip();    // Dock=Top  → en üst (son eklenen)
    }

    // ── ToolStrip ─────────────────────────────────────────────────────────────
    private void BuildToolStrip()
    {
        toolStrip1 = new ToolStrip
        {
            GripStyle  = ToolStripGripStyle.Hidden,
            BackColor  = Color.FromArgb(38, 38, 58),
            Padding    = new Padding(6, 2, 0, 2),
            Dock       = DockStyle.Top,
            RenderMode = ToolStripRenderMode.System
        };

        tsbBaslat  = MakeTsb("▶  Başlat",  Color.FromArgb(80, 230, 100), bold: true);
        tsbDurdur  = MakeTsb("■  Durdur", Color.FromArgb(255, 100, 80), bold: true);
        tsbTemizle = MakeTsb("   Temizle", Color.FromArgb(180, 180, 200), bold: false);
        tsbDurdur.Enabled = false;

        var lblExport = new ToolStripLabel("     Dışa Aktar: ")
            { ForeColor = Color.FromArgb(120, 120, 150) };

        tsbExportTxt  = MakeTsb(".TXT",  Color.FromArgb(100, 220, 130), bold: false);
        tsbExportCsv  = MakeTsb(".CSV",  Color.FromArgb(220, 200, 90),  bold: false);
        tsbExportJson = MakeTsb(".JSON", Color.FromArgb(100, 180, 255), bold: false);

        toolStrip1.Items.AddRange([
            tsbBaslat, tsbDurdur,
            new ToolStripSeparator(),
            tsbTemizle,
            new ToolStripSeparator(),
            lblExport, tsbExportTxt, tsbExportCsv, tsbExportJson
        ]);

        Controls.Add(toolStrip1);
    }

    private static ToolStripButton MakeTsb(string text, Color fore, bool bold) =>
        new(text)
        {
            ForeColor = fore,
            Font      = new Font("Segoe UI", 9.5f, bold ? FontStyle.Bold : FontStyle.Regular),
            Padding   = new Padding(8, 0, 8, 0),
            DisplayStyle = ToolStripItemDisplayStyle.Text
        };

    // ── Filtre Paneli ─────────────────────────────────────────────────────────
    private void BuildFilterPanel()
    {
        panelFilter = new Panel
        {
            Dock      = DockStyle.Top,
            Height    = 46,
            BackColor = Color.FromArgb(30, 30, 48),
            Padding   = new Padding(8, 0, 8, 0)
        };

        // İnce üst kenarlık
        var topBorder = new Panel
        {
            Dock      = DockStyle.Top,
            Height    = 1,
            BackColor = Color.FromArgb(60, 60, 90)
        };

        var flow = new FlowLayoutPanel
        {
            Dock          = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents  = false,
            BackColor     = Color.Transparent,
            Padding       = new Padding(0, 7, 0, 0)
        };

        txtSearch = new TextBox
        {
            Width           = 155,
            Height          = 28,
            BackColor       = Color.FromArgb(40, 40, 62),
            ForeColor       = Color.WhiteSmoke,
            BorderStyle     = BorderStyle.FixedSingle,
            Font            = new Font("Segoe UI", 9.5f),
            PlaceholderText = "Tuş adı ara...",
            Margin          = new Padding(2, 0, 10, 0)
        };

        cmbEventType = MakeCombo(100, ["Tümü", "KeyDown", "KeyUp"]);
        cmbCategory  = MakeCombo(130, [
            "Tümü", "Harf", "Rakam", "Özel",
            "Niteleyici", "Navigasyon", "Fonksiyon", "Kombinasyon"
        ]);

        btnApplyFilter = MakeFilterBtn("Filtrele",
            Color.FromArgb(48, 100, 200), Color.FromArgb(80, 130, 255));
        btnClearFilter = MakeFilterBtn("Sıfırla",
            Color.FromArgb(100, 40, 40),  Color.FromArgb(200, 80, 80));

        flow.Controls.AddRange([
            MakeFlowLabel("Ara:"),    txtSearch,
            MakeFlowLabel("Olay:"),   cmbEventType,
            MakeFlowLabel("Kategori:"), cmbCategory,
            btnApplyFilter, btnClearFilter
        ]);

        panelFilter.Controls.Add(flow);
        panelFilter.Controls.Add(topBorder);
        Controls.Add(panelFilter);
    }

    private static Label MakeFlowLabel(string text) =>
        new()
        {
            Text      = text,
            ForeColor = Color.FromArgb(170, 170, 200),
            Font      = new Font("Segoe UI", 9f),
            AutoSize  = true,
            Margin    = new Padding(6, 5, 4, 0)
        };

    private static ComboBox MakeCombo(int width, string[] items)
    {
        var c = new ComboBox
        {
            Width         = width,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor     = Color.FromArgb(40, 40, 62),
            ForeColor     = Color.WhiteSmoke,
            FlatStyle     = FlatStyle.Flat,
            Font          = new Font("Segoe UI", 9.5f),
            Margin        = new Padding(2, 0, 10, 0)
        };
        c.Items.AddRange(items);
        c.SelectedIndex = 0;
        return c;
    }

    private static Button MakeFilterBtn(string text, Color back, Color border) =>
        new()
        {
            Text      = text,
            BackColor = back,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            AutoSize  = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding   = new Padding(14, 3, 14, 3),
            Margin    = new Padding(4, 1, 4, 0),
            Cursor    = Cursors.Hand,
            FlatAppearance =
            {
                BorderSize  = 1,
                BorderColor = border,
                MouseOverBackColor = Color.FromArgb(
                    Math.Min(255, back.R + 25),
                    Math.Min(255, back.G + 25),
                    Math.Min(255, back.B + 25)),
                MouseDownBackColor = Color.FromArgb(
                    Math.Max(0, back.R - 20),
                    Math.Max(0, back.G - 20),
                    Math.Max(0, back.B - 20))
            }
        };

    private static Button MakeBtn(string text, Color back) =>
        new()
        {
            Text      = text,
            BackColor = back,
            ForeColor = Color.WhiteSmoke,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI", 9f),
            Size      = new Size(72, 24),
            Margin    = new Padding(0, 1, 6, 0),
            FlatAppearance = { BorderSize = 1, BorderColor = Color.FromArgb(80, 80, 110) }
        };

    // ── Status Strip ─────────────────────────────────────────────────────────
    private void BuildStatusStrip()
    {
        statusStrip1 = new StatusStrip
        {
            BackColor   = Color.FromArgb(18, 18, 30),
            SizingGrip  = false,
            Dock        = DockStyle.Bottom
        };

        var boldFont = new Font("Segoe UI", 9f, FontStyle.Bold);
        var normFont = new Font("Segoe UI", 9f);
        var sep      = new ToolStripStatusLabel("   │  ") { ForeColor = Color.DimGray };
        var sep2     = new ToolStripStatusLabel("   │  ") { ForeColor = Color.DimGray };
        var sep3     = new ToolStripStatusLabel("   │  ") { ForeColor = Color.DimGray };

        tsslStatus = new ToolStripStatusLabel("■  Durduruldu")
            { ForeColor = Color.OrangeRed, Font = boldFont };
        tsslWPM    = new ToolStripStatusLabel("WPM: —")
            { ForeColor = Color.Silver, Font = normFont };
        tsslKPM    = new ToolStripStatusLabel("KPM: —")
            { ForeColor = Color.Silver, Font = normFont };
        tsslTotal  = new ToolStripStatusLabel("Toplam: 0 tuş")
            { ForeColor = Color.Silver, Font = normFont };

        statusStrip1.Items.AddRange([tsslStatus, sep, tsslWPM, sep2, tsslKPM, sep3, tsslTotal]);
        Controls.Add(statusStrip1);
    }

    // ── Ana Alan ─────────────────────────────────────────────────────────────
    private void BuildMainArea()
    {
        splitMain = new SplitContainer
        {
            Dock         = DockStyle.Fill,
            SplitterWidth = 5,
            BackColor    = Color.FromArgb(50, 50, 80)
        };

        BuildGrid(splitMain.Panel1);
        BuildRightPanel(splitMain.Panel2);

        Controls.Add(splitMain);

        // SplitterDistance form yüklendikten sonra güvenle ayarlanır
        Load += (_, _) => splitMain.SplitterDistance = (int)(ClientSize.Width * 0.63);
    }

    // ── DataGridView ──────────────────────────────────────────────────────────
    private void BuildGrid(SplitterPanel host)
    {
        grid = new DataGridView
        {
            Dock                        = DockStyle.Fill,
            BackgroundColor             = Color.FromArgb(20, 20, 32),
            GridColor                   = Color.FromArgb(45, 45, 65),
            BorderStyle                 = BorderStyle.None,
            AllowUserToAddRows          = false,
            AllowUserToDeleteRows       = false,
            ReadOnly                    = true,
            SelectionMode               = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect                 = false,
            RowHeadersVisible           = false,
            EnableHeadersVisualStyles   = false,
            CellBorderStyle             = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight         = 30,
            AutoSizeColumnsMode         = DataGridViewAutoSizeColumnsMode.None
        };

        grid.RowTemplate.Height = 23;

        // Hücre stilleri
        var darkBg  = Color.FromArgb(20, 20, 32);
        var white   = Color.WhiteSmoke;
        var selBg   = Color.FromArgb(55, 85, 145);
        var uiFont  = new Font("Segoe UI", 9f);
        var boldFnt = new Font("Segoe UI", 9f, FontStyle.Bold);
        var hdrBlue = Color.FromArgb(140, 200, 255);

        grid.DefaultCellStyle.BackColor           = darkBg;
        grid.DefaultCellStyle.ForeColor           = white;
        grid.DefaultCellStyle.SelectionBackColor  = selBg;
        grid.DefaultCellStyle.SelectionForeColor  = white;
        grid.DefaultCellStyle.Font                = uiFont;
        grid.DefaultCellStyle.Padding             = new Padding(2, 0, 2, 0);

        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(26, 26, 42);

        grid.ColumnHeadersDefaultCellStyle.BackColor  = Color.FromArgb(35, 35, 58);
        grid.ColumnHeadersDefaultCellStyle.ForeColor  = hdrBlue;
        grid.ColumnHeadersDefaultCellStyle.Font       = boldFnt;
        grid.ColumnHeadersDefaultCellStyle.Alignment  = DataGridViewContentAlignment.MiddleCenter;

        // Sütunlar
        DataGridViewTextBoxColumn Col(string name, string hdr, int w)
        {
            var c = new DataGridViewTextBoxColumn { Name = name, HeaderText = hdr, Width = w, ReadOnly = true };
            c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            return c;
        }

        grid.Columns.AddRange([
            Col("colId",       "#",          44),
            Col("colTime",     "Zaman",      115),
            Col("colEvent",    "Olay",        72),
            Col("colKey",      "Tuş",        105),
            Col("colMod",      "Niteleyici",  92),
            Col("colInterval", "Aralık",      70),
            Col("colCategory", "Kategori",   100)
        ]);

        host.BackColor = Color.FromArgb(20, 20, 32);
        host.Controls.Add(grid);
    }

    // ── Sağ Panel ─────────────────────────────────────────────────────────────
    private void BuildRightPanel(SplitterPanel host)
    {
        host.BackColor = Color.FromArgb(24, 24, 40);

        // Sağ panel: üst=stats, alt=grafik
        var tlpRight = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 1,
            RowCount    = 2,
            BackColor   = Color.Transparent
        };
        tlpRight.RowStyles.Add(new RowStyle(SizeType.Absolute, 240f));
        tlpRight.RowStyles.Add(new RowStyle(SizeType.Percent,  100f));

        tlpRight.Controls.Add(BuildStatsBox(), 0, 0);

        chartPanel = new FrequencyChartPanel { Dock = DockStyle.Fill };
        tlpRight.Controls.Add(chartPanel, 0, 1);

        host.Controls.Add(tlpRight);
    }

    // ── İstatistik Kutusu ─────────────────────────────────────────────────────
    private GroupBox BuildStatsBox()
    {
        var grp = new GroupBox
        {
            Text      = "  Oturum İstatistikleri",
            Dock      = DockStyle.Fill,
            ForeColor = Color.FromArgb(140, 200, 255),
            BackColor = Color.FromArgb(22, 22, 36),
            Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
            Padding   = new Padding(6, 4, 6, 4)
        };

        var tlp = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 2,
            RowCount    = 8,
            BackColor   = Color.Transparent,
            Padding     = new Padding(4, 2, 4, 2)
        };
        tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85f));  // başlık
        tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,  100f)); // değer

        for (int i = 0; i < 8; i++)
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, i < 5 ? 13f : (i == 5 ? 4f : (i == 6 ? 10f : 32f))));

        Label Title(string t) => new()
        {
            Text      = t,
            ForeColor = Color.DarkGray,
            Font      = new Font("Segoe UI", 9f),
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Padding   = new Padding(0, 0, 6, 0)
        };

        Label Value() => new()
        {
            Text      = "—",
            ForeColor = Color.WhiteSmoke,
            Font      = new Font("Segoe UI", 11f, FontStyle.Bold),
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        lblWPMValue       = Value(); tlp.Controls.Add(Title("WPM:"),       0, 0); tlp.Controls.Add(lblWPMValue,       1, 0);
        lblKPMValue       = Value(); tlp.Controls.Add(Title("KPM:"),       0, 1); tlp.Controls.Add(lblKPMValue,       1, 1);
        lblTotalValue     = Value(); tlp.Controls.Add(Title("Toplam:"),    0, 2); tlp.Controls.Add(lblTotalValue,     1, 2);
        lblBackspaceValue = Value(); tlp.Controls.Add(Title("Silme:"),     0, 3); tlp.Controls.Add(lblBackspaceValue, 1, 3);
        lblDurationValue  = Value(); tlp.Controls.Add(Title("Süre:"),      0, 4); tlp.Controls.Add(lblDurationValue,  1, 4);

        // Ayırıcı
        var sep = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(50, 50, 75), Height = 1 };
        tlp.SetColumnSpan(sep, 2);
        tlp.Controls.Add(sep, 0, 5);

        // Top 5 başlık
        var top5Title = new Label
        {
            Text = "En Çok Kullanılan 5 Tuş:",
            ForeColor = Color.DarkGray, Font = new Font("Segoe UI", 8.5f),
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft
        };
        tlp.SetColumnSpan(top5Title, 2);
        tlp.Controls.Add(top5Title, 0, 6);

        // Top 5 değer
        lblTop5Value = new Label
        {
            Text      = "—",
            ForeColor = Color.FromArgb(190, 220, 255),
            Font      = new Font("Consolas", 8.5f),
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft
        };
        tlp.SetColumnSpan(lblTop5Value, 2);
        tlp.Controls.Add(lblTop5Value, 0, 7);

        grp.Controls.Add(tlp);
        return grp;
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  OLAY BAĞLAMA
    // ══════════════════════════════════════════════════════════════════════════
    private void HookEvents()
    {
        tsbBaslat.Click    += (_, _) => StartRecording();
        tsbDurdur.Click    += (_, _) => StopRecording();
        tsbTemizle.Click   += (_, _) => ClearRecords();
        tsbExportTxt.Click += (_, _) => ExportLog("txt");
        tsbExportCsv.Click += (_, _) => ExportLog("csv");
        tsbExportJson.Click += (_, _) => ExportLog("json");

        btnApplyFilter.Click += (_, _) => ApplyFilter();
        btnClearFilter.Click += (_, _) => ClearFilter();
        txtSearch.KeyDown    += (_, e) => { if (e.KeyCode == Keys.Return) ApplyFilter(); };

        KeyDown    += OnFormKeyDown;
        KeyUp      += OnFormKeyUp;
        Deactivate += OnFormDeactivated;
        Activated  += OnFormActivated;

        _uiTimer.Tick += (_, _) => { if (!IsDisposed) UpdateStats(); };
        _uiTimer.Start();
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  KAYIT KONTROLÜ
    // ══════════════════════════════════════════════════════════════════════════
    private void StartRecording()   { _isRecording = true;  UpdateStatusBar(); }
    private void StopRecording()    { _isRecording = false; _wasPausedByFocusLoss = false; UpdateStatusBar(); }
    private void ClearRecords()
    {
        _allEntries.Clear();
        grid.Rows.Clear();
        _lastKeyDownTime = null;
        _nextId = 1;
        UpdateStats();
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  KLAVYE OLAYLARI
    // ══════════════════════════════════════════════════════════════════════════
    private void OnFormKeyDown(object? sender, KeyEventArgs e)
    {
        if (!_isRecording || !_isFocused || ActiveControl == txtSearch) return;
        RecordKey(e.KeyCode, e.Modifiers, KeyEventType.KeyDown);
    }

    private void OnFormKeyUp(object? sender, KeyEventArgs e)
    {
        if (!_isRecording || !_isFocused || ActiveControl == txtSearch) return;
        RecordKey(e.KeyCode, e.Modifiers, KeyEventType.KeyUp);
    }

    private void RecordKey(Keys keyCode, Keys modifiers, KeyEventType eventType)
    {
        var now = DateTime.Now;
        long intervalMs = 0;
        if (eventType == KeyEventType.KeyDown)
        {
            if (_lastKeyDownTime.HasValue)
                intervalMs = (long)(now - _lastKeyDownTime.Value).TotalMilliseconds;
            _lastKeyDownTime = now;
        }

        string modStr  = KeyLogEntry.GetModifiersString(modifiers);
        string keyName = KeyLogEntry.GetDisplayName(keyCode);

        var entry = new KeyLogEntry
        {
            Id         = _nextId++,
            Timestamp  = now,
            EventType  = eventType,
            KeyCode    = keyCode,
            KeyName    = keyName,
            Modifiers  = modStr,
            IntervalMs = intervalMs,
            Category   = KeyLogEntry.DetermineCategory(keyCode, modStr)
        };

        _allEntries.Add(entry);
        if (MatchesCurrentFilter(entry)) AppendRow(entry);
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  IZGARA YARDIMCILARI
    // ══════════════════════════════════════════════════════════════════════════
    private void AppendRow(KeyLogEntry e)
    {
        var row = new DataGridViewRow();
        row.CreateCells(grid,
            e.Id,
            e.Timestamp.ToString("HH:mm:ss.fff"),
            e.EventType == KeyEventType.KeyDown ? "▼ Down" : "▲ Up",
            e.KeyName,
            e.Modifiers,
            e.IntervalMs > 0 ? $"+{e.IntervalMs}ms" : "—",
            e.Category.ToString()
        );

        row.DefaultCellStyle.BackColor = e.Category == KeyCategory.Combination
            ? Color.FromArgb(50, 38, 20)
            : e.EventType == KeyEventType.KeyDown
                ? Color.FromArgb(20, 32, 50)
                : Color.FromArgb(20, 40, 32);

        grid.Rows.Add(row);
        if (grid.Rows.Count > 0)
            grid.FirstDisplayedScrollingRowIndex = grid.Rows.Count - 1;
    }

    private void RebuildGrid(IEnumerable<KeyLogEntry> entries)
    {
        grid.SuspendLayout();
        grid.Rows.Clear();
        foreach (var e in entries) AppendRow(e);
        grid.ResumeLayout();
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  FİLTRELEME
    // ══════════════════════════════════════════════════════════════════════════
    private bool MatchesCurrentFilter(KeyLogEntry entry)
    {
        string search = txtSearch.Text.Trim().ToLowerInvariant();
        string evtF   = cmbEventType.SelectedItem?.ToString() ?? "Tümü";
        string catF   = cmbCategory.SelectedItem?.ToString()  ?? "Tümü";

        if (!string.IsNullOrEmpty(search))
            if (!entry.KeyName.ToLowerInvariant().Contains(search) &&
                !entry.Modifiers.ToLowerInvariant().Contains(search)) return false;

        if (_eventTypeMap.TryGetValue(evtF, out var et) && et.HasValue)
            if (entry.EventType != et.Value) return false;

        if (_categoryMap.TryGetValue(catF, out var cat) && cat.HasValue)
            if (entry.Category != cat.Value) return false;

        return true;
    }

    private void ApplyFilter() => RebuildGrid(_allEntries.Where(MatchesCurrentFilter));
    private void ClearFilter()
    {
        txtSearch.Text = string.Empty;
        cmbEventType.SelectedIndex = 0;
        cmbCategory.SelectedIndex  = 0;
        RebuildGrid(_allEntries);
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  İSTATİSTİK GÜNCELLEMESİ
    // ══════════════════════════════════════════════════════════════════════════
    private void UpdateStats()
    {
        var s = _analyzer.Analyze(_allEntries);
        bool any = s.TotalKeyPresses > 0;

        lblWPMValue.Text       = any ? $"{s.WPM:F1}"                            : "—";
        lblKPMValue.Text       = any ? $"{s.KPM:F1}"                            : "—";
        lblTotalValue.Text     = s.TotalKeyPresses.ToString();
        lblBackspaceValue.Text = any ? $"{s.BackspaceCount}  (%{s.BackspaceRatio:F1})" : "—";
        lblDurationValue.Text  = s.SessionDuration > TimeSpan.Zero
            ? $"{(int)s.SessionDuration.TotalMinutes:D2}:{s.SessionDuration.Seconds:D2}" : "—";

        lblTop5Value.Text = s.Top5Keys.Count > 0
            ? string.Join(Environment.NewLine,
                s.Top5Keys.Select((kv, i) => $"  {i+1}. {kv.Key,-10} → {kv.Count,4}×"))
            : "  —";

        tsslWPM.Text   = $"WPM: {(any ? s.WPM.ToString("F0")  : "—")}";
        tsslKPM.Text   = $"KPM: {(any ? s.KPM.ToString("F0")  : "—")}";
        tsslTotal.Text = $"Toplam: {s.TotalKeyPresses} tuş";

        chartPanel.UpdateData(
            s.KeyFrequency.OrderByDescending(kv => kv.Value).Take(10).Select(kv => (kv.Key, kv.Value)));
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  DURUM GÖSTERGESİ
    // ══════════════════════════════════════════════════════════════════════════
    private void UpdateStatusBar()
    {
        if (_isRecording && _isFocused)
        {
            tsslStatus.Text      = "●  Aktif — Kayıt Devam Ediyor";
            tsslStatus.ForeColor = Color.LimeGreen;
            tsbBaslat.Enabled    = false;
            tsbDurdur.Enabled    = true;
        }
        else if (_isRecording && !_isFocused)
        {
            tsslStatus.Text      = "⚠  Pencere odak dışı — Güvenlik gereği kayıt duraklatıldı";
            tsslStatus.ForeColor = Color.Orange;
        }
        else
        {
            tsslStatus.Text      = "■  Durduruldu";
            tsslStatus.ForeColor = Color.OrangeRed;
            tsbBaslat.Enabled    = true;
            tsbDurdur.Enabled    = false;
        }
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  FOCUS GUARD
    // ══════════════════════════════════════════════════════════════════════════
    private void OnFormDeactivated(object? sender, EventArgs e)
    {
        _isFocused = false;
        if (_isRecording) { _wasPausedByFocusLoss = true; UpdateStatusBar(); }
    }

    private void OnFormActivated(object? sender, EventArgs e)
    {
        _isFocused = true;
        if (_wasPausedByFocusLoss) _wasPausedByFocusLoss = false;
        UpdateStatusBar();
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  DIŞA AKTARIM
    // ══════════════════════════════════════════════════════════════════════════
    private void ExportLog(string format)
    {
        if (_allEntries.Count == 0)
        {
            MessageBox.Show("Dışa aktarılacak kayıt yok.", "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string filter = format switch
        {
            "txt"  => "Metin Dosyası (*.txt)|*.txt",
            "csv"  => "CSV Dosyası (*.csv)|*.csv",
            "json" => "JSON Dosyası (*.json)|*.json",
            _      => "Tüm Dosyalar (*.*)|*.*"
        };

        using var dlg = new SaveFileDialog
        {
            Filter           = filter,
            FileName         = $"KeyLog_{DateTime.Now:yyyyMMdd_HHmmss}.{format}",
            Title            = $"{format.ToUpper()} Olarak Kaydet",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
        };

        if (dlg.ShowDialog() != DialogResult.OK) return;

        try
        {
            switch (format)
            {
                case "txt":  _exporter.ExportTxt(_allEntries,  dlg.FileName); break;
                case "csv":  _exporter.ExportCsv(_allEntries,  dlg.FileName); break;
                case "json": _exporter.ExportJson(_allEntries, dlg.FileName); break;
            }
            MessageBox.Show($"Kaydedildi:\n{dlg.FileName}", "Başarılı",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Hata: {ex.Message}", "Kaydetme Hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
