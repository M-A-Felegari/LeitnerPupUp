using System.Runtime.InteropServices;
using LeitnerPopUp.Core.Contracts;
using LeitnerPopUp.WinForms.Configuration;
using MaterialSkin;
using MaterialSkin.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace LeitnerPopUp.WinForms.Forms;

public sealed partial class MainForm : MaterialForm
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

    private bool _isCheckingPopup;
    private bool _popupOpen;
    private bool _isExiting;
    private bool _isAddingFromHotkey;
    private bool _hotkeyRegistered;

    public MainForm(IServiceScopeFactory scopeFactory, WinFormsSettings settings)
    {
        _scopeFactory = scopeFactory;
        _settings = settings;

        InitializeComponent();

        _skinManager = MaterialSkinManager.Instance;
        _skinManager.AddFormToManage(this);
        _skinManager.ColorScheme = new ColorScheme(Primary.Indigo600, Primary.Indigo700, Primary.Indigo100, Accent.Teal400, TextShade.WHITE);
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

        btnPopupNow.Click += BtnPopupNow_Click;
        btnAddWord.Click += BtnAddWord_Click;
        btnApplySettings.Click += BtnApplySettings_Click;
    }

    private async void MainForm_Load(object? sender, EventArgs e)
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
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }

    private async void BtnPopupNow_Click(object? sender, EventArgs e)
    {
        await CheckAndShowPopupAsync(force: true);
    }

    private async void BtnAddWord_Click(object? sender, EventArgs e)
    {
        await AddWordAsync();
    }

    private void BtnApplySettings_Click(object? sender, EventArgs e)
    {
        ApplySettings();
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
        var batchSize = (int)numReviewBatch.Value;
        var refresh = (int)numDashboardRefresh.Value;

        _settings.PopupIntervalMinutes = minutes;
        _settings.ReviewBatchSize = batchSize;
        _settings.DashboardRefreshSeconds = refresh;
        _settings.CheckOnStartup = chkStartup.Checked;
        _settings.EnableDarkMode = chkDarkMode.Checked;

        _popupTimer.Interval = minutes * 60 * 1000;
        _dashboardTimer.Interval = refresh * 1000;

        lblIntervalValue.Text = $"Current popup interval: {minutes} minute(s)";
        lblBatchValue.Text = $"Current batch size: {batchSize} word(s)";
        lblRefreshValue.Text = $"Current refresh: {refresh} second(s)";

        ApplyTheme();
        _notifyIcon.ShowBalloonTip(1800, "Leitner PopUp", "Settings applied.", ToolTipIcon.Info);
    }

    private async Task RefreshDashboardAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();

        var total = await service.GetTotalWordsAsync();
        var now = DateTime.UtcNow;
        var dueNow = await service.GetDueWordsAsync(now, 100);
        var dueToday = await service.GetDueTodayWordsAsync(now);
        var levelGroups = await service.GetLevelGroupsAsync(now);

        lblTotalValue.Text = $"Total Words: {total}";
        lblDueValue.Text = $"Due Now: {dueNow.Count}";

        dgvDueWords.Rows.Clear();
        foreach (var item in dueToday)
        {
            dgvDueWords.Rows.Add(item.Text, item.Level, item.NextReviewAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
        }

        if (dgvDueWords.Rows.Count == 0)
        {
            dgvDueWords.Rows.Add("No words scheduled for today.", "-", "-");
        }

        flpLevelGroups.Controls.Clear();
        foreach (var group in levelGroups)
        {
            flpLevelGroups.Controls.Add(CreateLevelGroupCard(group));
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

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private Control CreateLevelGroupCard(LeitnerPopUp.Core.Models.LeitnerLevelGroup group)
    {
        var card = new Panel
        {
            Width = 305,
            Height = 220,
            Margin = new Padding(8),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = _settings.EnableDarkMode ? Color.FromArgb(42, 42, 42) : Color.White
        };

        var title = new Label
        {
            Text = $"Level {group.Level} - Every {group.IntervalDays} day(s)",
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = _settings.EnableDarkMode ? Color.Gainsboro : Color.FromArgb(45, 45, 45),
            AutoSize = true,
            Location = new Point(8, 8)
        };

        var summary = new Label
        {
            Text = $"Total: {group.TotalWords} | Due now: {group.DueNowWords}",
            Font = new Font("Segoe UI", 9),
            ForeColor = _settings.EnableDarkMode ? Color.Silver : Color.DimGray,
            AutoSize = true,
            Location = new Point(8, 30)
        };

        var list = new ListBox
        {
            Location = new Point(8, 55),
            Size = new Size(285, 150),
            Font = new Font("Segoe UI", 9),
            BackColor = _settings.EnableDarkMode ? Color.FromArgb(30, 30, 30) : Color.White,
            ForeColor = _settings.EnableDarkMode ? Color.Gainsboro : Color.FromArgb(30, 30, 30)
        };

        foreach (var word in group.Words.Take(20))
        {
            list.Items.Add($"{word.Text} - {word.NextReviewAtUtc.ToLocalTime():MM/dd HH:mm}");
        }

        if (list.Items.Count == 0)
        {
            list.Items.Add("No words in this level.");
        }

        card.Controls.Add(title);
        card.Controls.Add(summary);
        card.Controls.Add(list);

        return card;
    }
}
