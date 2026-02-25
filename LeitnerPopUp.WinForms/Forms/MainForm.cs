using System.Runtime.InteropServices;
using LeitnerPopUp.Core.Contracts;
using LeitnerPopUp.WinForms.Configuration;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace LeitnerPopUp.WinForms.Forms;

public sealed class MainForm : MaterialForm
{
    private const int WmHotKey = 0x0312;
    private const int HotkeyId = 0x4A57;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly WinFormsSettings _settings;
    private readonly MaterialSkinManager _skinManager;
    private readonly NotifyIcon _notifyIcon;
    private readonly System.Windows.Forms.Timer _popupTimer;
    private readonly System.Windows.Forms.Timer _dashboardTimer;

    private readonly Label _lblTotal;
    private readonly Label _lblDue;
    private readonly DataGridView _dueGrid;

    private readonly TextBox _txtWord;
    private readonly TextBox _txtTranslation;

    private readonly Label _lblInterval;
    private readonly Label _lblRefresh;
    private readonly Label _lblHotkey;
    private readonly NumericUpDown _numInterval;
    private readonly NumericUpDown _numRefresh;
    private readonly CheckBox _chkStartup;
    private readonly CheckBox _chkDarkMode;

    private bool _isCheckingPopup;
    private bool _popupOpen;
    private bool _isExiting;
    private bool _isAddingFromHotkey;
    private bool _hotkeyRegistered;

    public MainForm(IServiceScopeFactory scopeFactory, WinFormsSettings settings)
    {
        _scopeFactory = scopeFactory;
        _settings = settings;

        Text = "Leitner PopUp";
        StartPosition = FormStartPosition.CenterScreen;
        Width = 1020;
        Height = 700;

        _skinManager = MaterialSkinManager.Instance;
        _skinManager.AddFormToManage(this);
        _skinManager.ColorScheme = new ColorScheme(Primary.Indigo600, Primary.Indigo700, Primary.Indigo100, Accent.Teal400, TextShade.WHITE);
        ApplyTheme();

        var tabSelector = new MaterialTabSelector
        {
            Dock = DockStyle.Top,
            Height = 44,
            BaseTabControl = null
        };

        var tabControl = new MaterialTabControl
        {
            Dock = DockStyle.Fill,
            Location = new Point(0, 108)
        };

        var dashboardTab = new TabPage("Dashboard");
        var wordsTab = new TabPage("Words");
        var settingsTab = new TabPage("Settings");

        tabControl.TabPages.Add(dashboardTab);
        tabControl.TabPages.Add(wordsTab);
        tabControl.TabPages.Add(settingsTab);
        tabSelector.BaseTabControl = tabControl;

        BuildDashboardTab(dashboardTab, out _lblTotal, out _lblDue, out _dueGrid);
        BuildWordsTab(wordsTab, out _txtWord, out _txtTranslation);
        BuildSettingsTab(settingsTab, out _numInterval, out _numRefresh, out _chkStartup, out _chkDarkMode, out _lblInterval, out _lblRefresh, out _lblHotkey);

        Controls.Add(tabControl);
        Controls.Add(tabSelector);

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

        Resize += OnResizeToTray;
        FormClosing += OnFormClosing;
        Load += OnLoadAsync;
    }

