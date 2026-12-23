using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using TrustyBellKoreanPatcher.Patching;

namespace TrustyBellKoreanPatcher
{
    // 화면 배치는 표준 패처(imas)와 같다. 색·테마만 UiTheme에서 바꾼다.
    public sealed class MainForm : Form
    {
        private const string HomePageUrl = "https://rnrmfdlapdlf.github.io/";
        private const float SectionRowHeight = 28F;
        private const float OptionRowHeight = 26F;

        private Panel dropPanel;
        private Label sourceStatusLabel;
        private CheckBox saveAnywhereCheckBox;
        private CheckBox autoGuardCheckBox;
        private CheckBox healAfterBattleCheckBox;
        private CheckBox weakenEnemiesCheckBox;
        private CheckBox encoreCheckBox;
        private CheckBox encoreHpCheckBox;
        private CheckBox encoreAttackCheckBox;
        private CheckBox encoreDefenseCheckBox;
        private CheckBox encoreDamageCheckBox;
        private bool syncingEncoreCheckBoxes;
        private CheckBox outputIsoCheckBox;
        private CheckBox outputGodCheckBox;
        private CheckBox outputXexCheckBox;
        private XboxButton patchButton;
        private ThemedProgressBar progressBar;
        private TextBox statusTextBox;

        private GameSource selectedSource;
        private BackgroundWorker patchWorker;

        private sealed class ProgressMessage
        {
            public string Text;
        }

        public MainForm()
        {
            UiTheme.LoadTitleFont(Path.Combine(PatchRuntime.AssetsRoot, Path.Combine("Fonts", "title_Medium.ttf")));

            Text = "트러스티 벨 ~쇼팽의 꿈~ 한글 패치";
            Font = new Font("Malgun Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = UiTheme.PageBackground;
            ForeColor = UiTheme.Text;
            MinimumSize = new Size(1000, 660);
            Size = new Size(1100, 680);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            TableLayoutPanel root = new MeadowLayout();
            root.ColumnCount = 3;
            root.RowCount = 3;
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(18, 16, 18, 14);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110F));

            dropPanel = BuildDropPanel();
            root.Controls.Add(dropPanel, 0, 0);
            root.Controls.Add(BuildOptionsPanel(), 1, 0);
            root.Controls.Add(BuildPatchButtonPanel(), 2, 0);

            progressBar = new ThemedProgressBar();
            progressBar.Dock = DockStyle.Fill;
            progressBar.Margin = new Padding(0, 0, 0, 4);
            progressBar.Minimum = 0;
            progressBar.Maximum = 100;
            root.Controls.Add(progressBar, 0, 1);
            root.SetColumnSpan(progressBar, 3);

            CardPanel statusCard = new CardPanel(UiTheme.Paper);
            statusCard.Dock = DockStyle.Fill;
            statusCard.Margin = new Padding(0);
            statusCard.Padding = new Padding(14, 10, 10, 16);

            statusTextBox = new TextBox();
            statusTextBox.Dock = DockStyle.Fill;
            statusTextBox.BorderStyle = BorderStyle.None;
            statusTextBox.BackColor = UiTheme.Paper;
            statusTextBox.ForeColor = UiTheme.Ink;
            statusTextBox.ReadOnly = true;
            statusTextBox.Multiline = true;
            statusTextBox.ScrollBars = ScrollBars.Vertical;
            statusTextBox.WordWrap = false;
            statusTextBox.Text = "일본판 원본 게임(ISO 파일 / XEX 폴더 / GOD 폴더)을 넣고 [한글 패치] 버튼을 눌러 주세요.";
            statusCard.Controls.Add(statusTextBox);
            root.Controls.Add(statusCard, 0, 2);
            root.SetColumnSpan(statusCard, 3);

            // Dock 순서: 위쪽 막대를 먼저 붙이고, 본문(Fill)은 맨 앞으로 가져와 남은 공간을 채운다.
            Controls.Add(BuildTopBar());
            Controls.Add(root);
            root.BringToFront();

            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;
            UpdateStatusDisplay();
        }

