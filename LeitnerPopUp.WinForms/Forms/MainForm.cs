using System.Runtime.InteropServices;
using LeitnerPopUp.Core.Configuration;
using LeitnerPopUp.Core.Contracts;
using LeitnerPopUp.Core.Entities;
using LeitnerPopUp.WinForms.Controls;
using LeitnerPopUp.WinForms.Configuration;
using LeitnerPopUp.WinForms.Services;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace LeitnerPopUp.WinForms.Forms;

public sealed partial class MainForm : MaterialForm
{
    private enum DashboardFilterMode
    {
        Today,
        All,
        Level
    }

    private const int WmHotKey = 0x0312;
    private const int HotkeyId = 0x4A57;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly WinFormsSettings _settings;
    private readonly LeitnerSettings _leitnerSettings;
    private readonly IWinFormsSettingsStore _settingsStore;
    private readonly MaterialSkinManager _skinManager;
    private readonly NotifyIcon _notifyIcon;
    private readonly System.Windows.Forms.Timer _popupTimer;
    private readonly System.Windows.Forms.Timer _dashboardTimer;
    private readonly Dictionary<MaterialButton, (DashboardFilterMode mode, int? level)> _filterMap = [];
    private readonly ThemedScrollBar _gridVScroll;
    private readonly ThemedScrollBar _gridHScroll;
    private readonly Panel _gridCornerPanel;
    private readonly TableLayoutPanel _gridLayoutPanel;
    private readonly Panel _filterViewportPanel;
    private readonly ThemedScrollBar _filterHScroll;
    private readonly MouseWheelMessageFilter _mouseWheelFilter;

    private DashboardFilterMode _activeFilter = DashboardFilterMode.Today;
    private int? _activeLevel;

    private bool _isCheckingPopup;
    private bool _popupOpen;
    private bool _isExiting;
    private bool _isAddingFromHotkey;
    private bool _hotkeyRegistered;
    private bool _isSyncingGridScroll;

