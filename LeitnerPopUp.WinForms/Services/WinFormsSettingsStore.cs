using System.Text.Json;
using LeitnerPopUp.WinForms.Configuration;

namespace LeitnerPopUp.WinForms.Services;

public sealed class WinFormsSettingsStore : IWinFormsSettingsStore
{
    private readonly string _filePath;

    public WinFormsSettingsStore(string filePath)
    {
        _filePath = filePath;
    }

    public void Save(WinFormsSettings settings)
    {
        var root = new Dictionary<string, object?>
        {
            ["WinForms"] = settings
        };

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(root, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(_filePath, json);
    }
}