        private Panel BuildTopBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 60;
            bar.BackColor = UiTheme.WoodDeep;
            bar.Padding = new Padding(22, 0, 18, 14);
            bar.Paint += delegate(object sender, PaintEventArgs e)
            {
                // 배포 페이지의 나무 상단 막대와 건반 띠
                UiTheme.DrawWoodBar(e.Graphics, new Rectangle(0, 0, bar.Width, bar.Height - bar.Padding.Bottom));
                UiTheme.DrawPianoKeys(e.Graphics, new Rectangle(0, bar.Height - bar.Padding.Bottom, bar.Width, bar.Padding.Bottom));
            };

            BrandTitle brandTitle = new BrandTitle("트러스티 벨 한글패치", "v" + Application.ProductVersion, LoadBrandIcon());
            brandTitle.Dock = DockStyle.Left;
            brandTitle.Width = 520;
            bar.Controls.Add(brandTitle);

            XboxButton homePageButton = new XboxButton("배포 사이트", XboxButtonBadge.B, 12.5F, true);
            homePageButton.Size = new Size(150, 40);
            homePageButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            homePageButton.Click += OnHomePageButtonClick;
            bar.Controls.Add(homePageButton);
            bar.Resize += delegate
            {
                homePageButton.Location = new Point(
                    bar.ClientSize.Width - bar.Padding.Right - homePageButton.Width,
                    (bar.ClientSize.Height - bar.Padding.Bottom - homePageButton.Height) / 2);
            };