    private void BuildDashboardTab(TabPage tab, out Label lblTotal, out Label lblDue, out DataGridView dueGrid)
    {
        tab.Padding = new Padding(18);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var headerPanel = new Panel { Dock = DockStyle.Top, Height = 46 };

        var title = new Label
        {
            Text = "Learning Dashboard",
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(0, 8)
        };

        var popupNowButton = new MaterialButton
        {
            Text = "Popup Now",
            Width = 120,
            Height = 36,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(820, 5)
        };
        popupNowButton.Click += async (_, _) => await CheckAndShowPopupAsync(force: true);

        headerPanel.Controls.Add(title);
        headerPanel.Controls.Add(popupNowButton);
        headerPanel.Resize += (_, _) => popupNowButton.Left = headerPanel.Width - popupNowButton.Width;

        var statsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 56,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 6, 0, 0)
        };

        lblTotal = new Label
        {
            Text = "Total Words: -",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 28, 0)
        };

        lblDue = new Label
        {
            Text = "Due Now: -",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0)
        };

        statsPanel.Controls.Add(lblTotal);
        statsPanel.Controls.Add(lblDue);

        dueGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BorderStyle = BorderStyle.None,
            BackgroundColor = Color.White,
            GridColor = Color.Gainsboro,
            Font = new Font("Segoe UI", 10)
        };
        dueGrid.Columns.Add("Word", "Word");
        dueGrid.Columns.Add("Level", "Level");
        dueGrid.Columns.Add("NextReview", "Next Review");

        layout.Controls.Add(headerPanel, 0, 0);
        layout.Controls.Add(statsPanel, 0, 1);
        layout.Controls.Add(dueGrid, 0, 2);

        tab.Controls.Add(layout);
    }

    private void BuildWordsTab(TabPage tab, out TextBox txtWord, out TextBox txtTranslation)
    {
        tab.Padding = new Padding(18);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 1,
            RowCount = 6,
            Width = 560,
            AutoSize = true
        };

        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var title = new Label
        {
            Text = "Add New Word",
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 14)
        };

        var wordLabel = new Label { Text = "Word", AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = new Padding(0, 0, 0, 4) };
        txtWord = new TextBox { Width = 480, Height = 32, Font = new Font("Segoe UI", 11), Margin = new Padding(0, 0, 0, 12) };

        var translationLabel = new Label { Text = "Translation (optional)", AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = new Padding(0, 0, 0, 4) };
        txtTranslation = new TextBox { Width = 480, Height = 32, Font = new Font("Segoe UI", 11), Margin = new Padding(0, 0, 0, 14) };

        var addButton = new MaterialButton
        {
            Text = "Add Word",
            Width = 130,
            Height = 36,
            Margin = new Padding(0, 0, 0, 14)
        };
        addButton.Click += async (_, _) => await AddWordAsync();

        var hint = new Label
        {
            Text = "Quick add workflow: Ctrl+C in any app, then Ctrl+Shift+Z.",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Font = new Font("Segoe UI", 9)
        };

        layout.Controls.Add(title);
        layout.Controls.Add(wordLabel);
        layout.Controls.Add(txtWord);
        layout.Controls.Add(translationLabel);
        layout.Controls.Add(txtTranslation);
        layout.Controls.Add(addButton);
        layout.Controls.Add(hint);

        tab.Controls.Add(layout);
    }

    private void BuildSettingsTab(
        TabPage tab,
        out NumericUpDown numInterval,
        out NumericUpDown numRefresh,
        out CheckBox chkStartup,
        out CheckBox chkDarkMode,
        out Label lblInterval,
        out Label lblRefresh,
        out Label lblHotkey)
    {
        tab.Padding = new Padding(18);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            RowCount = 8,
            Width = 700,
            AutoSize = true
        };

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));

        var title = new Label
        {
            Text = "Settings",
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 14)
        };

        layout.Controls.Add(title, 0, 0);
        layout.SetColumnSpan(title, 2);

        layout.Controls.Add(new Label { Text = "Popup interval (minutes)", AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = new Padding(0, 4, 0, 4) }, 0, 1);
        numInterval = new NumericUpDown { Width = 120, Minimum = 1, Maximum = 180, Value = Math.Max(1, _settings.PopupIntervalMinutes), Font = new Font("Segoe UI", 10), Margin = new Padding(0, 0, 0, 8) };
        layout.Controls.Add(numInterval, 1, 1);

        layout.Controls.Add(new Label { Text = "Dashboard refresh (seconds)", AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = new Padding(0, 4, 0, 4) }, 0, 2);
        numRefresh = new NumericUpDown { Width = 120, Minimum = 5, Maximum = 300, Value = Math.Max(5, _settings.DashboardRefreshSeconds), Font = new Font("Segoe UI", 10), Margin = new Padding(0, 0, 0, 8) };
        layout.Controls.Add(numRefresh, 1, 2);

        chkStartup = new CheckBox
        {
            Text = "Check due words on startup",
            AutoSize = true,
            Checked = _settings.CheckOnStartup,
            Font = new Font("Segoe UI", 10),
            Margin = new Padding(0, 4, 0, 4)
        };
        layout.Controls.Add(chkStartup, 0, 3);
        layout.SetColumnSpan(chkStartup, 2);

        chkDarkMode = new CheckBox
        {
            Text = "Enable dark mode",
            AutoSize = true,
            Checked = _settings.EnableDarkMode,
            Font = new Font("Segoe UI", 10),
            Margin = new Padding(0, 0, 0, 8)
        };
        layout.Controls.Add(chkDarkMode, 0, 4);
        layout.SetColumnSpan(chkDarkMode, 2);

        var applyButton = new MaterialButton
        {
            Text = "Apply Settings",
            Width = 150,
            Height = 36,
            Margin = new Padding(0, 4, 0, 12)
        };
        applyButton.Click += (_, _) => ApplySettings();
        layout.Controls.Add(applyButton, 0, 5);

        lblInterval = new Label { Text = $"Current popup interval: {Math.Max(1, _settings.PopupIntervalMinutes)} minute(s)", AutoSize = true, Font = new Font("Segoe UI", 9), Margin = new Padding(0, 0, 0, 3) };
        layout.Controls.Add(lblInterval, 0, 6);
        layout.SetColumnSpan(lblInterval, 2);

        lblRefresh = new Label { Text = $"Current refresh: {Math.Max(5, _settings.DashboardRefreshSeconds)} second(s)", AutoSize = true, Font = new Font("Segoe UI", 9), Margin = new Padding(0, 0, 0, 3) };
        layout.Controls.Add(lblRefresh, 0, 7);
        layout.SetColumnSpan(lblRefresh, 2);

        lblHotkey = new Label { Text = "Global Add Hotkey: registering...", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(0, 3, 0, 0) };
        layout.Controls.Add(lblHotkey, 0, 8);
        layout.SetColumnSpan(lblHotkey, 2);

        tab.Controls.Add(layout);
    }

    private async void OnLoadAsync(object? sender, EventArgs e)
    {
        RegisterHotkey();

        _popupTimer.Start();
        _dashboardTimer.Start();
        await RefreshDashboardAsync();

        if (_settings.CheckOnStartup)
        {
            await CheckAndShowPopupAsync();
        }
    }

    private void ApplyTheme()
    {
        _skinManager.Theme = _settings.EnableDarkMode
            ? MaterialSkinManager.Themes.DARK
            : MaterialSkinManager.Themes.LIGHT;
    }

    private void RegisterHotkey()
    {
        if (RegisterHotKey(Handle, HotkeyId, ModControl | ModShift, (uint)Keys.Z))
        {
            _hotkeyRegistered = true;
            _lblHotkey.Text = "Global Add Hotkey: Ctrl + Shift + Z";
            return;
        }

        if (RegisterHotKey(Handle, HotkeyId, ModControl | ModAlt, (uint)Keys.Z))
        {
            _hotkeyRegistered = true;
            _lblHotkey.Text = "Global Add Hotkey: Ctrl + Alt + Z (fallback)";
            _notifyIcon.ShowBalloonTip(2600, "Leitner PopUp", "Ctrl+Shift+Z busy. Using Ctrl+Alt+Z.", ToolTipIcon.Info);
            return;
        }

        _hotkeyRegistered = false;
        _lblHotkey.Text = "Global Add Hotkey: unavailable";
        _notifyIcon.ShowBalloonTip(3000, "Leitner PopUp", "Could not register global hotkey.", ToolTipIcon.Warning);
    }

    private async Task AddWordAsync()
    {
        var word = _txtWord.Text.Trim();
        var translation = _txtTranslation.Text.Trim();

        try
        {
            await AddWordCoreAsync(word, string.IsNullOrWhiteSpace(translation) ? null : translation);

            _txtWord.Clear();
            _txtTranslation.Clear();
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
        var minutes = (int)_numInterval.Value;
        var refresh = (int)_numRefresh.Value;

        _settings.PopupIntervalMinutes = minutes;
        _settings.DashboardRefreshSeconds = refresh;
        _settings.CheckOnStartup = _chkStartup.Checked;
        _settings.EnableDarkMode = _chkDarkMode.Checked;

        _popupTimer.Interval = minutes * 60 * 1000;
        _dashboardTimer.Interval = refresh * 1000;

        _lblInterval.Text = $"Current popup interval: {minutes} minute(s)";
        _lblRefresh.Text = $"Current refresh: {refresh} second(s)";

        ApplyTheme();
        _notifyIcon.ShowBalloonTip(1800, "Leitner PopUp", "Settings applied.", ToolTipIcon.Info);
    }

    private async Task RefreshDashboardAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();

        var total = await service.GetTotalWordsAsync();
        var due = await service.GetDueWordsAsync(DateTime.UtcNow, 25);

        _lblTotal.Text = $"Total Words: {total}";
        _lblDue.Text = $"Due Now: {due.Count}";

        _dueGrid.Rows.Clear();
        foreach (var item in due)
        {
            _dueGrid.Rows.Add(item.Text, item.Level, item.NextReviewAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
        }

        if (_dueGrid.Rows.Count == 0)
        {
            _dueGrid.Rows.Add("No due words now.", "-", "-");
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

            var dueWords = await service.GetDueWordsAsync(DateTime.UtcNow, 1);
            if (dueWords.Count == 0)
            {
                if (force)
                {
                    MessageBox.Show("No due words right now.", "Leitner", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                return;
            }

            var card = dueWords[0];
            _popupOpen = true;

            try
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

    private void OnResizeToTray(object? sender, EventArgs e)
    {
        if (WindowState == FormWindowState.Minimized)
        {
            Hide();
            _notifyIcon.ShowBalloonTip(1800, "Leitner PopUp", "Still running in background.", ToolTipIcon.Info);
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

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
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
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
