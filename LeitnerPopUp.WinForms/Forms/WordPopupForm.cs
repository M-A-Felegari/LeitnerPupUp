namespace LeitnerPopUp.WinForms.Forms;

public sealed partial class WordPopupForm : Form
{
    private const int PopupPadding = 18;

    public WordPopupForm(string word, bool darkMode)
    {
        InitializeComponent();

        lblWord.Text = word;

        if (darkMode)
        {
            BackColor = Color.FromArgb(35, 35, 35);
            ForeColor = Color.Gainsboro;
            lblWord.ForeColor = Color.Gainsboro;

            btnKnow.BackColor = Color.FromArgb(55, 95, 170);
            btnKnow.ForeColor = Color.White;
            btnForgot.BackColor = Color.FromArgb(130, 60, 60);
            btnForgot.ForeColor = Color.White;
        }

        AcceptButton = btnKnow;
        CancelButton = btnForgot;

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
