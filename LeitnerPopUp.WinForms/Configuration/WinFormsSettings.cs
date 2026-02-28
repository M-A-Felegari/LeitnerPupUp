namespace LeitnerPopUp.WinForms.Configuration;

public sealed class WinFormsSettings
{
    public int PopupIntervalMinutes { get; set; } = 30;

    public int ReviewBatchSize { get; set; } = 5;

    public bool CheckOnStartup { get; set; } = true;

    public int DashboardRefreshSeconds { get; set; } = 20;

    public bool EnableDarkMode { get; set; } = false;
}
