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
    private const int VkControl = 0x11;
    private const int VkShift = 0x10;
    private const int VkMenu = 0x12;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly WinFormsSettings _settings;
    private readonly NotifyIcon _notifyIcon;
    private readonly System.Windows.Forms.Timer _popupTimer;
    private readonly System.Windows.Forms.Timer _dashboardTimer;

    private readonly Label _lblTotal;
    private readonly Label _lblDue;
    private readonly Label _lblInterval;
    private readonly Label _lblHotkey;
    private readonly ListBox _dueList;
    private readonly TextBox _txtWord;
    private readonly TextBox _txtTranslation;
    private readonly NumericUpDown _numInterval;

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
        Width = 900;
        Height = 620;

        var skinManager = MaterialSkinManager.Instance;
        skinManager.AddFormToManage(this);
        skinManager.Theme = MaterialSkinManager.Themes.LIGHT;
        skinManager.ColorScheme = new ColorScheme(Primary.Indigo600, Primary.Indigo700, Primary.Indigo100, Accent.Teal400, TextShade.WHITE);

        var rootPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(16, 80, 16, 16)
        };
        rootPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        rootPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));

        var dashboardCard = BuildDashboardPanel(out _lblTotal, out _lblDue, out _dueList);
        var controlCard = BuildControlPanel(out _txtWord, out _txtTranslation, out _numInterval, out _lblInterval, out _lblHotkey);

        rootPanel.Controls.Add(dashboardCard, 0, 0);
        rootPanel.Controls.Add(controlCard, 1, 0);
        Controls.Add(rootPanel);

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

    private static Panel BuildDashboardPanel(out Label lblTotal, out Label lblDue, out ListBox dueList)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };

        var title = new Label
        {
            Text = "Dashboard",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            AutoSize = true,
            Top = 8,
            Left = 8
        };

        lblTotal = new Label { Text = "Total Words: -", AutoSize = true, Top = 50, Left = 8, Font = new Font("Segoe UI", 11, FontStyle.Regular) };
        lblDue = new Label { Text = "Due Now: -", AutoSize = true, Top = 80, Left = 8, Font = new Font("Segoe UI", 11, FontStyle.Regular) };

        var listTitle = new Label
        {
            Text = "Next Due Words",
            AutoSize = true,
            Top = 120,
            Left = 8,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };

        dueList = new ListBox
        {
            Top = 145,
            Left = 8,
            Width = 500,
            Height = 350,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };

        panel.Controls.Add(title);
        panel.Controls.Add(lblTotal);
        panel.Controls.Add(lblDue);
        panel.Controls.Add(listTitle);
        panel.Controls.Add(dueList);

        return panel;
    }

    private Panel BuildControlPanel(out TextBox txtWord, out TextBox txtTranslation, out NumericUpDown numInterval, out Label lblInterval, out Label lblHotkey)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };

        var addTitle = new Label
        {
            Text = "Add New Word",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            AutoSize = true,
            Top = 8,
            Left = 8
        };

        txtWord = new TextBox { PlaceholderText = "Word", Top = 40, Left = 8, Width = 280 };
        txtTranslation = new TextBox { PlaceholderText = "Translation (optional)", Top = 75, Left = 8, Width = 280 };

        var addButton = new MaterialButton
        {
            Text = "Add Word",
            Top = 110,
            Left = 8,
            Width = 130
        };
        addButton.Click += async (_, _) => await AddWordAsync();

        var popupButton = new MaterialButton
        {
            Text = "Popup Now",
            Top = 110,
            Left = 155,
            Width = 130
        };
        popupButton.Click += async (_, _) => await CheckAndShowPopupAsync(force: true);

        var settingsTitle = new Label
        {
            Text = "Background Popup",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            AutoSize = true,
            Top = 170,
            Left = 8
        };

        var intervalText = new Label
        {
            Text = "Interval (minutes)",
            Top = 205,
            Left = 8,
            AutoSize = true
        };

        numInterval = new NumericUpDown
        {
            Top = 228,
            Left = 8,
            Width = 100,
            Minimum = 1,
            Maximum = 180,
            Value = Math.Max(1, _settings.PopupIntervalMinutes)
        };

        var applyButton = new MaterialButton
        {
            Text = "Apply",
            Top = 223,
            Left = 120,
            Width = 90
        };
        applyButton.Click += (_, _) => ApplyPopupInterval();

        lblInterval = new Label
        {
            Text = $"Current: {Math.Max(1, _settings.PopupIntervalMinutes)} minute(s)",
            Top = 265,
            Left = 8,
            AutoSize = true
        };

        lblHotkey = new Label
        {
            Text = "Global Add Hotkey: registering...",
            Top = 295,
            Left = 8,
            AutoSize = true,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };

        var helper = new Label
        {
            Text = "Copy with Ctrl+C, then press hotkey to add clipboard text.",
            Top = 325,
            Left = 8,
            AutoSize = true,
            ForeColor = Color.DimGray
        };

        panel.Controls.Add(addTitle);
        panel.Controls.Add(txtWord);
        panel.Controls.Add(txtTranslation);
        panel.Controls.Add(addButton);
        panel.Controls.Add(popupButton);
        panel.Controls.Add(settingsTitle);
        panel.Controls.Add(intervalText);
        panel.Controls.Add(numInterval);
        panel.Controls.Add(applyButton);
        panel.Controls.Add(lblInterval);
        panel.Controls.Add(lblHotkey);
        panel.Controls.Add(helper);

        return panel;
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

    private void ApplyPopupInterval()
    {
        var minutes = (int)_numInterval.Value;
        _settings.PopupIntervalMinutes = minutes;
        _popupTimer.Interval = minutes * 60 * 1000;
        _lblInterval.Text = $"Current: {minutes} minute(s)";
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
            var text = Clipboard.ContainsText() ? Clipboard.GetText() : null;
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
