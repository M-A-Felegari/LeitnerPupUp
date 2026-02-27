using MaterialSkin.Controls;

namespace LeitnerPopUp.WinForms.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    private MaterialTabSelector materialTabSelectorMain;
    private MaterialTabControl materialTabControlMain;
    private TabPage tabDashboard;
    private TabPage tabWords;
    private TabPage tabSettings;

    private Label lblDashboardTitle;
    private MaterialButton btnPopupNow;
    private MaterialButton btnDeleteSelected;
    private Label lblTotalValue;
    private Label lblDueValue;
    private DataGridView dgvDueWords;
    private Label lblFilterTitle;
    private FlowLayoutPanel flpFilterButtons;

    private Label lblWordsTitle;
    private Label lblWord;
    private Label lblTranslation;
    private Label lblWordsHint;
    private MaterialButton btnAddWord;
    private TextBox txtWord;
    private TextBox txtTranslation;

    private Label lblSettingsTitle;
    private Label lblPopupInterval;
    private Label lblBatchSize;
    private Label lblDashboardRefresh;
    private NumericUpDown numPopupInterval;
    private NumericUpDown numReviewBatch;
    private NumericUpDown numDashboardRefresh;
    private CheckBox chkStartup;
    private CheckBox chkDarkMode;
    private MaterialButton btnApplySettings;
    private Label lblIntervalValue;
    private Label lblBatchValue;
    private Label lblRefreshValue;
    private Label lblHotkeyStatus;
    private Label lblImportExportTitle;
    private Label lblImportExportHint;
    private Label lblImportExportStatus;
    private MaterialButton btnExportWords;
    private MaterialButton btnImportWords;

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
        materialTabSelectorMain = new MaterialTabSelector();
        materialTabControlMain = new MaterialTabControl();
        tabDashboard = new TabPage();
        tabWords = new TabPage();
        tabSettings = new TabPage();

        lblDashboardTitle = new Label();
        btnPopupNow = new MaterialButton();
        lblTotalValue = new Label();
        lblDueValue = new Label();
        dgvDueWords = new DataGridView();
        btnDeleteSelected = new MaterialButton();
        lblFilterTitle = new Label();
        flpFilterButtons = new FlowLayoutPanel();

        lblWordsTitle = new Label();
        lblWord = new Label();
        lblTranslation = new Label();
        lblWordsHint = new Label();
        btnAddWord = new MaterialButton();
        txtWord = new TextBox();
        txtTranslation = new TextBox();

        lblSettingsTitle = new Label();
        lblPopupInterval = new Label();
        lblBatchSize = new Label();
        lblDashboardRefresh = new Label();
        numPopupInterval = new NumericUpDown();
        numReviewBatch = new NumericUpDown();
        numDashboardRefresh = new NumericUpDown();
        chkStartup = new CheckBox();
        chkDarkMode = new CheckBox();
        btnApplySettings = new MaterialButton();
        lblIntervalValue = new Label();
        lblBatchValue = new Label();
        lblRefreshValue = new Label();
        lblHotkeyStatus = new Label();
        lblImportExportTitle = new Label();
        lblImportExportHint = new Label();
        lblImportExportStatus = new Label();
        btnExportWords = new MaterialButton();
        btnImportWords = new MaterialButton();

        materialTabControlMain.SuspendLayout();
        tabDashboard.SuspendLayout();
        tabWords.SuspendLayout();
        tabSettings.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvDueWords).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numPopupInterval).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numReviewBatch).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numDashboardRefresh).BeginInit();
        SuspendLayout();

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1020, 700);
        Padding = new Padding(3, 64, 3, 3);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Leitner PopUp";

        materialTabSelectorMain.Dock = DockStyle.Top;
        materialTabSelectorMain.Height = 42;
        materialTabSelectorMain.Location = new Point(3, 64);
        materialTabSelectorMain.MouseState = MaterialSkin.MouseState.HOVER;
        materialTabSelectorMain.Name = "materialTabSelectorMain";
        materialTabSelectorMain.Size = new Size(1014, 42);

        materialTabControlMain.Controls.Add(tabDashboard);
        materialTabControlMain.Controls.Add(tabWords);
        materialTabControlMain.Controls.Add(tabSettings);
        materialTabControlMain.Depth = 0;
        materialTabControlMain.Dock = DockStyle.Fill;
        materialTabControlMain.Location = new Point(3, 106);
        materialTabControlMain.MouseState = MaterialSkin.MouseState.HOVER;
        materialTabControlMain.Multiline = true;
        materialTabControlMain.Name = "materialTabControlMain";
        materialTabControlMain.SelectedIndex = 0;
        materialTabControlMain.Size = new Size(1014, 591);

        tabDashboard.BackColor = Color.White;
        tabDashboard.Controls.Add(lblDashboardTitle);
        tabDashboard.Controls.Add(btnPopupNow);
        tabDashboard.Controls.Add(btnDeleteSelected);
        tabDashboard.Controls.Add(lblTotalValue);
        tabDashboard.Controls.Add(lblDueValue);
        tabDashboard.Controls.Add(lblFilterTitle);
        tabDashboard.Controls.Add(flpFilterButtons);
        tabDashboard.Controls.Add(dgvDueWords);
        tabDashboard.Location = new Point(4, 24);
        tabDashboard.Name = "tabDashboard";
        tabDashboard.Padding = new Padding(18);
        tabDashboard.Size = new Size(1006, 563);
        tabDashboard.Text = "Dashboard";

        lblDashboardTitle.AutoSize = true;
        lblDashboardTitle.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
        lblDashboardTitle.Location = new Point(18, 16);
        lblDashboardTitle.Name = "lblDashboardTitle";
        lblDashboardTitle.Size = new Size(215, 31);
        lblDashboardTitle.Text = "Learning Dashboard";

        btnPopupNow.AutoSize = false;
        btnPopupNow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        btnPopupNow.Density = MaterialButton.MaterialButtonDensity.Default;
        btnPopupNow.Depth = 0;
        btnPopupNow.HighEmphasis = true;
        btnPopupNow.Location = new Point(860, 14);
        btnPopupNow.Margin = new Padding(4, 6, 4, 6);
        btnPopupNow.MouseState = MaterialSkin.MouseState.HOVER;
        btnPopupNow.Name = "btnPopupNow";
        btnPopupNow.NoAccentTextColor = Color.Empty;
        btnPopupNow.Size = new Size(120, 36);
        btnPopupNow.Text = "Popup Now";
        btnPopupNow.Type = MaterialButton.MaterialButtonType.Contained;
        btnPopupNow.UseAccentColor = false;
        btnPopupNow.UseVisualStyleBackColor = true;

        btnDeleteSelected.AutoSize = false;
        btnDeleteSelected.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        btnDeleteSelected.Density = MaterialButton.MaterialButtonDensity.Default;
        btnDeleteSelected.Depth = 0;
        btnDeleteSelected.HighEmphasis = false;
        btnDeleteSelected.Location = new Point(730, 14);
        btnDeleteSelected.Margin = new Padding(4, 6, 4, 6);
        btnDeleteSelected.MouseState = MaterialSkin.MouseState.HOVER;
        btnDeleteSelected.Name = "btnDeleteSelected";
        btnDeleteSelected.NoAccentTextColor = Color.Empty;
        btnDeleteSelected.Size = new Size(120, 36);
        btnDeleteSelected.Text = "Delete Selected";
        btnDeleteSelected.Type = MaterialButton.MaterialButtonType.Outlined;
        btnDeleteSelected.UseAccentColor = true;
        btnDeleteSelected.UseVisualStyleBackColor = true;

        lblTotalValue.AutoSize = true;
        lblTotalValue.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTotalValue.Location = new Point(18, 64);
        lblTotalValue.Name = "lblTotalValue";
        lblTotalValue.Size = new Size(117, 21);
        lblTotalValue.Text = "Total Words: -";

        lblDueValue.AutoSize = true;
        lblDueValue.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblDueValue.Location = new Point(220, 64);
        lblDueValue.Name = "lblDueValue";
        lblDueValue.Size = new Size(97, 21);
        lblDueValue.Text = "Due Now: -";

        dgvDueWords.AllowUserToAddRows = false;
        dgvDueWords.AllowUserToDeleteRows = false;
        dgvDueWords.AllowUserToResizeRows = false;
        dgvDueWords.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvDueWords.BackgroundColor = Color.White;
        dgvDueWords.BorderStyle = BorderStyle.None;
        dgvDueWords.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        dgvDueWords.Columns.AddRange(
            new DataGridViewTextBoxColumn { HeaderText = "Id", Name = "colId", ReadOnly = true, Visible = false },
            new DataGridViewTextBoxColumn { HeaderText = "Word", Name = "colWord", ReadOnly = true },
            new DataGridViewTextBoxColumn { HeaderText = "Level", Name = "colLevel", ReadOnly = true },
            new DataGridViewTextBoxColumn { HeaderText = "Next Review", Name = "colNextReview", ReadOnly = true });
        lblFilterTitle.AutoSize = true;
        lblFilterTitle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblFilterTitle.Location = new Point(18, 96);
        lblFilterTitle.Name = "lblFilterTitle";
        lblFilterTitle.Size = new Size(96, 19);
        lblFilterTitle.Text = "Quick Filters";

        flpFilterButtons.AutoScroll = true;
        flpFilterButtons.Location = new Point(18, 120);
        flpFilterButtons.Name = "flpFilterButtons";
        flpFilterButtons.Size = new Size(962, 46);
        flpFilterButtons.WrapContents = false;

        dgvDueWords.Location = new Point(18, 176);
        dgvDueWords.MultiSelect = false;
        dgvDueWords.Name = "dgvDueWords";
        dgvDueWords.ReadOnly = true;
        dgvDueWords.RowHeadersVisible = false;
        dgvDueWords.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvDueWords.Size = new Size(962, 368);

        tabWords.BackColor = Color.White;
        tabWords.Controls.Add(lblWordsTitle);
        tabWords.Controls.Add(lblWord);
        tabWords.Controls.Add(txtWord);
        tabWords.Controls.Add(lblTranslation);
        tabWords.Controls.Add(txtTranslation);
        tabWords.Controls.Add(btnAddWord);
        tabWords.Controls.Add(lblWordsHint);
        tabWords.Location = new Point(4, 24);
        tabWords.Name = "tabWords";
        tabWords.Padding = new Padding(18);
        tabWords.Size = new Size(1006, 563);
        tabWords.Text = "Words";

        lblWordsTitle.AutoSize = true;
        lblWordsTitle.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
        lblWordsTitle.Location = new Point(18, 16);
        lblWordsTitle.Name = "lblWordsTitle";
        lblWordsTitle.Size = new Size(161, 31);
        lblWordsTitle.Text = "Add New Word";

        lblWord.AutoSize = true;
        lblWord.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblWord.Location = new Point(18, 65);
        lblWord.Name = "lblWord";
        lblWord.Size = new Size(43, 19);
        lblWord.Text = "Word";

        txtWord.Font = new Font("Segoe UI", 11F);
        txtWord.Location = new Point(18, 88);
        txtWord.Name = "txtWord";
        txtWord.Size = new Size(480, 27);

        lblTranslation.AutoSize = true;
        lblTranslation.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblTranslation.Location = new Point(18, 127);
        lblTranslation.Name = "lblTranslation";
        lblTranslation.Size = new Size(145, 19);
        lblTranslation.Text = "Translation (optional)";

        txtTranslation.Font = new Font("Segoe UI", 11F);
        txtTranslation.Location = new Point(18, 150);
        txtTranslation.Name = "txtTranslation";
        txtTranslation.Size = new Size(480, 27);

        btnAddWord.AutoSize = false;
        btnAddWord.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        btnAddWord.Density = MaterialButton.MaterialButtonDensity.Default;
        btnAddWord.Depth = 0;
        btnAddWord.HighEmphasis = true;
        btnAddWord.Location = new Point(18, 192);
        btnAddWord.Margin = new Padding(4, 6, 4, 6);
        btnAddWord.MouseState = MaterialSkin.MouseState.HOVER;
        btnAddWord.Name = "btnAddWord";
        btnAddWord.NoAccentTextColor = Color.Empty;
        btnAddWord.Size = new Size(130, 36);
        btnAddWord.Text = "Add Word";
        btnAddWord.Type = MaterialButton.MaterialButtonType.Contained;
        btnAddWord.UseAccentColor = false;
        btnAddWord.UseVisualStyleBackColor = true;

        lblWordsHint.AutoSize = true;
        lblWordsHint.Font = new Font("Segoe UI", 9F);
        lblWordsHint.ForeColor = Color.DimGray;
        lblWordsHint.Location = new Point(18, 238);
        lblWordsHint.Name = "lblWordsHint";
        lblWordsHint.Size = new Size(350, 15);
        lblWordsHint.Text = "Quick add workflow: Ctrl+C in any app, then Ctrl+Shift+Z.";

        tabSettings.BackColor = Color.White;
        tabSettings.Controls.Add(lblSettingsTitle);
        tabSettings.Controls.Add(lblPopupInterval);
        tabSettings.Controls.Add(lblBatchSize);
        tabSettings.Controls.Add(numPopupInterval);
        tabSettings.Controls.Add(numReviewBatch);
        tabSettings.Controls.Add(lblDashboardRefresh);
        tabSettings.Controls.Add(numDashboardRefresh);
        tabSettings.Controls.Add(chkStartup);
        tabSettings.Controls.Add(chkDarkMode);
        tabSettings.Controls.Add(btnApplySettings);
        tabSettings.Controls.Add(lblIntervalValue);
        tabSettings.Controls.Add(lblBatchValue);
        tabSettings.Controls.Add(lblRefreshValue);
        tabSettings.Controls.Add(lblHotkeyStatus);
        tabSettings.Controls.Add(lblImportExportTitle);
        tabSettings.Controls.Add(lblImportExportHint);
        tabSettings.Controls.Add(lblImportExportStatus);
        tabSettings.Controls.Add(btnExportWords);
        tabSettings.Controls.Add(btnImportWords);
        tabSettings.Location = new Point(4, 24);
        tabSettings.Name = "tabSettings";
        tabSettings.Padding = new Padding(18);
        tabSettings.Size = new Size(1006, 563);
        tabSettings.Text = "Settings";

        lblSettingsTitle.AutoSize = true;
        lblSettingsTitle.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
        lblSettingsTitle.Location = new Point(18, 16);
        lblSettingsTitle.Name = "lblSettingsTitle";
        lblSettingsTitle.Size = new Size(106, 31);
        lblSettingsTitle.Text = "Settings";

        lblPopupInterval.AutoSize = true;
        lblPopupInterval.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblPopupInterval.Location = new Point(18, 68);
        lblPopupInterval.Name = "lblPopupInterval";
        lblPopupInterval.Size = new Size(171, 19);
        lblPopupInterval.Text = "Popup interval (minutes)";

        numPopupInterval.Font = new Font("Segoe UI", 10F);
        numPopupInterval.Location = new Point(240, 66);
        numPopupInterval.Maximum = new decimal(new int[] { 180, 0, 0, 0 });
        numPopupInterval.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numPopupInterval.Name = "numPopupInterval";
        numPopupInterval.Size = new Size(120, 25);
        numPopupInterval.Value = new decimal(new int[] { 1, 0, 0, 0 });

        lblBatchSize.AutoSize = true;
        lblBatchSize.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblBatchSize.Location = new Point(18, 106);
        lblBatchSize.Name = "lblBatchSize";
        lblBatchSize.Size = new Size(187, 19);
        lblBatchSize.Text = "Words per review batch (N)";

        numReviewBatch.Font = new Font("Segoe UI", 10F);
        numReviewBatch.Location = new Point(240, 104);
        numReviewBatch.Maximum = new decimal(new int[] { 50, 0, 0, 0 });
        numReviewBatch.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numReviewBatch.Name = "numReviewBatch";
        numReviewBatch.Size = new Size(120, 25);
        numReviewBatch.Value = new decimal(new int[] { 1, 0, 0, 0 });

        lblDashboardRefresh.AutoSize = true;
        lblDashboardRefresh.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblDashboardRefresh.Location = new Point(18, 144);
        lblDashboardRefresh.Name = "lblDashboardRefresh";
        lblDashboardRefresh.Size = new Size(194, 19);
        lblDashboardRefresh.Text = "Dashboard refresh (seconds)";

        numDashboardRefresh.Font = new Font("Segoe UI", 10F);
        numDashboardRefresh.Location = new Point(240, 142);
        numDashboardRefresh.Maximum = new decimal(new int[] { 300, 0, 0, 0 });
        numDashboardRefresh.Minimum = new decimal(new int[] { 5, 0, 0, 0 });
        numDashboardRefresh.Name = "numDashboardRefresh";
        numDashboardRefresh.Size = new Size(120, 25);
        numDashboardRefresh.Value = new decimal(new int[] { 5, 0, 0, 0 });

        chkStartup.AutoSize = true;
        chkStartup.Font = new Font("Segoe UI", 10F);
        chkStartup.Location = new Point(18, 181);
        chkStartup.Name = "chkStartup";
        chkStartup.Size = new Size(198, 23);
        chkStartup.Text = "Check due words on startup";

        chkDarkMode.AutoSize = true;
        chkDarkMode.Font = new Font("Segoe UI", 10F);
        chkDarkMode.Location = new Point(18, 210);
        chkDarkMode.Name = "chkDarkMode";
        chkDarkMode.Size = new Size(139, 23);
        chkDarkMode.Text = "Enable dark mode";

        btnApplySettings.AutoSize = false;
        btnApplySettings.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        btnApplySettings.Density = MaterialButton.MaterialButtonDensity.Default;
        btnApplySettings.Depth = 0;
        btnApplySettings.HighEmphasis = true;
        btnApplySettings.Location = new Point(18, 248);
        btnApplySettings.Margin = new Padding(4, 6, 4, 6);
        btnApplySettings.MouseState = MaterialSkin.MouseState.HOVER;
        btnApplySettings.Name = "btnApplySettings";
        btnApplySettings.NoAccentTextColor = Color.Empty;
        btnApplySettings.Size = new Size(150, 36);
        btnApplySettings.Text = "Apply Settings";
        btnApplySettings.Type = MaterialButton.MaterialButtonType.Contained;
        btnApplySettings.UseAccentColor = false;
        btnApplySettings.UseVisualStyleBackColor = true;

        lblIntervalValue.AutoSize = true;
        lblIntervalValue.Font = new Font("Segoe UI", 9F);
        lblIntervalValue.Location = new Point(18, 298);
        lblIntervalValue.Name = "lblIntervalValue";
        lblIntervalValue.Size = new Size(154, 15);
        lblIntervalValue.Text = "Current popup interval: ...";

        lblBatchValue.AutoSize = true;
        lblBatchValue.Font = new Font("Segoe UI", 9F);
        lblBatchValue.Location = new Point(18, 320);
        lblBatchValue.Name = "lblBatchValue";
        lblBatchValue.Size = new Size(123, 15);
        lblBatchValue.Text = "Current batch value: ...";

        lblRefreshValue.AutoSize = true;
        lblRefreshValue.Font = new Font("Segoe UI", 9F);
        lblRefreshValue.Location = new Point(18, 342);
        lblRefreshValue.Name = "lblRefreshValue";
        lblRefreshValue.Size = new Size(134, 15);
        lblRefreshValue.Text = "Current refresh value: ...";

        lblHotkeyStatus.AutoSize = true;
        lblHotkeyStatus.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblHotkeyStatus.Location = new Point(18, 368);
        lblHotkeyStatus.Name = "lblHotkeyStatus";
        lblHotkeyStatus.Size = new Size(168, 15);
        lblHotkeyStatus.Text = "Global Add Hotkey: detecting";

        lblImportExportTitle.AutoSize = true;
        lblImportExportTitle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblImportExportTitle.Location = new Point(18, 406);
        lblImportExportTitle.Name = "lblImportExportTitle";
        lblImportExportTitle.Size = new Size(129, 19);
        lblImportExportTitle.Text = "Words Data (CSV)";

        lblImportExportHint.AutoSize = true;
        lblImportExportHint.Font = new Font("Segoe UI", 9F);
        lblImportExportHint.Location = new Point(18, 430);
        lblImportExportHint.Name = "lblImportExportHint";
        lblImportExportHint.Size = new Size(353, 15);
        lblImportExportHint.Text = "Import skips duplicates by word text and keeps your current word state.";

        btnExportWords.AutoSize = false;
        btnExportWords.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        btnExportWords.Density = MaterialButton.MaterialButtonDensity.Default;
        btnExportWords.Depth = 0;
        btnExportWords.HighEmphasis = false;
        btnExportWords.Location = new Point(18, 456);
        btnExportWords.Margin = new Padding(4, 6, 4, 6);
        btnExportWords.MouseState = MaterialSkin.MouseState.HOVER;
        btnExportWords.Name = "btnExportWords";
        btnExportWords.NoAccentTextColor = Color.Empty;
        btnExportWords.Size = new Size(132, 36);
        btnExportWords.Text = "Export CSV";
        btnExportWords.Type = MaterialButton.MaterialButtonType.Outlined;
        btnExportWords.UseAccentColor = false;
        btnExportWords.UseVisualStyleBackColor = true;

        btnImportWords.AutoSize = false;
        btnImportWords.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        btnImportWords.Density = MaterialButton.MaterialButtonDensity.Default;
        btnImportWords.Depth = 0;
        btnImportWords.HighEmphasis = true;
        btnImportWords.Location = new Point(160, 456);
        btnImportWords.Margin = new Padding(4, 6, 4, 6);
        btnImportWords.MouseState = MaterialSkin.MouseState.HOVER;
        btnImportWords.Name = "btnImportWords";
        btnImportWords.NoAccentTextColor = Color.Empty;
        btnImportWords.Size = new Size(132, 36);
        btnImportWords.Text = "Import CSV";
        btnImportWords.Type = MaterialButton.MaterialButtonType.Contained;
        btnImportWords.UseAccentColor = true;
        btnImportWords.UseVisualStyleBackColor = true;

        lblImportExportStatus.AutoSize = true;
        lblImportExportStatus.Font = new Font("Segoe UI", 9F);
        lblImportExportStatus.Location = new Point(18, 502);
        lblImportExportStatus.Name = "lblImportExportStatus";
        lblImportExportStatus.Size = new Size(161, 15);
        lblImportExportStatus.Text = "No import/export action yet.";

        Controls.Add(materialTabControlMain);
        Controls.Add(materialTabSelectorMain);

        materialTabControlMain.ResumeLayout(false);
        tabDashboard.ResumeLayout(false);
        tabDashboard.PerformLayout();
        tabWords.ResumeLayout(false);
        tabWords.PerformLayout();
        tabSettings.ResumeLayout(false);
        tabSettings.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)dgvDueWords).EndInit();
        ((System.ComponentModel.ISupportInitialize)numPopupInterval).EndInit();
        ((System.ComponentModel.ISupportInitialize)numReviewBatch).EndInit();
        ((System.ComponentModel.ISupportInitialize)numDashboardRefresh).EndInit();
        ResumeLayout(false);
    }
}
