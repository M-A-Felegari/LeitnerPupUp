namespace LeitnerPopUp.Core.Configuration;

public sealed class LeitnerSettings
{
    public string ConnectionString { get; set; } = "Data Source=leitner-popup.db";

    public int PollIntervalSeconds { get; set; } = 30;

    public int DueBatchSize { get; set; } = 20;

    public List<int> LevelIntervalsDays { get; set; } = [0, 2, 7, 14, 30];
}
