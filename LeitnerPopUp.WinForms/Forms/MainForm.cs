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
    private readonly NotifyIcon _notifyIcon;
    private readonly System.Windows.Forms.Timer _popupTimer;
    private readonly System.Windows.Forms.Timer _dashboardTimer;

    private readonly Label _lblTotal;
    private readonly Label _lblDue;
    private readonly ListBox _dueList;

    private readonly TextBox _txtWord;
    private readonly TextBox _txtTranslation;

    private readonly Label _lblInterval;
    private readonly Label _lblRefresh;
    private readonly Label _lblHotkey;
    private readonly NumericUpDown _numInterval;
    private readonly NumericUpDown _numRefresh;
    private readonly CheckBox _chkStartup;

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
        Width = 980;
        Height = 680;

        var skinManager = MaterialSkinManager.Instance;
        skinManager.AddFormToManage(this);
        skinManager.Theme = MaterialSkinManager.Themes.LIGHT;
        skinManager.ColorScheme = new ColorScheme(Primary.Indigo600, Primary.Indigo700, Primary.Indigo100, Accent.Teal400, TextShade.WHITE);

        var tabSelector = new MaterialTabSelector
        {
            Dock = DockStyle.Top,
            Height = 46,
            BaseTabControl = null
        };

        var tabControl = new MaterialTabControl
        {
            Dock = DockStyle.Fill,
            Location = new Point(0, 110)
        };

        var dashboardTab = new TabPage("Dashboard");
        var wordsTab = new TabPage("Words");
        var settingsTab = new TabPage("Settings");

        tabControl.TabPages.Add(dashboardTab);
        tabControl.TabPages.Add(wordsTab);
        tabControl.TabPages.Add(settingsTab);
        tabSelector.BaseTabControl = tabControl;

        BuildDashboardTab(dashboardTab, out _lblTotal, out _lblDue, out _dueList);
        BuildWordsTab(wordsTab, out _txtWord, out _txtTranslation);
        BuildSettingsTab(settingsTab, out _numInterval, out _numRefresh, out _chkStartup, out _lblInterval, out _lblRefresh, out _lblHotkey);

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

        _popupTimer = new System.Windows.Forms.Timer();
        _popupTimer.Interval = Math.Max(1, _settings.PopupIntervalMinutes) * 60 * 1000;
        _popupTimer.Tick += async (_, _) => await CheckAndShowPopupAsync();

        _dashboardTimer = new System.Windows.Forms.Timer();
        _dashboardTimer.Interval = Math.Max(5, _settings.DashboardRefreshSeconds) * 1000;
        _dashboardTimer.Tick += async (_, _) => await RefreshDashboardAsync();

        Resize += OnResizeToTray;
        FormClosing += OnFormClosing;
        Load += OnLoadAsync;
    }

    private void BuildDashboardTab(TabPage tab, out Label lblTotal, out Label lblDue, out ListBox dueList)
    {
        tab.Padding = new Padding(16);

        var title = new Label
        {
            Text = "Learning Dashboard",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            AutoSize = true,
            Top = 12,
            Left = 12
        };

        lblTotal = new Label { Text = "Total Words: -", AutoSize = true, Top = 52, Left = 12, Font = new Font("Segoe UI", 11) };
        lblDue = new Label { Text = "Due Now: -", AutoSize = true, Top = 82, Left = 12, Font = new Font("Segoe UI", 11) };

        var listTitle = new Label
        {
            Text = "Next Due Words",
            AutoSize = true,
            Top = 122,
            Left = 12,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };

        dueList = new ListBox
        {
            Top = 147,
            Left = 12,
            Width = 880,
            Height = 420,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };

        var popupNowButton = new MaterialButton
        {
            Text = "Popup Now",
            Top = 78,
            Left = 220,
            Width = 120
        };
        popupNowButton.Click += async (_, _) => await CheckAndShowPopupAsync(force: true);

        tab.Controls.Add(title);
        tab.Controls.Add(lblTotal);
        tab.Controls.Add(lblDue);
        tab.Controls.Add(popupNowButton);
        tab.Controls.Add(listTitle);
        tab.Controls.Add(dueList);
    }

    private void BuildWordsTab(TabPage tab, out TextBox txtWord, out TextBox txtTranslation)
    {
        tab.Padding = new Padding(16);

        var title = new Label
        {
            Text = "Add Word",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            AutoSize = true,
            Top = 12,
            Left = 12
        };

        txtWord = new TextBox
        {
            PlaceholderText = "Word",
            Top = 60,
            Left = 12,
            Width = 360
        };

        txtTranslation = new TextBox
        {
            PlaceholderText = "Translation (optional)",
            Top = 95,
            Left = 12,
            Width = 360
        };

        var addButton = new MaterialButton
        {
            Text = "Add Word",
            Top = 132,
            Left = 12,
            Width = 130
        };
        addButton.Click += async (_, _) => await AddWordAsync();

        var hint = new Label
        {
            Text = "Tip: Copy text with Ctrl+C in any app, then Ctrl+Shift+Z to add from clipboard.",
            Top = 180,
            Left = 12,
            AutoSize = true,
            ForeColor = Color.DimGray
        };

        tab.Controls.Add(title);
        tab.Controls.Add(txtWord);
        tab.Controls.Add(txtTranslation);
        tab.Controls.Add(addButton);
        tab.Controls.Add(hint);
    }

    private void BuildSettingsTab(
        TabPage tab,
        out NumericUpDown numInterval,
        out NumericUpDown numRefresh,
        out CheckBox chkStartup,
        out Label lblInterval,
        out Label lblRefresh,
        out Label lblHotkey)
    {
        tab.Padding = new Padding(16);

        var title = new Label
        {
            Text = "Settings",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            AutoSize = true,
            Top = 12,
            Left = 12
        };

        var intervalText = new Label
        {
            Text = "Popup interval (minutes)",
            Top = 62,
            Left = 12,
            AutoSize = true
        };

        numInterval = new NumericUpDown
        {
            Top = 85,
            Left = 12,
            Width = 120,
            Minimum = 1,
            Maximum = 180,
            Value = Math.Max(1, _settings.PopupIntervalMinutes)
        };

        var refreshText = new Label
        {
            Text = "Dashboard refresh (seconds)",
            Top = 125,
            Left = 12,
            AutoSize = true
        };

        numRefresh = new NumericUpDown
        {
            Top = 148,
            Left = 12,
            Width = 120,
            Minimum = 5,
            Maximum = 300,
            Value = Math.Max(5, _settings.DashboardRefreshSeconds)
        };

        chkStartup = new CheckBox
        {
            Top = 190,
            Left = 12,
            Width = 260,
            Text = "Check due words on startup",
            Checked = _settings.CheckOnStartup
        };

        var applyButton = new MaterialButton
        {
            Text = "Apply Settings",
            Top = 230,
            Left = 12,
            Width = 150
        };
        applyButton.Click += (_, _) => ApplySettings();

        lblInterval = new Label
        {
            Text = $"Current popup interval: {Math.Max(1, _settings.PopupIntervalMinutes)} minute(s)",
            Top = 280,
            Left = 12,
            AutoSize = true
        };

        lblRefresh = new Label
        {
            Text = $"Current refresh: {Math.Max(5, _settings.DashboardRefreshSeconds)} second(s)",
            Top = 305,
            Left = 12,
            AutoSize = true
        };

        lblHotkey = new Label
        {
            Text = "Global Add Hotkey: registering...",
            Top = 340,
            Left = 12,
            AutoSize = true,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };

        var helper = new Label
        {
            Text = "Workflow: Ctrl+C in any app, then Ctrl+Shift+Z to add clipboard text.",
            Top = 370,
            Left = 12,
            AutoSize = true,
            ForeColor = Color.DimGray
        };

        tab.Controls.Add(title);
        tab.Controls.Add(intervalText);
        tab.Controls.Add(numInterval);
        tab.Controls.Add(refreshText);
        tab.Controls.Add(numRefresh);
        tab.Controls.Add(chkStartup);
        tab.Controls.Add(applyButton);
        tab.Controls.Add(lblInterval);
        tab.Controls.Add(lblRefresh);
        tab.Controls.Add(lblHotkey);
        tab.Controls.Add(helper);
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

        _popupTimer.Interval = minutes * 60 * 1000;
        _dashboardTimer.Interval = refresh * 1000;

        _lblInterval.Text = $"Current popup interval: {minutes} minute(s)";
        _lblRefresh.Text = $"Current refresh: {refresh} second(s)";

        _notifyIcon.ShowBalloonTip(1800, "Leitner PopUp", "Settings applied.", ToolTipIcon.Info);
    }

    private async Task RefreshDashboardAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();

        var total = await service.GetTotalWordsAsync();
        var due = await service.GetDueWordsAsync(DateTime.UtcNow, 10);

        _lblTotal.Text = $"Total Words: {total}";
        _lblDue.Text = $"Due Now: {due.Count}";

        _dueList.Items.Clear();
        foreach (var item in due)
        {
            _dueList.Items.Add($"{item.Text}  |  Lv {item.Level}  |  Next: {item.NextReviewAtUtc:yyyy-MM-dd HH:mm}");
        }

        if (_dueList.Items.Count == 0)
        {
            _dueList.Items.Add("No due words now.");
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
                using var popup = new WordPopupForm(card.Text, card.Translation);
                var result = popup.ShowDialog(this);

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
