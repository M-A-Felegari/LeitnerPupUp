namespace LeitnerPopUp.WinForms.Forms;

partial class WordPopupForm
{
    private System.ComponentModel.IContainer components = null;

    private TableLayoutPanel rootLayout;
    private TableLayoutPanel buttonLayout;
    private Label lblWord;
    private Button btnKnow;
    private Button btnForgot;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        rootLayout = new TableLayoutPanel();
        buttonLayout = new TableLayoutPanel();
        lblWord = new Label();
        btnKnow = new Button();
        btnForgot = new Button();

        SuspendLayout();

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        ClientSize = new Size(380, 180);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "WordPopupForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Text = "Leitner";
        TopMost = true;

        rootLayout.ColumnCount = 1;
        rootLayout.RowCount = 2;
        rootLayout.Dock = DockStyle.Fill;
        rootLayout.Padding = new Padding(16, 12, 16, 16);
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 62F));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 38F));

        lblWord.Dock = DockStyle.Fill;
        lblWord.TextAlign = ContentAlignment.MiddleCenter;
        lblWord.Font = new Font("Segoe UI", 26F, FontStyle.Bold);
        lblWord.AutoEllipsis = true;

        buttonLayout.ColumnCount = 2;
        buttonLayout.RowCount = 1;
        buttonLayout.Dock = DockStyle.Fill;
        buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

        btnKnow.Dock = DockStyle.Fill;
        btnKnow.DialogResult = DialogResult.Yes;
        btnKnow.FlatStyle = FlatStyle.Flat;
        btnKnow.Margin = new Padding(0, 6, 6, 0);
        btnKnow.Text = "I Know";

        btnForgot.Dock = DockStyle.Fill;
        btnForgot.DialogResult = DialogResult.No;
        btnForgot.FlatStyle = FlatStyle.Flat;
        btnForgot.Margin = new Padding(6, 6, 0, 0);
        btnForgot.Text = "I Forgot";

        buttonLayout.Controls.Add(btnKnow, 0, 0);
        buttonLayout.Controls.Add(btnForgot, 1, 0);

        rootLayout.Controls.Add(lblWord, 0, 0);
        rootLayout.Controls.Add(buttonLayout, 0, 1);

        Controls.Add(rootLayout);

        ResumeLayout(false);
    }
}