            return bar;
        }

        // 위쪽 막대 아이콘(Resources\brand-icon.png)은 실행 파일 안에서 읽는다.
        private static Image LoadBrandIcon()
        {
            using (Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream("TrustyBellKoreanPatcher.BrandIcon.png"))
            {
                if (stream == null)
                {
                    return null;
                }

                using (Image image = Image.FromStream(stream))
                {
                    return new Bitmap(image);
                }
            }
        }

        private void OnHomePageButtonClick(object sender, EventArgs e)
        {
            try
            {
                Process.Start(HomePageUrl);
            }
            catch (Exception ex)
            {
                SetStatus("배포 사이트를 열 수 없습니다: " + HomePageUrl + Environment.NewLine + ex.Message);
            }
        }

        private Panel BuildDropPanel()
        {
            CardPanel panel = new CardPanel(UiTheme.CardBackground);
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 14, 14);
            panel.Cursor = Cursors.Hand;

            TableLayoutPanel inner = new TableLayoutPanel();
            inner.ColumnCount = 1;
            inner.RowCount = 5;
            inner.Dock = DockStyle.Fill;
            inner.BackColor = UiTheme.CardBackground;
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 12F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 6F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            panel.Controls.Add(inner);
            panel.Controls.Add(new PillLabel("원본 파일"));

            DropZone dropZone = new DropZone(
                "원본 게임을 드래그 & 드롭",
                "ISO · XEX 폴더 · GOD 폴더 (클릭해서 선택)");
            dropZone.Dock = DockStyle.Fill;
            dropZone.Margin = new Padding(0);
            inner.Controls.Add(dropZone, 0, 1);

            sourceStatusLabel = CreateFileStatusLabel();
            inner.Controls.Add(sourceStatusLabel, 0, 3);

            AttachDropPanelHandlers(panel);

            // 출력 형식을 누를 때 파일 선택 창이 뜨지 않도록 클릭 처리를 붙인 뒤에 넣는다.
            inner.Controls.Add(BuildOutputFormatLayout(), 0, 4);
            return panel;
        }

        // 출력 형식은 여러 개를 함께 고를 수 있다.
        private Control BuildOutputFormatLayout()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.ColumnCount = 1;
            layout.RowCount = 5;
            layout.Dock = DockStyle.Fill;
            layout.Margin = new Padding(0);
            layout.BackColor = UiTheme.CardBackground;
            layout.Cursor = Cursors.Default;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, SectionRowHeight + SectionLabel.DividerSpace));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            layout.Controls.Add(CreateSectionLabel("출력 형식", true), 0, 0);

            outputIsoCheckBox = CreateOptionCheckBox("ISO");
            outputIsoCheckBox.Checked = true;
            layout.Controls.Add(outputIsoCheckBox, 0, 1);

            outputGodCheckBox = CreateOptionCheckBox("GOD (Games on Demand)");
            layout.Controls.Add(outputGodCheckBox, 0, 2);

            outputXexCheckBox = CreateOptionCheckBox("XEX (폴더 추출형)");
            layout.Controls.Add(outputXexCheckBox, 0, 3);
            return layout;
        }

        private Label CreateFileStatusLabel()
        {
            Label label = new Label();
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.AutoEllipsis = true;
            label.UseMnemonic = false;
            label.Font = new Font(Font.FontFamily, 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            label.BackColor = UiTheme.CardBackground;
            label.Margin = new Padding(0);
            return label;
        }

        private void AttachDropPanelHandlers(Control control)
        {
            control.AllowDrop = true;
            control.Click += OnDropPanelClick;
            control.DragEnter += OnDragEnter;
            control.DragDrop += OnDragDrop;
            foreach (Control child in control.Controls)
            {
                AttachDropPanelHandlers(child);
            }
        }

        private Panel BuildOptionsPanel()
        {
            CardPanel panel = new CardPanel(UiTheme.CardBackground);
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 14, 14);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.ColumnCount = 1;
            layout.RowCount = 12;
            layout.Dock = DockStyle.Fill;
            layout.BackColor = UiTheme.CardBackground;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 4F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, SectionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, OptionRowHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            panel.Controls.Add(layout);
            panel.Controls.Add(new PillLabel("패치 옵션"));

            layout.Controls.Add(CreateSectionLabel("치트", false), 0, 1);

            saveAnywhereCheckBox = CreateOptionCheckBox("어디서나 세이브");
            layout.Controls.Add(saveAnywhereCheckBox, 0, 2);

            autoGuardCheckBox = CreateOptionCheckBox("오토 방어 (가능하면 자동 반격)");
            layout.Controls.Add(autoGuardCheckBox, 0, 3);

            healAfterBattleCheckBox = CreateOptionCheckBox("전투 종료 시 HP 회복");
            layout.Controls.Add(healAfterBattleCheckBox, 0, 4);

            weakenEnemiesCheckBox = CreateOptionCheckBox("적 체력 25% 감소");
            layout.Controls.Add(weakenEnemiesCheckBox, 0, 5);

            // 2회차 난이도: 위 항목은 아래 네 가지를 한꺼번에 켜고 끄는 스위치다.
            encoreCheckBox = CreateOptionCheckBox("2회차 난이도 적용");
            encoreCheckBox.CheckedChanged += OnEncoreCheckedChanged;
            layout.Controls.Add(encoreCheckBox, 0, 6);

            encoreHpCheckBox = CreateEncoreDetailCheckBox("적 체력 1.3배");
            layout.Controls.Add(encoreHpCheckBox, 0, 7);

            encoreAttackCheckBox = CreateEncoreDetailCheckBox("적 공격력 1.3배");
            layout.Controls.Add(encoreAttackCheckBox, 0, 8);

            encoreDefenseCheckBox = CreateEncoreDetailCheckBox("적 방어력 1.3배");
            layout.Controls.Add(encoreDefenseCheckBox, 0, 9);

            encoreDamageCheckBox = CreateEncoreDetailCheckBox("적이 주는 피해 1.5배");
            layout.Controls.Add(encoreDamageCheckBox, 0, 10);

            return panel;
        }

        private SectionLabel CreateSectionLabel(string text, bool drawDivider)
        {
            SectionLabel label = new SectionLabel(text, drawDivider);
            label.Dock = DockStyle.Fill;
            label.Margin = new Padding(0);
            return label;
        }

        private CheckBox CreateOptionCheckBox(string text)
        {
            CheckBox checkBox = new CheckBox();
            checkBox.Anchor = AnchorStyles.Left;
            checkBox.AutoSize = true;
            checkBox.Text = text;
            checkBox.ForeColor = UiTheme.Text;
            checkBox.BackColor = UiTheme.CardBackground;
            checkBox.Margin = new Padding(4, 0, 0, 0);
            return checkBox;
        }

        private CheckBox CreateEncoreDetailCheckBox(string text)
        {
            CheckBox checkBox = CreateOptionCheckBox(text);
            checkBox.Margin = new Padding(26, 0, 0, 0);
            checkBox.CheckedChanged += OnEncoreDetailCheckedChanged;
            return checkBox;
        }

        private void OnEncoreCheckedChanged(object sender, EventArgs e)
        {
            if (syncingEncoreCheckBoxes)
            {
                return;
            }

            syncingEncoreCheckBoxes = true;
            encoreHpCheckBox.Checked = encoreCheckBox.Checked;
            encoreAttackCheckBox.Checked = encoreCheckBox.Checked;
            encoreDefenseCheckBox.Checked = encoreCheckBox.Checked;
            encoreDamageCheckBox.Checked = encoreCheckBox.Checked;
            syncingEncoreCheckBoxes = false;
        }

        // 하나라도 꺼지면 위 항목만 풀리고, 네 가지가 모두 켜지면 다시 켜진다.
        private void OnEncoreDetailCheckedChanged(object sender, EventArgs e)
        {
            if (syncingEncoreCheckBoxes)
            {
                return;
            }

            syncingEncoreCheckBoxes = true;
            encoreCheckBox.Checked = encoreHpCheckBox.Checked
                && encoreAttackCheckBox.Checked
                && encoreDefenseCheckBox.Checked
                && encoreDamageCheckBox.Checked;
            syncingEncoreCheckBoxes = false;
        }

        private Panel BuildPatchButtonPanel()
        {
            TableLayoutPanel layout = new MeadowLayout();
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.Dock = DockStyle.Fill;
            layout.Margin = new Padding(0, 0, 0, 14);
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            patchButton = new XboxButton("한글 패치", XboxButtonBadge.A, 15F, false);
            patchButton.Anchor = AnchorStyles.None;
            patchButton.Size = new Size(190, 64);
            patchButton.Enabled = false;
            patchButton.Click += OnPatchButtonClick;
            layout.Controls.Add(patchButton, 0, 1);
            return layout;
        }

        private bool IsBusy
        {
            get { return patchWorker != null && patchWorker.IsBusy; }
        }

        private void OnDropPanelClick(object sender, EventArgs e)
        {
            if (IsBusy)
            {
                return;
            }

            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "원본 게임 선택 (XEX는 default.xex, GOD는 헤더 파일 선택)";
                dialog.Filter = "지원 파일 (*.iso; default.xex; GOD 헤더)|*.iso;default.xex;*.|ISO files (*.iso)|*.iso|XEX (default.xex)|default.xex|All files (*.*)|*.*";
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    SelectPaths(dialog.FileNames);
                }
            }
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            e.Effect = !IsBusy && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            if (IsBusy)
            {
                return;
            }

            string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths != null)
            {
                SelectPaths(paths);
            }
        }

        private void SelectPaths(string[] paths)
        {
            foreach (string path in paths)
            {
                GameSource source = GameSource.TryDetect(path);
                if (source != null)
                {
                    selectedSource = source;
                    progressBar.Value = 0;
                    SetStatus("원본 게임 선택 [" + source.KindLabel + "]: " + source.Path);
                }
                else
                {
                    SetStatus("ISO 파일, XEX 폴더 또는 GOD 폴더를 넣어 주세요: " + path);
                }
            }

            UpdateStatusDisplay();
        }

        private bool HasSelectedSource()
        {
            return selectedSource != null && selectedSource.Exists();
        }

        private void UpdateStatusDisplay()
        {
            if (HasSelectedSource())
            {
                sourceStatusLabel.Text = "✅ 원본 게임 [" + selectedSource.KindLabel + "]  —  " + selectedSource.DisplayName;
                sourceStatusLabel.ForeColor = UiTheme.Ready;
            }
            else
            {
                sourceStatusLabel.Text = "❌ (필수) 원본 게임 (ISO / XEX / GOD)";
                sourceStatusLabel.ForeColor = UiTheme.Missing;
            }

            bool busy = IsBusy;
            patchButton.Enabled = HasSelectedSource() && !busy;
            saveAnywhereCheckBox.Enabled = !busy;
            autoGuardCheckBox.Enabled = !busy;
            healAfterBattleCheckBox.Enabled = !busy;
            weakenEnemiesCheckBox.Enabled = !busy;
            encoreCheckBox.Enabled = !busy;
            encoreHpCheckBox.Enabled = !busy;
            encoreAttackCheckBox.Enabled = !busy;
            encoreDefenseCheckBox.Enabled = !busy;
            encoreDamageCheckBox.Enabled = !busy;
            outputIsoCheckBox.Enabled = !busy;
            outputGodCheckBox.Enabled = !busy;
            outputXexCheckBox.Enabled = !busy;
            dropPanel.Enabled = !busy;
        }

        private void OnPatchButtonClick(object sender, EventArgs e)
        {
            if (!HasSelectedSource())
            {
                SetStatus("패치할 원본 게임(ISO / XEX / GOD)을 먼저 넣어 주세요.");
                return;
            }

            PatchOptions options = new PatchOptions();
            options.Source = selectedSource;
            options.OutputIso = outputIsoCheckBox.Checked;
            options.OutputGod = outputGodCheckBox.Checked;
            options.OutputXex = outputXexCheckBox.Checked;
            options.SaveAnywhere = saveAnywhereCheckBox.Checked;
            options.AutoGuard = autoGuardCheckBox.Checked;
            options.HealAfterBattle = healAfterBattleCheckBox.Checked;
            options.WeakenEnemies = weakenEnemiesCheckBox.Checked;
            options.EncoreEnemyHp = encoreHpCheckBox.Checked;
            options.EncoreEnemyAttack = encoreAttackCheckBox.Checked;
            options.EncoreEnemyDefense = encoreDefenseCheckBox.Checked;
            options.EncoreEnemyDamage = encoreDamageCheckBox.Checked;
            if (!options.HasOutput)
            {
                SetStatus("출력 형식(ISO / GOD / XEX)을 하나 이상 선택해 주세요.");
                return;
            }

            progressBar.Value = 0;
            SetStatus("패치 실행 중...");

            patchWorker = new BackgroundWorker();
            patchWorker.WorkerReportsProgress = true;
            patchWorker.DoWork += delegate(object s, DoWorkEventArgs args)
            {
                BackgroundWorker worker = (BackgroundWorker)s;
                PatchLog log = new PatchLog(delegate(int percent, string message, bool append)
                {
                    worker.ReportProgress(percent, new ProgressMessage { Text = message });
                });
                PatchEngine.Run(options, log);
            };
            patchWorker.ProgressChanged += delegate(object s, ProgressChangedEventArgs args)
            {
                if (args.ProgressPercentage >= 0)
                {
                    progressBar.Value = args.ProgressPercentage;
                }

                ProgressMessage message = args.UserState as ProgressMessage;
                if (message != null)
                {
                    AppendStatus(message.Text);
                }
            };
            patchWorker.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs args)
            {
                UpdateStatusDisplay();
                if (args.Error != null)
                {
                    AppendStatus("오류: " + args.Error.Message);
                    MessageBox.Show(this, args.Error.Message, "패치 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                MessageBox.Show(this, "한글 패치가 완료되었습니다.", "완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            patchWorker.RunWorkerAsync();
            UpdateStatusDisplay();
        }

        private void SetStatus(string message)
        {
            statusTextBox.Text = message;
            statusTextBox.SelectionStart = statusTextBox.TextLength;
            statusTextBox.ScrollToCaret();
        }

        private void AppendStatus(string message)
        {
            if (String.IsNullOrEmpty(message))
            {
                return;
            }

            if (statusTextBox.TextLength > 0)
            {
                statusTextBox.AppendText(Environment.NewLine);
            }

            statusTextBox.AppendText(message);
            statusTextBox.SelectionStart = statusTextBox.TextLength;
            statusTextBox.ScrollToCaret();
        }
    }
}