    public MainForm(
        IServiceScopeFactory scopeFactory,
        WinFormsSettings settings,
        LeitnerSettings leitnerSettings,
        IWinFormsSettingsStore settingsStore)
    {
        _scopeFactory = scopeFactory;
        _settings = settings;
        _leitnerSettings = leitnerSettings;
        _settingsStore = settingsStore;

        InitializeComponent();

        _skinManager = MaterialSkinManager.Instance;
        _skinManager.AddFormToManage(this);
        _skinManager.ColorScheme = new ColorScheme(Primary.Indigo600, Primary.Indigo700, Primary.Indigo100, Accent.Teal400, TextShade.WHITE);

        _gridVScroll = new ThemedScrollBar
        {
            Orientation = Orientation.Vertical,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        _gridHScroll = new ThemedScrollBar
        {
            Orientation = Orientation.Horizontal,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        _gridCornerPanel = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        _gridLayoutPanel = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _gridLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _gridLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 12F));
        _gridLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _gridLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 12F));

        _filterViewportPanel = new Panel
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _filterHScroll = new ThemedScrollBar
        {
            Orientation = Orientation.Horizontal,
            Height = 10,
            Margin = Padding.Empty
        };

        SetupFilterScroller();
        SetupCustomGridScrollbars();
        _mouseWheelFilter = new MouseWheelMessageFilter(this);
        Application.AddMessageFilter(_mouseWheelFilter);

        ConfigureDashboardGridBase();
        ApplyTheme();

        materialTabSelectorMain.BaseTabControl = materialTabControlMain;

        numPopupInterval.Value = Math.Max(1, _settings.PopupIntervalMinutes);
        numReviewBatch.Value = Math.Max(1, _settings.ReviewBatchSize);
        numDashboardRefresh.Value = Math.Max(5, _settings.DashboardRefreshSeconds);
        chkStartup.Checked = _settings.CheckOnStartup;
        chkDarkMode.Checked = _settings.EnableDarkMode;

        lblIntervalValue.Text = $"Current popup interval: {Math.Max(1, _settings.PopupIntervalMinutes)} minute(s)";
        lblBatchValue.Text = $"Current batch size: {Math.Max(1, _settings.ReviewBatchSize)} word(s)";
        lblRefreshValue.Text = $"Current refresh: {Math.Max(5, _settings.DashboardRefreshSeconds)} second(s)";

        var trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("Open", null, (_, _) => RestoreFromTray());
        trayMenu.Items.Add("Exit", null, (_, _) => ExitApplication());

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Information,
            Text = "Leitner PopUp",
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => RestoreFromTray();

        _popupTimer = new System.Windows.Forms.Timer
        {
            Interval = Math.Max(1, _settings.PopupIntervalMinutes) * 60 * 1000
        };
        _popupTimer.Tick += async (_, _) => await CheckAndShowPopupAsync();

        _dashboardTimer = new System.Windows.Forms.Timer
        {
            Interval = Math.Max(5, _settings.DashboardRefreshSeconds) * 1000
        };
        _dashboardTimer.Tick += async (_, _) => await RefreshDashboardAsync();

        Load += MainForm_Load;
        Resize += MainForm_Resize;
        FormClosing += MainForm_FormClosing;

        btnPopupNow.Click += async (_, _) => await CheckAndShowPopupAsync(force: true);
        btnAddWord.Click += async (_, _) => await AddWordAsync();
        btnApplySettings.Click += (_, _) => ApplySettings();
        btnDeleteSelected.Click += async (_, _) => await DeleteSelectedWordAsync();
        btnExportWords.Click += async (_, _) => await ExportWordsAsync();
        btnImportWords.Click += async (_, _) => await ImportWordsAsync();
    }

    private async void MainForm_Load(object? sender, EventArgs e)
    {
        BuildFilterButtons();
        RegisterHotkey();

        _popupTimer.Start();
        _dashboardTimer.Start();
        await RefreshDashboardAsync();

        if (_settings.CheckOnStartup)
        {
            await CheckAndShowPopupAsync();
        }
    }

    private void MainForm_Resize(object? sender, EventArgs e)
    {
        if (WindowState == FormWindowState.Minimized)
        {
            Hide();
            _notifyIcon.ShowBalloonTip(1800, "Leitner PopUp", "Still running in background.", ToolTipIcon.Info);
        }
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_isExiting)
        {
            e.Cancel = true;
            WindowState = FormWindowState.Minimized;
            Hide();
            return;
        }

        if (_hotkeyRegistered)
        {
            UnregisterHotKey(Handle, HotkeyId);
        }

        _popupTimer.Stop();
        _dashboardTimer.Stop();
        Application.RemoveMessageFilter(_mouseWheelFilter);
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }

    private void BuildFilterButtons()
    {
        flpFilterButtons.Controls.Clear();
        _filterMap.Clear();

        AddFilterButton("Today", DashboardFilterMode.Today, null);
        AddFilterButton("All", DashboardFilterMode.All, null);

        for (var level = 1; level <= _leitnerSettings.LevelIntervalsDays.Count; level++)
        {
            AddFilterButton($"Level {level}", DashboardFilterMode.Level, level);
        }

        HighlightActiveFilter();
        RecalculateFilterScrollRange();
    }

    private void AddFilterButton(string text, DashboardFilterMode mode, int? level)
    {
        var button = new MaterialButton
        {
            Text = text,
            AutoSize = false,
            Size = new Size(110, 36),
            Margin = new Padding(4, 4, 4, 4),
            Type = MaterialButton.MaterialButtonType.Outlined
        };

        button.Click += async (_, _) =>
        {
            _activeFilter = mode;
            _activeLevel = level;
            HighlightActiveFilter();
            await RefreshDashboardAsync();
        };
        button.MouseWheel += (_, e) => ScrollFilterByWheel(e.Delta);

        _filterMap[button] = (mode, level);
        flpFilterButtons.Controls.Add(button);
        RecalculateFilterScrollRange();
    }

    private void HighlightActiveFilter()
    {
        foreach (var kvp in _filterMap)
        {
            var (mode, level) = kvp.Value;
            var selected = mode == _activeFilter && level == _activeLevel;
            kvp.Key.Type = selected
                ? MaterialButton.MaterialButtonType.Contained
                : MaterialButton.MaterialButtonType.Outlined;
            kvp.Key.UseAccentColor = selected;
        }
    }

    private void ApplyTheme()
    {
        _skinManager.Theme = _settings.EnableDarkMode
            ? MaterialSkinManager.Themes.DARK
            : MaterialSkinManager.Themes.LIGHT;
        ApplyGridTheme();
        _gridVScroll.DarkMode = _settings.EnableDarkMode;
        _gridHScroll.DarkMode = _settings.EnableDarkMode;
        _filterHScroll.DarkMode = _settings.EnableDarkMode;
        _gridCornerPanel.BackColor = _settings.EnableDarkMode
            ? Color.FromArgb(38, 38, 38)
            : Color.FromArgb(242, 245, 248);
        _filterViewportPanel.BackColor = _settings.EnableDarkMode
            ? Color.FromArgb(34, 34, 34)
            : Color.FromArgb(250, 252, 255);
    }

    private void ConfigureDashboardGridBase()
    {
        dgvDueWords.EnableHeadersVisualStyles = false;
        dgvDueWords.BorderStyle = BorderStyle.None;
        dgvDueWords.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        dgvDueWords.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dgvDueWords.RowHeadersVisible = false;
        dgvDueWords.MultiSelect = false;
        dgvDueWords.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvDueWords.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvDueWords.ScrollBars = ScrollBars.None;
        dgvDueWords.RowTemplate.Height = 42;
        dgvDueWords.ColumnHeadersHeight = 44;
        dgvDueWords.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        dgvDueWords.DefaultCellStyle.Padding = new Padding(10, 0, 10, 0);
        dgvDueWords.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 10, 0);
        dgvDueWords.DefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Regular);
        dgvDueWords.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
        flpFilterButtons.AutoScroll = false;
        flpFilterButtons.WrapContents = false;
        flpFilterButtons.AutoSize = true;
        flpFilterButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpFilterButtons.MouseWheel += (_, e) => ScrollFilterByWheel(e.Delta);
        _filterViewportPanel.MouseWheel += (_, e) => ScrollFilterByWheel(e.Delta);

        dgvDueWords.Scroll += (_, _) => SyncGridScrollbarsFromGrid();
        dgvDueWords.RowsAdded += (_, _) => SyncGridScrollbarsFromGrid();
        dgvDueWords.RowsRemoved += (_, _) => SyncGridScrollbarsFromGrid();
        dgvDueWords.SizeChanged += (_, _) => SyncGridScrollbarsFromGrid();
        dgvDueWords.ColumnWidthChanged += (_, _) => SyncGridScrollbarsFromGrid();
        dgvDueWords.Sorted += (_, _) => SyncGridScrollbarsFromGrid();
    }

    private void ApplyGridTheme()
    {
        var isDark = _settings.EnableDarkMode;

        var backColor = isDark ? Color.FromArgb(33, 33, 33) : Color.White;
        var altBackColor = isDark ? Color.FromArgb(39, 39, 39) : Color.FromArgb(248, 250, 252);
        var headerBackColor = isDark ? Color.FromArgb(26, 26, 26) : Color.FromArgb(238, 242, 248);
        var foreColor = isDark ? Color.FromArgb(236, 239, 241) : Color.FromArgb(35, 39, 47);
        var subtleForeColor = isDark ? Color.FromArgb(207, 216, 220) : Color.FromArgb(73, 80, 91);
        var selectionBackColor = isDark ? Color.FromArgb(0, 121, 107) : Color.FromArgb(225, 245, 254);
        var selectionForeColor = isDark ? Color.White : Color.FromArgb(8, 30, 61);
        var gridColor = isDark ? Color.FromArgb(56, 56, 56) : Color.FromArgb(228, 233, 240);

        dgvDueWords.BackgroundColor = backColor;
        dgvDueWords.GridColor = gridColor;

        dgvDueWords.DefaultCellStyle.BackColor = backColor;
        dgvDueWords.DefaultCellStyle.ForeColor = foreColor;
        dgvDueWords.DefaultCellStyle.SelectionBackColor = selectionBackColor;
        dgvDueWords.DefaultCellStyle.SelectionForeColor = selectionForeColor;
        dgvDueWords.DefaultCellStyle.WrapMode = DataGridViewTriState.False;

        dgvDueWords.AlternatingRowsDefaultCellStyle.BackColor = altBackColor;
        dgvDueWords.AlternatingRowsDefaultCellStyle.ForeColor = foreColor;
        dgvDueWords.AlternatingRowsDefaultCellStyle.SelectionBackColor = selectionBackColor;
        dgvDueWords.AlternatingRowsDefaultCellStyle.SelectionForeColor = selectionForeColor;

        dgvDueWords.ColumnHeadersDefaultCellStyle.BackColor = headerBackColor;
        dgvDueWords.ColumnHeadersDefaultCellStyle.ForeColor = subtleForeColor;
        dgvDueWords.ColumnHeadersDefaultCellStyle.SelectionBackColor = headerBackColor;
        dgvDueWords.ColumnHeadersDefaultCellStyle.SelectionForeColor = subtleForeColor;

        dgvDueWords.RowsDefaultCellStyle.BackColor = backColor;
        dgvDueWords.RowsDefaultCellStyle.ForeColor = foreColor;
        dgvDueWords.RowsDefaultCellStyle.SelectionBackColor = selectionBackColor;
        dgvDueWords.RowsDefaultCellStyle.SelectionForeColor = selectionForeColor;
    }

    private void RegisterHotkey()
    {
        if (RegisterHotKey(Handle, HotkeyId, ModControl | ModShift, (uint)Keys.Z))
        {
            _hotkeyRegistered = true;
            lblHotkeyStatus.Text = "Global Add Hotkey: Ctrl + Shift + Z";
            return;
        }

        if (RegisterHotKey(Handle, HotkeyId, ModControl | ModAlt, (uint)Keys.Z))
        {
            _hotkeyRegistered = true;
            lblHotkeyStatus.Text = "Global Add Hotkey: Ctrl + Alt + Z (fallback)";
            _notifyIcon.ShowBalloonTip(2600, "Leitner PopUp", "Ctrl+Shift+Z busy. Using Ctrl+Alt+Z.", ToolTipIcon.Info);
            return;
        }

        _hotkeyRegistered = false;
        lblHotkeyStatus.Text = "Global Add Hotkey: unavailable";
        _notifyIcon.ShowBalloonTip(3000, "Leitner PopUp", "Could not register global hotkey.", ToolTipIcon.Warning);
    }

    private async Task AddWordAsync()
    {
        var word = txtWord.Text.Trim();
        var translation = txtTranslation.Text.Trim();

        try
        {
            await AddWordCoreAsync(word, string.IsNullOrWhiteSpace(translation) ? null : translation);
            txtWord.Clear();
            txtTranslation.Clear();
            await RefreshDashboardAsync();
            MessageBox.Show("Word added.", "Leitner", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Add Word Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task AddWordCoreAsync(string word, string? translation)
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();
        await service.AddWordAsync(word, translation, DateTime.UtcNow);
    }

    private void ApplySettings()
    {
        var minutes = (int)numPopupInterval.Value;
        var batch = (int)numReviewBatch.Value;
        var refresh = (int)numDashboardRefresh.Value;

        _settings.PopupIntervalMinutes = minutes;
        _settings.ReviewBatchSize = batch;
        _settings.DashboardRefreshSeconds = refresh;
        _settings.CheckOnStartup = chkStartup.Checked;
        _settings.EnableDarkMode = chkDarkMode.Checked;

        _popupTimer.Interval = minutes * 60 * 1000;
        _dashboardTimer.Interval = refresh * 1000;

        lblIntervalValue.Text = $"Current popup interval: {minutes} minute(s)";
        lblBatchValue.Text = $"Current batch size: {batch} word(s)";
        lblRefreshValue.Text = $"Current refresh: {refresh} second(s)";

        ApplyTheme();
        try
        {
            _settingsStore.Save(_settings);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Settings could not be saved.\n{ex.Message}", "Settings Save Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        _notifyIcon.ShowBalloonTip(1800, "Leitner PopUp", "Settings applied.", ToolTipIcon.Info);
    }

    private async Task RefreshDashboardAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();
        var now = DateTime.UtcNow;

        lblTotalValue.Text = $"Total Words: {await service.GetTotalWordsAsync()}";
        lblDueValue.Text = $"Due Now: {(await service.GetDueWordsAsync(now, 500)).Count}";

        IReadOnlyList<WordCard> words = _activeFilter switch
        {
            DashboardFilterMode.All => await service.GetAllWordsAsync(),
            DashboardFilterMode.Level when _activeLevel.HasValue => await service.GetWordsByLevelAsync(_activeLevel.Value),
            _ => await service.GetDueTodayWordsAsync(now)
        };

        dgvDueWords.Rows.Clear();
        foreach (var word in words)
        {
            dgvDueWords.Rows.Add(word.Id, word.Text, word.Level, word.NextReviewAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
        }

        if (dgvDueWords.Rows.Count == 0)
        {
            dgvDueWords.Rows.Add(Guid.Empty, "No words for current filter.", "-", "-");
        }

        SyncGridScrollbarsFromGrid();
    }

    private async Task DeleteSelectedWordAsync()
    {
        if (dgvDueWords.SelectedRows.Count == 0)
        {
            return;
        }

        var idObj = dgvDueWords.SelectedRows[0].Cells["colId"].Value;
        if (idObj is not Guid wordId || wordId == Guid.Empty)
        {
            return;
        }

        var confirm = MessageBox.Show(
            "Delete selected word permanently?",
            "Delete Word",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();
        await service.DeleteWordAsync(wordId);

        await RefreshDashboardAsync();
    }

    private async Task ExportWordsAsync()
    {
        try
        {
            using var saveDialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                DefaultExt = "csv",
                AddExtension = true,
                FileName = $"leitner-words-{DateTime.Now:yyyyMMdd-HHmm}.csv",
                Title = "Export Words to CSV"
            };

            if (saveDialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            using var scope = _scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();
            var csv = await service.ExportWordsToCsvAsync();
            await File.WriteAllTextAsync(saveDialog.FileName, csv);

            lblImportExportStatus.Text = $"Exported successfully: {Path.GetFileName(saveDialog.FileName)}";
            _notifyIcon.ShowBalloonTip(1800, "Leitner PopUp", "Words exported to CSV.", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            lblImportExportStatus.Text = "Export failed.";
            MessageBox.Show(ex.Message, "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task ImportWordsAsync()
    {
        try
        {
            using var openDialog = new OpenFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                Multiselect = false,
                Title = "Import Words from CSV"
            };

            if (openDialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            var csv = await File.ReadAllTextAsync(openDialog.FileName);

            using var scope = _scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();
            var result = await service.ImportWordsFromCsvAsync(csv, DateTime.UtcNow);

            lblImportExportStatus.Text =
                $"Imported: {result.ImportedCount} | Skipped: {result.SkippedCount} | Invalid: {result.InvalidCount}";

            await RefreshDashboardAsync();
            _notifyIcon.ShowBalloonTip(2200, "Leitner PopUp", "Import completed.", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            lblImportExportStatus.Text = "Import failed.";
            MessageBox.Show(ex.Message, "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task CheckAndShowPopupAsync(bool force = false)
    {
        if (_isCheckingPopup || _popupOpen)
        {
            return;
        }

        _isCheckingPopup = true;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();

            var dueWords = await service.GetDueWordsAsync(DateTime.UtcNow, Math.Max(1, _settings.ReviewBatchSize));
            if (dueWords.Count == 0)
            {
                if (force)
                {
                    MessageBox.Show("No due words right now.", "Leitner", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                return;
            }

            _popupOpen = true;
            try
            {
                foreach (var card in dueWords)
                {
                    using var popup = new WordPopupForm(card.Text, _settings.EnableDarkMode);
                    var result = popup.ShowDialog();

                    if (result == DialogResult.Yes)
                    {
                        await service.ReviewWordAsync(card.Id, remembered: true, DateTime.UtcNow);
                    }
                    else if (result == DialogResult.No)
                    {
                        await service.ReviewWordAsync(card.Id, remembered: false, DateTime.UtcNow);
                    }
                }
            }
            finally
            {
                _popupOpen = false;
            }

            await RefreshDashboardAsync();
        }
        catch (Exception ex)
        {
            _notifyIcon.ShowBalloonTip(2500, "Leitner Error", ex.Message, ToolTipIcon.Warning);
        }
        finally
        {
            _isCheckingPopup = false;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotKey && m.WParam == (IntPtr)HotkeyId)
        {
            _ = HandleGlobalAddHotkeyAsync();
        }

        base.WndProc(ref m);
    }

    private async Task HandleGlobalAddHotkeyAsync()
    {
        if (_isAddingFromHotkey)
        {
            return;
        }

        _isAddingFromHotkey = true;

        try
        {
            var clipboardText = TryGetClipboardText()?.Trim();
            if (string.IsNullOrWhiteSpace(clipboardText))
            {
                _notifyIcon.ShowBalloonTip(2200, "Leitner PopUp", "Clipboard is empty. Copy a word first (Ctrl+C).", ToolTipIcon.Info);
                return;
            }

            await AddWordCoreAsync(clipboardText, null);
            await RefreshDashboardAsync();
            _notifyIcon.ShowBalloonTip(2000, "Leitner PopUp", $"Added from clipboard: {clipboardText}", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            _notifyIcon.ShowBalloonTip(2600, "Leitner PopUp", ex.Message, ToolTipIcon.Warning);
        }
        finally
        {
            _isAddingFromHotkey = false;
        }
    }

    private static string? TryGetClipboardText()
    {
        try
        {
            return Clipboard.ContainsText() ? Clipboard.GetText() : null;
        }
        catch
        {
            return null;
        }
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _isExiting = true;
        Close();
    }

    private void SetupCustomGridScrollbars()
    {
        var oldBounds = dgvDueWords.Bounds;
        var oldAnchor = dgvDueWords.Anchor;

        tabDashboard.Controls.Remove(dgvDueWords);

        _gridLayoutPanel.Bounds = oldBounds;
        _gridLayoutPanel.Anchor = oldAnchor;
        _gridLayoutPanel.Controls.Add(dgvDueWords, 0, 0);
        _gridLayoutPanel.Controls.Add(_gridVScroll, 1, 0);
        _gridLayoutPanel.Controls.Add(_gridHScroll, 0, 1);
        _gridLayoutPanel.Controls.Add(_gridCornerPanel, 1, 1);

        dgvDueWords.Dock = DockStyle.Fill;
        dgvDueWords.Margin = Padding.Empty;

        _gridVScroll.ValueChanged += (_, _) => SyncGridFromVerticalScroll();
        _gridHScroll.ValueChanged += (_, _) => SyncGridFromHorizontalScroll();

        tabDashboard.Controls.Add(_gridLayoutPanel);
        _gridLayoutPanel.BringToFront();
    }

    private void SetupFilterScroller()
    {
        var oldBounds = flpFilterButtons.Bounds;
        var oldAnchor = flpFilterButtons.Anchor;

        tabDashboard.Controls.Remove(flpFilterButtons);

        _filterViewportPanel.Bounds = oldBounds;
        _filterViewportPanel.Anchor = oldAnchor;

        flpFilterButtons.Location = new Point(0, 0);
        flpFilterButtons.Margin = Padding.Empty;
        flpFilterButtons.Padding = new Padding(0, 2, 0, 0);

        _filterViewportPanel.Controls.Add(flpFilterButtons);
        tabDashboard.Controls.Add(_filterViewportPanel);

        _filterHScroll.Left = oldBounds.Left;
        _filterHScroll.Top = oldBounds.Bottom + 2;
        _filterHScroll.Width = oldBounds.Width;
        _filterHScroll.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _filterHScroll.ValueChanged += (_, _) => ApplyFilterHorizontalOffset();

        tabDashboard.Controls.Add(_filterHScroll);
        _filterHScroll.BringToFront();

        _filterViewportPanel.SizeChanged += (_, _) => RecalculateFilterScrollRange();
    }

    private void SyncGridScrollbarsFromGrid()
    {
        if (_isSyncingGridScroll)
        {
            return;
        }

        _isSyncingGridScroll = true;
        try
        {
            SyncVerticalScrollbar();
            SyncHorizontalScrollbar();
        }
        finally
        {
            _isSyncingGridScroll = false;
        }
    }

    private void SyncVerticalScrollbar()
    {
        var rowCount = dgvDueWords.RowCount;
        var displayedRows = dgvDueWords.DisplayedRowCount(false);
        if (rowCount == 0 || displayedRows <= 0 || rowCount <= displayedRows)
        {
            _gridVScroll.Enabled = false;
            _gridVScroll.SetRange(0, 0, 1);
            _gridVScroll.Value = 0;
            return;
        }

        var maxFirstIndex = Math.Max(0, rowCount - displayedRows);
        var firstIndex = 0;
        try
        {
            firstIndex = Math.Max(0, dgvDueWords.FirstDisplayedScrollingRowIndex);
        }
        catch
        {
            firstIndex = 0;
        }

        _gridVScroll.Enabled = true;
        _gridVScroll.SetRange(0, maxFirstIndex, displayedRows, 1);
        _gridVScroll.Value = Math.Clamp(firstIndex, 0, maxFirstIndex);
    }

    private void SyncHorizontalScrollbar()
    {
        var visibleColumnsWidth = dgvDueWords.Columns
            .Cast<DataGridViewColumn>()
            .Where(c => c.Visible)
            .Sum(c => c.Width);

        var viewportWidth = Math.Max(1, dgvDueWords.DisplayRectangle.Width);
        var maxOffset = Math.Max(0, visibleColumnsWidth - viewportWidth);
        if (maxOffset <= 0)
        {
            _gridHScroll.Enabled = false;
            _gridHScroll.SetRange(0, 0, viewportWidth, 24);
            _gridHScroll.Value = 0;
            return;
        }

        _gridHScroll.Enabled = true;
        _gridHScroll.SetRange(0, maxOffset, viewportWidth, 24);
        _gridHScroll.Value = Math.Clamp(dgvDueWords.HorizontalScrollingOffset, 0, maxOffset);
    }

    private void SyncGridFromVerticalScroll()
    {
        if (_isSyncingGridScroll || !_gridVScroll.Enabled)
        {
            return;
        }

        _isSyncingGridScroll = true;
        try
        {
            if (dgvDueWords.RowCount > 0)
            {
                dgvDueWords.FirstDisplayedScrollingRowIndex = Math.Clamp(_gridVScroll.Value, 0, dgvDueWords.RowCount - 1);
            }
        }
        catch
        {
            // Ignore invalid intermediate states while rows are being redrawn.
        }
        finally
        {
            _isSyncingGridScroll = false;
        }
    }

    private void SyncGridFromHorizontalScroll()
    {
        if (_isSyncingGridScroll || !_gridHScroll.Enabled)
        {
            return;
        }

        _isSyncingGridScroll = true;
        try
        {
            dgvDueWords.HorizontalScrollingOffset = Math.Max(0, _gridHScroll.Value);
        }
        finally
        {
            _isSyncingGridScroll = false;
        }
    }

    private void RecalculateFilterScrollRange()
    {
        if (_filterViewportPanel.Width <= 0)
        {
            return;
        }

        var contentWidth = flpFilterButtons.Controls
            .Cast<Control>()
            .Select(c => c.Right + c.Margin.Right)
            .DefaultIfEmpty(0)
            .Max();

        var viewportWidth = _filterViewportPanel.ClientSize.Width;
        var maxOffset = Math.Max(0, contentWidth - viewportWidth);
        _filterHScroll.SetRange(0, maxOffset, Math.Max(1, viewportWidth), 24);
        _filterHScroll.Enabled = maxOffset > 0;
        _filterHScroll.Value = Math.Clamp(_filterHScroll.Value, 0, maxOffset);
        ApplyFilterHorizontalOffset();
    }

    private void ApplyFilterHorizontalOffset()
    {
        flpFilterButtons.Left = -_filterHScroll.Value;
    }

    private void ScrollGridByWheel(int delta)
    {
        if (!_gridVScroll.Enabled)
        {
            return;
        }

        var step = Math.Max(1, _gridVScroll.SmallChange * 3);
        _gridVScroll.Value += delta > 0 ? -step : step;
    }

    private void ScrollFilterByWheel(int delta)
    {
        if (!_filterHScroll.Enabled)
        {
            return;
        }

        _filterHScroll.Value += delta > 0 ? -30 : 30;
    }

    private bool HandleMouseWheelMessage(int delta)
    {
        if (!Visible || WindowState == FormWindowState.Minimized)
        {
            return false;
        }

        var mouseScreen = Control.MousePosition;
        var filterViewportScreen = _filterViewportPanel.RectangleToScreen(_filterViewportPanel.ClientRectangle);
        var filterScrollScreen = _filterHScroll.RectangleToScreen(_filterHScroll.ClientRectangle);
        if (filterViewportScreen.Contains(mouseScreen) || filterScrollScreen.Contains(mouseScreen))
        {
            ScrollFilterByWheel(delta);
            return true;
        }

        var gridScreen = _gridLayoutPanel.RectangleToScreen(_gridLayoutPanel.ClientRectangle);
        if (gridScreen.Contains(mouseScreen))
        {
            ScrollGridByWheel(delta);
            return true;
        }

        return false;
    }

    private sealed class MouseWheelMessageFilter : IMessageFilter
    {
        private const int WmMouseWheel = 0x020A;
        private readonly MainForm _owner;

        public MouseWheelMessageFilter(MainForm owner)
        {
            _owner = owner;
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WmMouseWheel || !_owner.IsHandleCreated)
            {
                return false;
            }

            var delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
            return _owner.HandleMouseWheelMessage(delta);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
