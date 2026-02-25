using MaterialSkin;
using MaterialSkin.Controls;

namespace LeitnerPopUp.WinForms.Forms;

public sealed class WordPopupForm : MaterialForm
{
    public WordPopupForm(string word, string? translation)
    {
        Text = "Leitner Review";
        StartPosition = FormStartPosition.CenterScreen;
        Width = 480;
        Height = 300;
        Sizable = false;
        TopMost = true;

        var skinManager = MaterialSkinManager.Instance;
        skinManager.AddFormToManage(this);

        var titleLabel = new Label
        {
            Text = "Do you remember the meaning?",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            AutoSize = true,
            Left = 20,
            Top = 85
        };

        var wordLabel = new Label
        {
            Text = word,
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            AutoSize = true,
            Left = 20,
            Top = 115
        };

        var meaningLabel = new Label
        {
            Text = string.IsNullOrWhiteSpace(translation) ? "No translation available." : $"Meaning: {translation}",
            AutoSize = true,
            Left = 20,
            Top = 165,
            Visible = false
        };

        var showMeaningButton = new MaterialButton
        {
            Text = "Show Meaning",
            Left = 20,
            Top = 190,
            Width = 130,
            Enabled = !string.IsNullOrWhiteSpace(translation)
        };
        showMeaningButton.Click += (_, _) => meaningLabel.Visible = true;

        var knowButton = new MaterialButton
        {
            Text = "I Know",
            Left = 170,
            Top = 190,
            Width = 85,
            DialogResult = DialogResult.Yes
        };

        var dontKnowButton = new MaterialButton
        {
            Text = "I Don't",
            Left = 265,
            Top = 190,
            Width = 85,
            DialogResult = DialogResult.No
        };

        var laterButton = new MaterialButton
        {
            Text = "Later",
            Left = 360,
            Top = 190,
            Width = 80,
            DialogResult = DialogResult.Cancel
        };

        Controls.Add(titleLabel);
        Controls.Add(wordLabel);
        Controls.Add(meaningLabel);
        Controls.Add(showMeaningButton);
        Controls.Add(knowButton);
        Controls.Add(dontKnowButton);
        Controls.Add(laterButton);

        AcceptButton = knowButton;
        CancelButton = laterButton;
    }
}
