namespace LeitnerPopUp.WinForms.Forms;

public sealed class WordPopupForm : Form
{
    private const int PopupPadding = 18;

    public WordPopupForm(string word, bool darkMode)
    {
        Text = "Leitner";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        StartPosition = FormStartPosition.Manual;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        TopMost = true;
        Width = 380;
        Height = 180;

        if (darkMode)
        {
            BackColor = Color.FromArgb(35, 35, 35);
            ForeColor = Color.Gainsboro;
        }
        else
        {
            BackColor = Color.White;
            ForeColor = Color.FromArgb(40, 40, 40);
        }

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(16, 12, 16, 16)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 38));

        var wordLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = word,
            Font = new Font("Segoe UI", 26, FontStyle.Bold),
            AutoEllipsis = true
        };

        var buttonPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        var knowButton = new Button
        {
            Text = "I Know",
            Dock = DockStyle.Fill,
            Height = 38,
            FlatStyle = FlatStyle.Flat,
            DialogResult = DialogResult.Yes,
            Margin = new Padding(0, 6, 6, 0)
        };

        var forgotButton = new Button
        {
            Text = "I Forgot",
            Dock = DockStyle.Fill,
            Height = 38,
            FlatStyle = FlatStyle.Flat,
            DialogResult = DialogResult.No,
            Margin = new Padding(6, 6, 0, 0)
        };

        if (darkMode)
        {
            knowButton.BackColor = Color.FromArgb(55, 95, 170);
            knowButton.ForeColor = Color.White;
            forgotButton.BackColor = Color.FromArgb(130, 60, 60);
            forgotButton.ForeColor = Color.White;
        }

        buttonPanel.Controls.Add(knowButton, 0, 0);
        buttonPanel.Controls.Add(forgotButton, 1, 0);

        root.Controls.Add(wordLabel, 0, 0);
        root.Controls.Add(buttonPanel, 0, 1);

        Controls.Add(root);

        AcceptButton = knowButton;
        CancelButton = forgotButton;

        Shown += (_, _) => PositionBottomRight();
    }

    private void PositionBottomRight()
    {
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(
            screen.Right - Width - PopupPadding,
            screen.Bottom - Height - PopupPadding);
    }
}
