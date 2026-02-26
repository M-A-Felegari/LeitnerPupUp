using LeitnerPopUp.WinForms.Configuration;

namespace LeitnerPopUp.WinForms.Services;

public interface IWinFormsSettingsStore
{
    void Save(WinFormsSettings settings);
}
