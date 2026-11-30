using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace ClickerCn
{
    internal sealed class MainForm : Form
    {
        private static Palette P { get { return Theme.Current; } }

        private Color ColBg { get { return P.Bg; } }
        private Color ColCard { get { return P.Card; } }
        private Color ColInput { get { return P.Input; } }
        private Color ColText { get { return P.Text; } }
        private Color ColSub { get { return P.Sub; } }
        private Color ColLine { get { return P.Line; } }
        private Color ColBlue { get { return P.Blue; } }
        private Color ColBlueHot { get { return P.BlueHot; } }
        private Color ColRed { get { return P.Red; } }
        private Color ColRedHot { get { return P.RedHot; } }
        private Color ColGray { get { return P.Gray; } }
        private Color ColGrayHot { get { return P.GrayHot; } }
        private Color ColGreen { get { return P.Green; } }
        private Color ColWarn { get { return P.Warn; } }
        private Color ColDim { get { return P.Dim; } }

        private const int PanelW = 580;
        private const int PanelH = 640;
        private const int BaseW = 620;
        private const int BaseH = 842;
        private const uint MOD_NOREPEAT = 0x4000;

        private Settings cfg;
        private readonly ClickEngine engine = new ClickEngine();
        private readonly AimFinder aimer = new AimFinder();
        private readonly Macro macro = new Macro();
        private AimOverlay overlay;

        private System.Windows.Forms.Timer uiTimer;
        private System.Windows.Forms.Timer holdTimer;
        private System.Windows.Forms.Timer saveTimer;
        private NotifyIcon tray;
        private bool exiting;
        private bool holding;
        private bool lastRunning;
        private float uiScale = 1f;
        private UiButton btnTheme;
        private int capturingHotkey;
        private string hotkeyErrors = "";
        private double shownCps;
        private long sampleClicks;
        private DateTime sampleAt = DateTime.Now;
        private ManualResetEvent playStop;
        private Thread playThread;
        private Font fTitle;
        private Font fSub;
        private Font fCard;
        private Font fStatus;
        private Font fBtn;
        private Font fSmall;

        private Button[] tabButtons = new Button[4];
        private Panel[] tabPanels = new Panel[4];

        // 连点页
        private Button btnStart;
        private Button btnStop;
        private Button btnReset;
        private Button btnPick;
        private Button btnPickWindow;
        private Label lblStatus;
        private Label lblStatusDot;
        private Label lblBgWindow;
        private UiSlider trkCps;
        private TextBox txtCps;
        private TextBox txtJitter;
        private TextBox txtX;
        private TextBox txtY;
        private TextBox txtPress;
        private TextBox txtMaxClicks;
        private TextBox txtMaxSeconds;
        private RadioButton rbLeft;
        private RadioButton rbMid;
        private RadioButton rbRight;
        private RadioButton rbFollow;
        private RadioButton rbFixed;
        private RadioButton rbAim;
        private CheckBox chkMaxClicks;
        private CheckBox chkMaxSeconds;
        private CheckBox chkBackground;

        // 瞄准页
        private Button btnChooseImage;
        private Button btnTestFind;
        private Button btnPickSearchWindow;
        private Label lblImagePath;
        private Label lblAimResult;
        private Label lblSearchWindow;
        private UiSlider trkThreshold;
        private TextBox txtThreshold;
        private TextBox txtAimDx;
        private TextBox txtAimDy;
        private TextBox txtAimStable;
        private RadioButton rbSearchAll;
        private RadioButton rbSearchWindow;

        // 录制页
        private Button btnRecord;
        private Button btnStopRecord;
        private Button btnPlayMacro;
        private Button btnSaveMacro;
        private Button btnLoadMacro;
        private TextBox txtLoops;
        private Label lblMacroInfo;
        private Label lblMacroFile;
        private Label lblPlay;

        // 设置页
        private Button btnHkStart;
        private Button btnHkStop;
        private Button btnHkPick;
        private Button btnElevate;
        private Button btnPickForeground;
        private Button btnResetDefaults;
        private Label lblPrivilege;
        private Label lblForegroundWindow;
        private RadioButton rbToggle;
        private RadioButton rbHold;
        private CheckBox chkTopMost;
        private CheckBox chkTray;
        private CheckBox chkOnlyForeground;

        public MainForm()
        {
            cfg = Settings.Load();
            Theme.Set(cfg.DarkTheme);
            aimer.Threshold = cfg.Threshold;
            if (!string.IsNullOrEmpty(cfg.TemplatePath))
            {
                aimer.Load(cfg.TemplatePath);
            }

            Text = "中文连点器";
            ClientSize = new Size(BaseW, BaseH);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = ColBg;
            ForeColor = ColText;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;

            fTitle = new Font("Microsoft YaHei UI", 19F, FontStyle.Bold, GraphicsUnit.Point);
            fSub = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            fCard = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            fStatus = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold, GraphicsUnit.Point);
            fBtn = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            fSmall = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            Font = fSmall;

            BuildHeader();
            BuildTabs();
            ApplySettingsToUi();
            SetupTray();

            uiTimer = new System.Windows.Forms.Timer();
            uiTimer.Interval = 100;
            uiTimer.Tick += UiTimer_Tick;
            uiTimer.Start();

            holdTimer = new System.Windows.Forms.Timer();
            holdTimer.Interval = 30;
            holdTimer.Tick += delegate { CheckHoldRelease(); };
            holdTimer.Start();

            saveTimer = new System.Windows.Forms.Timer();
            saveTimer.Interval = 600;
            saveTimer.Tick += delegate
            {
                saveTimer.Stop();
                SaveSettings();
            };

            AttachDirtyTracking(this);
            KeyDown += MainForm_KeyDown;
        }

        // ---------------- 构建 ----------------

        private void BuildHeader()
        {
            UiCard accent = new UiCard();
            accent.Fill = ColBlueHot;
            accent.BorderColor = ColBlueHot;
            accent.Radius = 3;
            accent.BackColor = ColBg;
            accent.Location = new Point(10, 16);
            accent.Size = new Size(5, 38);
            Controls.Add(accent);

            Label title = new Label();
            title.Text = "中文连点器";
            title.Font = fTitle;
            title.ForeColor = ColText;
            title.BackColor = ColBg;
            title.AutoSize = true;
            title.Location = new Point(24, 12);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "连点 · 图像瞄准 · 宏录制　|　热键可在「设置」里改";
            sub.Font = fSub;
            sub.ForeColor = ColSub;
            sub.BackColor = ColBg;
            sub.AutoSize = true;
            sub.Location = new Point(26, 58);
            Controls.Add(sub);

            UiCard bar = new UiCard();
            bar.Fill = ColCard;
            bar.BorderColor = ColLine;
            bar.Radius = 10;
            bar.BackColor = ColBg;
            bar.Location = new Point(20, 786);
            bar.Size = new Size(580, 40);
            Controls.Add(bar);

            lblStatusDot = new Label();
            lblStatusDot.Text = "●";
            lblStatusDot.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            lblStatusDot.ForeColor = ColSub;
            lblStatusDot.BackColor = ColCard;
            lblStatusDot.AutoSize = true;
            lblStatusDot.Location = new Point(14, 9);
            bar.Controls.Add(lblStatusDot);

            lblStatus = new Label();
            lblStatus.Text = "就绪";
            lblStatus.Font = fStatus;
            lblStatus.ForeColor = ColSub;
            lblStatus.AutoSize = false;
            lblStatus.AutoEllipsis = true;
            lblStatus.BackColor = ColCard;
            lblStatus.Location = new Point(34, 8);
            lblStatus.Size = new Size(530, 24);
            bar.Controls.Add(lblStatus);

            btnTheme = new UiButton();
            btnTheme.Text = cfg.DarkTheme ? "浅色" : "深色";
            btnTheme.Font = fSmall;
            btnTheme.Normal = ColGray;
            btnTheme.Normal2 = ColGray;
            btnTheme.Hover = ColGrayHot;
            btnTheme.Pressed = Darken(ColGray, 0.92f);
            btnTheme.Gradient = false;
            btnTheme.Radius = 8;
            btnTheme.TextColor = P.GhostText;
            btnTheme.DisabledText = P.DisabledText;
            btnTheme.Disabled = P.DisabledFill;
            btnTheme.BackColor = ColBg;
            btnTheme.Cursor = Cursors.Hand;
            btnTheme.Size = new Size(88, 30);
            btnTheme.Location = new Point(492, 16);
            btnTheme.Click += delegate { SetTheme(!cfg.DarkTheme); };
            Controls.Add(btnTheme);
        }

        private void BuildTabs()
        {
            string[] names = new string[] { "连点", "瞄准", "录制", "设置" };
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                UiButton b = new UiButton();
                b.Text = names[i];
                b.Font = fBtn;
                b.Normal = ColGray;
                b.Normal2 = ColGrayHot;
                b.Hover = ColGrayHot;
                b.Pressed = Darken(ColGray, 0.9f);
                b.Gradient = false;
                b.Radius = 10;
                b.TextColor = P.GhostText;
                b.DisabledText = P.DisabledText;
                b.Disabled = P.DisabledFill;
                b.BackColor = ColBg;
                b.Size = new Size(136, 36);
                b.Location = new Point(20 + i * 144, 96);
                b.Cursor = Cursors.Hand;
                b.Click += delegate { SwitchTab(index); };
                Controls.Add(b);
                tabButtons[i] = b;

                Panel p = new Panel();
                p.BackColor = ColBg;
                p.Location = new Point(20, 142);
                p.Size = new Size(PanelW, PanelH);
                p.Visible = false;
                Controls.Add(p);
                tabPanels[i] = p;
            }

            BuildTabClicker(tabPanels[0]);
            BuildTabAim(tabPanels[1]);
            BuildTabMacro(tabPanels[2]);
            BuildTabSettings(tabPanels[3]);

            SwitchTab(0);
        }

        private void SwitchTab(int index)
        {
            for (int i = 0; i < 4; i++)
            {
                tabPanels[i].Visible = (i == index);
                UiButton tb = tabButtons[i] as UiButton;
                if (tb != null)
                {
                    tb.Selected = (i == index);
                    tb.Invalidate();
                }
            }
        }

        private Panel MakeCard(Control parent, string title, int x, int y, int w, int h)
        {
            UiCard card = new UiCard();
            card.Fill = ColCard;
            card.BorderColor = ColLine;
            card.Radius = 12;
            card.BackColor = ColBg;
            card.Location = new Point(x, y);
            card.Size = new Size(w, h);
            parent.Controls.Add(card);

            UiCard mark = new UiCard();
            mark.Fill = ColBlueHot;
            mark.BorderColor = ColBlueHot;
            mark.Radius = 2;
            mark.BackColor = ColCard;
            mark.Location = new Point(16, 14);
            mark.Size = new Size(4, 14);
            card.Controls.Add(mark);

            Label t = new Label();
            t.Text = title;
            t.Font = fCard;
            t.ForeColor = ColText;
            t.AutoSize = true;
            t.BackColor = ColCard;
            t.Location = new Point(28, 10);
            card.Controls.Add(t);
            return card;
        }

        private Label MakeLabel(Control parent, string text, int x, int y, bool subtle, int width)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = fSmall;
            l.ForeColor = subtle ? ColSub : ColText;
            l.BackColor = ColCard;
            l.Location = new Point(x, y);
            if (width > 0)
            {
                l.AutoSize = false;
                l.Size = new Size(width, 22);
                l.AutoEllipsis = true;
            }
            else
            {
                l.AutoSize = true;
            }
            parent.Controls.Add(l);
            return l;
        }

        private TextBox MakeInput(Control parent, int x, int y, int w, HorizontalAlignment align)
        {
            UiField f = new UiField();
            f.Fill = ColInput;
            f.BorderColor = ColLine;
            f.FocusColor = ColBlueHot;
            f.Radius = 8;
            f.BackColor = ColCard;
            f.Location = new Point(x, y);
            f.Size = new Size(w, 28);
            f.Box.Font = fSmall;
            f.Box.TextAlign = align;
            f.Box.BackColor = ColInput;
            f.Box.ForeColor = ColText;
            parent.Controls.Add(f);
            return f.Box;
        }

        private RadioButton MakeRadio(Control parent, string text, int x, int y, Color back)
        {
            RadioButton r = new RadioButton();
            r.Text = text;
            r.Font = fSmall;
            r.ForeColor = ColText;
            r.BackColor = back;
            r.AutoSize = true;
            r.Location = new Point(x, y);
            parent.Controls.Add(r);
            return r;
        }

        private CheckBox MakeCheck(Control parent, string text, int x, int y, Color back)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.Font = fSmall;
            c.ForeColor = ColText;
            c.BackColor = back;
            c.AutoSize = true;
            c.Location = new Point(x, y);
            parent.Controls.Add(c);
            return c;
        }

        private Button MakeButton(Control parent, string text, Color normal, Color hover, int x, int y, int w, int h)
        {
            UiButton b = new UiButton();
            b.Text = text;
            b.Font = fBtn;
            b.Normal = normal;
            b.Normal2 = hover;
            b.Hover = hover;
            b.Pressed = Darken(normal, 0.86f);
            b.TextColor = normal.Equals(ColGray) ? P.GhostText : Color.White;
            b.DisabledText = P.DisabledText;
            b.Disabled = P.DisabledFill;
            b.BackColor = ColCard;
            b.Cursor = Cursors.Hand;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            parent.Controls.Add(b);
            return b;
        }

        private static Color Darken(Color c, float f)
        {
            return Color.FromArgb(c.A, (int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
        }

        private UiSlider MakeSlider(Control parent, int x, int y, int w, int min, int max)
        {
            UiSlider t = new UiSlider();
            t.Minimum = min;
            t.Maximum = max;
            t.SmallChange = 1;
            t.TrackColor = P.Line;
            t.FillStart = P.Blue;
            t.FillEnd = P.BlueHot;
            t.ThumbColor = Color.White;
            t.ThumbRing = P.BlueHot;
            t.BackColor = ColCard;
            t.Location = new Point(x, y);
            t.Size = new Size(w, 34);
            parent.Controls.Add(t);
            return t;
        }

        private void BuildTabClicker(Panel p)
        {
            Panel c1 = MakeCard(p, "快捷操作", 0, 0, PanelW, 92);
            btnStart = MakeButton(c1, "▶  开始", ColBlue, ColBlueHot, 16, 36, 150, 44);
            btnStart.Click += delegate { StartClicking(); };
            btnStop = MakeButton(c1, "■  停止", ColRed, ColRedHot, 178, 36, 150, 44);
            btnStop.Enabled = false;
            btnStop.Click += delegate { StopClicking(); };
            btnReset = MakeButton(c1, "↺  重置", ColGray, ColGrayHot, 340, 36, 148, 44);
            btnReset.Click += delegate { ResetCounters(); };

            Panel c2 = MakeCard(p, "点击频率", 0, 104, PanelW, 116);
            trkCps = MakeSlider(c2, 14, 34, 290, 1, 1000);
            trkCps.ValueChanged += delegate { txtCps.Text = trkCps.Value.ToString(); };
            txtCps = MakeInput(c2, 320, 40, 70, HorizontalAlignment.Center);
            txtCps.Leave += delegate { txtCps.Text = ReadInt(txtCps, 100, 1, 1000).ToString(); };
            MakeLabel(c2, "次/秒", 396, 44, true, 0);
            MakeLabel(c2, "抖动 ±", 16, 86, true, 0);
            txtJitter = MakeInput(c2, 76, 82, 54, HorizontalAlignment.Center);
            MakeLabel(c2, "%（随机间隔，0 = 固定）", 138, 86, true, 0);

            Panel c3 = MakeCard(p, "点击设置", 0, 232, PanelW, 240);
            MakeLabel(c3, "鼠标按键", 16, 42, true, 0);
            Panel rg1 = new Panel();
            rg1.BackColor = ColCard;
            rg1.Location = new Point(90, 36);
            rg1.Size = new Size(320, 30);
            c3.Controls.Add(rg1);
            rbLeft = MakeRadio(rg1, "左键", 0, 2, ColCard);
            rbMid = MakeRadio(rg1, "中键", 84, 2, ColCard);
            rbRight = MakeRadio(rg1, "右键", 168, 2, ColCard);

            MakeLabel(c3, "点击位置", 16, 84, true, 0);
            Panel rg2 = new Panel();
            rg2.BackColor = ColCard;
            rg2.Location = new Point(90, 78);
            rg2.Size = new Size(440, 30);
            c3.Controls.Add(rg2);
            rbFollow = MakeRadio(rg2, "跟随鼠标", 0, 2, ColCard);
            rbFixed = MakeRadio(rg2, "固定坐标", 104, 2, ColCard);
            rbAim = MakeRadio(rg2, "图像瞄准", 208, 2, ColCard);

            MakeLabel(c3, "坐标", 16, 126, true, 0);
            txtX = MakeInput(c3, 96, 122, 74, HorizontalAlignment.Center);
            MakeLabel(c3, ",", 176, 126, true, 0);
            txtY = MakeInput(c3, 190, 122, 74, HorizontalAlignment.Center);
            btnPick = MakeButton(c3, "F8 取当前鼠标位置", ColGray, ColGrayHot, 276, 120, 160, 32);
            btnPick.Font = fSmall;
            btnPick.Click += delegate { PickCursorPosition(); };

            MakeLabel(c3, "按下时长", 16, 168, true, 0);
            txtPress = MakeInput(c3, 96, 164, 60, HorizontalAlignment.Center);
            MakeLabel(c3, "毫秒（0 = 按下即抬起）", 164, 168, true, 0);

            chkBackground = MakeCheck(c3, "后台点击（不移动鼠标）", 16, 204, ColCard);
            btnPickWindow = MakeButton(c3, "选取窗口", ColGray, ColGrayHot, 210, 200, 110, 30);
            btnPickWindow.Font = fSmall;
            btnPickWindow.Click += delegate { PickWindowDelayed(1); };
            lblBgWindow = MakeLabel(c3, "未选取", 330, 204, true, 240);

            Panel c4 = MakeCard(p, "自动停止条件", 0, 484, PanelW, 116);
            chkMaxClicks = MakeCheck(c4, "点击", 16, 42, ColCard);
            txtMaxClicks = MakeInput(c4, 78, 38, 110, HorizontalAlignment.Center);
            MakeLabel(c4, "次后自动停止", 198, 42, true, 0);
            chkMaxSeconds = MakeCheck(c4, "运行", 16, 82, ColCard);
            txtMaxSeconds = MakeInput(c4, 78, 78, 110, HorizontalAlignment.Center);
            MakeLabel(c4, "秒后自动停止", 198, 82, true, 0);

            chkBackground.CheckedChanged += delegate { btnPickWindow.Enabled = chkBackground.Checked; };
        }

        private void BuildTabAim(Panel p)
        {
            Panel c1 = MakeCard(p, "目标图片", 0, 0, PanelW, 130);
            btnChooseImage = MakeButton(c1, "选择图片…", ColBlue, ColBlueHot, 16, 36, 140, 36);
            btnChooseImage.Click += delegate { ChooseTemplate(); };
            lblImagePath = MakeLabel(c1, "（未选择）", 168, 42, true, 396);
            btnTestFind = MakeButton(c1, "测试查找", ColGray, ColGrayHot, 16, 82, 140, 32);
            btnTestFind.Font = fSmall;
            btnTestFind.Click += delegate { TestFind(); };
            lblAimResult = MakeLabel(c1, "先用截图工具截一小块目标，再从上面选进来。", 168, 86, true, 396);

            Panel c2 = MakeCard(p, "匹配设置", 0, 142, PanelW, 196);
            MakeLabel(c2, "相似度阈值", 16, 44, true, 0);
            trkThreshold = MakeSlider(c2, 96, 36, 250, 50, 99);
            txtThreshold = MakeInput(c2, 356, 44, 60, HorizontalAlignment.Center);
            MakeLabel(c2, "0.50 ~ 0.99，越高越严格", 424, 48, true, 0);
            trkThreshold.ValueChanged += delegate { txtThreshold.Text = (trkThreshold.Value / 100.0).ToString("0.00"); };

            MakeLabel(c2, "搜索范围", 16, 108, true, 0);
            rbSearchAll = MakeRadio(c2, "全屏", 96, 106, ColCard);
            rbSearchWindow = MakeRadio(c2, "指定窗口", 176, 106, ColCard);
            btnPickSearchWindow = MakeButton(c2, "选取窗口", ColGray, ColGrayHot, 286, 102, 110, 30);
            btnPickSearchWindow.Font = fSmall;
            btnPickSearchWindow.Click += delegate { PickWindowDelayed(2); };
            lblSearchWindow = MakeLabel(c2, "未选取", 406, 108, true, 160);

            MakeLabel(c2, "点击偏移", 16, 150, true, 0);
            txtAimDx = MakeInput(c2, 96, 146, 56, HorizontalAlignment.Center);
            MakeLabel(c2, ",", 158, 150, true, 0);
            txtAimDy = MakeInput(c2, 172, 146, 56, HorizontalAlignment.Center);
            MakeLabel(c2, "连续命中", 244, 150, true, 0);
            txtAimStable = MakeInput(c2, 316, 146, 50, HorizontalAlignment.Center);
            MakeLabel(c2, "次才点（抗误匹配）", 374, 150, true, 0);

            Label help = new Label();
            help.Font = fSmall;
            help.ForeColor = ColSub;
            help.BackColor = ColBg;
            help.Location = new Point(0, 356);
            help.Size = new Size(PanelW - 24, 300);
            help.Text =
                "怎么用：\r\n" +
                "1. 用系统截图（Win+Shift+S）截一小块「要点的东西」，存成 png\r\n" +
                "2. 点「选择图片…」把它载进来，可点「测试查找」验证（会画个蓝框）\r\n" +
                "3. 回连点页，把「点击位置」选成「图像瞄准」，然后 F6 开始\r\n\r\n" +
                "工作方式：命中后在命中点附近 100ms 级跟踪，每 350ms 才做一次全屏兜底，\r\n" +
                "所以命中稳定时点击可以跑得比较快；找不到目标就一直等，不会乱点。\r\n\r\n" +
                "注意：\r\n" +
                "· 4K 屏全屏搜索一次约 100~250ms，跟踪时只要 20~40ms\r\n" +
                "· 目标有缩放/旋转/半透明变化时匹配会失败，阈值可适当下调\r\n" +
                "· 搜索范围选「指定窗口」会更快，也能避开自己的窗口遮挡";
            p.Controls.Add(help);
        }

        private void BuildTabMacro(Panel p)
        {
            Panel c1 = MakeCard(p, "宏录制（只记录鼠标点击，不记录移动）", 0, 0, PanelW, 120);
            btnRecord = MakeButton(c1, "●  开始录制", ColRed, ColRedHot, 16, 36, 150, 44);
            btnRecord.Click += delegate { StartRecording(); };
            btnStopRecord = MakeButton(c1, "■  停止录制", ColGray, ColGrayHot, 178, 36, 150, 44);
            btnStopRecord.Enabled = false;
            btnStopRecord.Click += delegate { StopRecording(); };
            lblMacroInfo = MakeLabel(c1, "已记录 0 个事件", 340, 46, true, 220);

            Panel c2 = MakeCard(p, "回放", 0, 132, PanelW, 110);
            btnPlayMacro = MakeButton(c2, "▶  回放", ColBlue, ColBlueHot, 16, 36, 150, 44);
            btnPlayMacro.Click += delegate { PlayMacro(); };
            MakeLabel(c2, "循环", 190, 46, true, 0);
            txtLoops = MakeInput(c2, 232, 42, 60, HorizontalAlignment.Center);
            MakeLabel(c2, "次", 300, 46, true, 0);
            lblPlay = MakeLabel(c2, "就绪", 340, 46, true, 220);

            Panel c3 = MakeCard(p, "宏文件", 0, 254, PanelW, 116);
            btnSaveMacro = MakeButton(c3, "保存宏…", ColGray, ColGrayHot, 16, 36, 150, 36);
            btnSaveMacro.Font = fSmall;
            btnSaveMacro.Click += delegate { SaveMacroFile(); };
            btnLoadMacro = MakeButton(c3, "加载宏…", ColGray, ColGrayHot, 178, 36, 150, 36);
            btnLoadMacro.Font = fSmall;
            btnLoadMacro.Click += delegate { LoadMacroFile(); };
            lblMacroFile = MakeLabel(c3, "录制内容只在内存里，关程序就没了 —— 想留着就存成文件", 16, 76, true, 540);

            Label help = new Label();
            help.Font = fSmall;
            help.ForeColor = ColSub;
            help.BackColor = ColBg;
            help.Location = new Point(0, 382);
            help.Size = new Size(PanelW - 24, 260);
            help.Text =
                "用法：\r\n" +
                "1. 点「开始录制」，然后在目标上正常点几下（会记住点击顺序和间隔）\r\n" +
                "2. 录完点「停止录制」\r\n" +
                "3. 设好循环次数，点「回放」\r\n\r\n" +
                "回放到一半想停：按 F7（会一并停止回放）。\r\n\r\n" +
                "注意：\r\n" +
                "· 录制时会自动忽略落在本程序窗口上的点击，不会把「停止录制」那一下录进去\r\n" +
                "· 记录的是屏幕绝对坐标，窗口移动/分辨率变化后就对不上了\r\n" +
                "· 回放期间请别再手动点鼠标，否则会混进去";
            p.Controls.Add(help);
        }

        private void BuildTabSettings(Panel p)
        {
            Panel c1 = MakeCard(p, "热键（点按钮后按新键，可带 Ctrl/Alt/Shift）", 0, 0, PanelW, 230);
            MakeLabel(c1, "开始 / 停止切换", 16, 42, true, 0);
            btnHkStart = MakeButton(c1, "F6", ColGray, ColGrayHot, 146, 36, 150, 34);
            btnHkStart.Font = fSmall;
            btnHkStart.Click += delegate { BeginCapture(1); };

            MakeLabel(c1, "停止", 16, 90, true, 0);
            btnHkStop = MakeButton(c1, "F7", ColGray, ColGrayHot, 146, 84, 150, 34);
            btnHkStop.Font = fSmall;
            btnHkStop.Click += delegate { BeginCapture(2); };

            MakeLabel(c1, "取当前坐标", 16, 138, true, 0);
            btnHkPick = MakeButton(c1, "F8", ColGray, ColGrayHot, 146, 132, 150, 34);
            btnHkPick.Font = fSmall;
            btnHkPick.Click += delegate { BeginCapture(3); };

            MakeLabel(c1, "F1~F24 可裸绑；字母/数字必须配合 Ctrl、Alt 或 Shift，", 16, 172, true, 540);
            MakeLabel(c1, "否则会把那个键从全系统吞掉。Esc 取消捕获。", 16, 194, true, 540);

            Panel c2 = MakeCard(p, "行为", 0, 242, PanelW, 110);
            MakeLabel(c2, "激活方式", 16, 44, true, 0);
            rbToggle = MakeRadio(c2, "按一下开始 / 再按停止", 106, 42, ColCard);
            rbHold = MakeRadio(c2, "按住才连点", 360, 42, ColCard);
            chkTopMost = MakeCheck(c2, "窗口置顶", 16, 78, ColCard);
            chkTray = MakeCheck(c2, "关闭窗口时最小化到托盘", 160, 78, ColCard);
            chkTopMost.CheckedChanged += delegate { TopMost = chkTopMost.Checked; };

            Panel c3 = MakeCard(p, "权限（点不到某些窗口时看这里）", 0, 364, PanelW, 196);
            MakeLabel(c3, "运行权限", 16, 42, true, 0);
            lblPrivilege = MakeLabel(c3, "普通用户", 96, 42, false, 0);
            btnElevate = MakeButton(c3, "以管理员身份重启", ColBlue, ColBlueHot, 300, 34, 200, 34);
            btnElevate.Font = fSmall;
            btnElevate.Click += delegate { ElevateNow(); };

            chkOnlyForeground = MakeCheck(c3, "仅当下面窗口在前台时点击", 16, 78, ColCard);
            btnPickForeground = MakeButton(c3, "选取窗口", ColGray, ColGrayHot, 36, 108, 110, 30);
            btnPickForeground.Font = fSmall;
            btnPickForeground.Click += delegate { PickWindowDelayed(3); };
            lblForegroundWindow = MakeLabel(c3, "未选取", 160, 112, true, 380);

            Label note = new Label();
            note.Font = fSmall;
            note.ForeColor = ColDim;
            note.BackColor = ColCard;
            note.Location = new Point(16, 146);
            note.Size = new Size(548, 44);
            note.Text = "任务管理器、部分游戏这类窗口以管理员权限运行，普通进程的点击会被系统(UIPI)拦掉。\r\n需要时点上面的按钮，会弹一次 UAC；启动前也会检测目标窗口并提前提示。";
            c3.Controls.Add(note);

            Panel c4 = MakeCard(p, "其他", 0, 572, PanelW, 80);
            btnResetDefaults = MakeButton(c4, "恢复默认设置", ColGray, ColGrayHot, 16, 26, 170, 34);
            btnResetDefaults.Font = fSmall;
            btnResetDefaults.Click += delegate { ResetDefaults(); };
            MakeLabel(c4, "v3.0　配置在 %APPDATA%\\中文连点器\\settings.txt", 200, 32, true, 360);
        }

        // ---------------- 托盘 ----------------

        private void SetupTray()
        {
            tray = new NotifyIcon();
            tray.Icon = SystemIcons.Application;
            tray.Text = "中文连点器";
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("显示窗口", null, delegate { ShowFromTray(); });
            menu.Items.Add("开始", null, delegate { StartClicking(); });
            menu.Items.Add("停止", null, delegate { StopClicking(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate { ExitApp(); });
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowFromTray(); };
            tray.Visible = true;
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Native.SetForegroundWindow(Handle);
        }

        private void ExitApp()
        {
            exiting = true;
            Close();
        }

        // ---------------- 配置 ----------------

        private void ApplySettingsToUi()
        {
            trkCps.Value = Math.Max(trkCps.Minimum, Math.Min(trkCps.Maximum, cfg.Cps));
            txtCps.Text = cfg.Cps.ToString();
            txtJitter.Text = cfg.JitterPercent.ToString();

            rbLeft.Checked = cfg.MouseButton == 0;
            rbMid.Checked = cfg.MouseButton == 1;
            rbRight.Checked = cfg.MouseButton == 2;

            rbFollow.Checked = cfg.PositionMode == 0;
            rbFixed.Checked = cfg.PositionMode == 1;
            rbAim.Checked = cfg.PositionMode == 2;

            txtX.Text = cfg.FixedX.ToString();
            txtY.Text = cfg.FixedY.ToString();
            txtPress.Text = cfg.PressMs.ToString();

            chkBackground.Checked = cfg.UseBackground;
            btnPickWindow.Enabled = cfg.UseBackground;
            lblBgWindow.Text = cfg.BackgroundHwnd == 0 ? "未选取" : WindowTitle(new IntPtr(cfg.BackgroundHwnd));

            chkMaxClicks.Checked = cfg.LimitClicks;
            txtMaxClicks.Text = cfg.MaxClicks.ToString();
            chkMaxSeconds.Checked = cfg.LimitSeconds;
            txtMaxSeconds.Text = cfg.MaxSeconds.ToString();

            txtThreshold.Text = cfg.Threshold.ToString("0.00");
            trkThreshold.Value = Math.Max(trkThreshold.Minimum, Math.Min(trkThreshold.Maximum, (int)Math.Round(cfg.Threshold * 100)));
            rbSearchAll.Checked = cfg.SearchMode == 0;
            rbSearchWindow.Checked = cfg.SearchMode == 1;
            lblSearchWindow.Text = cfg.SearchHwnd == 0 ? "未选取" : WindowTitle(new IntPtr(cfg.SearchHwnd));
            lblImagePath.Text = string.IsNullOrEmpty(cfg.TemplatePath) ? "（未选择）" : ShortPath(cfg.TemplatePath);

            txtAimDx.Text = cfg.AimOffsetX.ToString();
            txtAimDy.Text = cfg.AimOffsetY.ToString();
            txtAimStable.Text = cfg.AimStable.ToString();

            rbToggle.Checked = cfg.ActivationMode == 0;
            rbHold.Checked = cfg.ActivationMode == 1;
            chkTopMost.Checked = cfg.TopMost;
            chkTray.Checked = cfg.CloseToTray;
            TopMost = cfg.TopMost;

            chkOnlyForeground.Checked = cfg.OnlyWhenForeground;
            lblForegroundWindow.Text = cfg.ForegroundHwnd == 0 ? "未选取" : WindowTitle(new IntPtr(cfg.ForegroundHwnd));

            btnHkStart.Text = HotkeyText(cfg.HotkeyStart, cfg.HotStartMods);
            btnHkStop.Text = HotkeyText(cfg.HotkeyStop, cfg.HotStopMods);
            btnHkPick.Text = HotkeyText(cfg.HotkeyPick, cfg.HotPickMods);

            if (btnStart != null) btnStart.Text = "▶  开始 (" + HotkeyText(cfg.HotkeyStart, cfg.HotStartMods) + ")";
            if (btnStop != null) btnStop.Text = "■  停止 (" + HotkeyText(cfg.HotkeyStop, cfg.HotStopMods) + ")";

            txtLoops.Text = cfg.MacroLoops.ToString();

            RefreshPrivilege();
        }

        private void RefreshPrivilege()
        {
            bool elevated = Native.IsSelfElevated();
            lblPrivilege.Text = elevated ? "管理员" : "普通用户";
            lblPrivilege.ForeColor = elevated ? ColGreen : ColWarn;
            btnElevate.Enabled = !elevated;
        }

        private void SaveSettings()
        {
            cfg.Cps = ReadInt(txtCps, 100, 1, 1000);
            cfg.JitterPercent = ReadInt(txtJitter, 0, 0, 90);
            cfg.MouseButton = rbMid.Checked ? 1 : (rbRight.Checked ? 2 : 0);
            cfg.PositionMode = rbFixed.Checked ? 1 : (rbAim.Checked ? 2 : 0);
            cfg.FixedX = ReadInt(txtX, 0, -32768, 32767);
            cfg.FixedY = ReadInt(txtY, 0, -32768, 32767);
            cfg.PressMs = ReadInt(txtPress, 0, 0, 5000);
            cfg.UseBackground = chkBackground.Checked;
            cfg.LimitClicks = chkMaxClicks.Checked;
            cfg.MaxClicks = ReadInt(txtMaxClicks, 1000, 1, 100000000);
            cfg.LimitSeconds = chkMaxSeconds.Checked;
            cfg.MaxSeconds = ReadInt(txtMaxSeconds, 60, 1, 86400);
            cfg.Threshold = ReadDouble(txtThreshold, 0.85, 0.5, 0.99);
            cfg.SearchMode = rbSearchWindow.Checked ? 1 : 0;
            cfg.AimOffsetX = ReadInt(txtAimDx, 0, -2000, 2000);
            cfg.AimOffsetY = ReadInt(txtAimDy, 0, -2000, 2000);
            cfg.AimStable = ReadInt(txtAimStable, 1, 1, 100);
            cfg.ActivationMode = rbHold.Checked ? 1 : 0;
            cfg.TopMost = chkTopMost.Checked;
            cfg.CloseToTray = chkTray.Checked;
            cfg.OnlyWhenForeground = chkOnlyForeground.Checked;
            cfg.MacroLoops = ReadInt(txtLoops, 1, 1, 10000);
            cfg.Save();
        }

        private void ResetDefaults()
        {
            if (engine.Running) StopClicking();
            cfg = new Settings();
            aimer.Clear();
            ApplySettingsToUi();
            RegisterHotkeys();
            SaveSettings();
            lblImagePath.Text = "（未选择）";
            lblAimResult.Text = "已恢复默认设置";
            SetStatus("已恢复默认设置", ColSub);
        }

        private void ElevateNow()
        {
            if (Native.IsSelfElevated())
            {
                SetStatus("当前已经是管理员权限", ColSub);
                return;
            }
            SaveSettings();
            try
            {
                Program.ReleaseInstanceMutex();
                ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath);
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                exiting = true;
                Close();
            }
            catch (Exception)
            {
                SetStatus("已取消提权（UAC 被拒绝），仍以普通权限运行", ColWarn);
            }
        }

        // ---------------- 交互 ----------------

        private void StartClicking()
        {
            if (engine.Running) return;
            SaveSettings();

            aimer.Threshold = cfg.Threshold;
            if (cfg.PositionMode == 2 && !aimer.HasTemplate)
            {
                SetStatus("图像瞄准还没有选择目标图片（去「瞄准」页）", ColWarn);
                return;
            }
            if (cfg.UseBackground && cfg.BackgroundHwnd == 0)
            {
                SetStatus("勾了后台点击但没选窗口", ColWarn);
                return;
            }
            if (cfg.OnlyWhenForeground && cfg.ForegroundHwnd == 0)
            {
                SetStatus("勾了「仅当窗口在前台」但没选窗口（设置页）", ColWarn);
                return;
            }

            int px = 0;
            int py = 0;
            if (cfg.PositionMode == 1)
            {
                px = cfg.FixedX;
                py = cfg.FixedY;
            }
            else if (cfg.PositionMode == 0)
            {
                Native.POINT cp;
                Native.GetCursorPos(out cp);
                px = cp.X;
                py = cp.Y;
            }

            if (cfg.PositionMode != 2 && Bounds.Contains(px, py))
            {
                SetStatus("目标点在连点器窗口内，会点到自己的界面 —— 把窗口挪开或换个坐标", ColWarn);
                return;
            }

            IntPtr target = IntPtr.Zero;
            if (cfg.UseBackground)
            {
                target = new IntPtr(cfg.BackgroundHwnd);
            }
            else if (cfg.PositionMode != 2)
            {
                Native.POINT p;
                p.X = px;
                p.Y = py;
                target = Native.WindowFromPoint(p);
            }

            if (target != IntPtr.Zero)
            {
                string problem = EvaluateTarget(target);
                if (problem != null)
                {
                    SetStatus(problem, ColWarn);
                    return;
                }
            }

            shownCps = 0;
            sampleClicks = 0;
            sampleAt = DateTime.Now;
            engine.Start(cfg, aimer, GetSearchArea());

            btnStart.Enabled = false;
            btnStop.Enabled = true;
            SetInputsEnabled(false);
        }

        private void StopClicking()
        {
            engine.Stop();
            btnStart.Enabled = true;
            btnStop.Enabled = false;
            SetInputsEnabled(true);
            holding = false;
            if (playStop != null) playStop.Set();
            if (overlay != null) overlay.HideFrame();
        }

        private void ToggleClicking()
        {
            if (engine.Running) StopClicking();
            else StartClicking();
        }

        private void ResetCounters()
        {
            if (engine.Running) StopClicking();
            Interlocked.Exchange(ref engine.Clicks, 0);
            sampleClicks = 0;
            shownCps = 0;
            SetStatus("就绪", ColSub);
        }

        private void SetInputsEnabled(bool on)
        {
            trkCps.Enabled = on;
            txtCps.Enabled = on;
            txtJitter.Enabled = on;
            rbLeft.Enabled = on;
            rbMid.Enabled = on;
            rbRight.Enabled = on;
            rbFollow.Enabled = on;
            rbFixed.Enabled = on;
            rbAim.Enabled = on;
            txtX.Enabled = on;
            txtY.Enabled = on;
            txtPress.Enabled = on;
            btnPick.Enabled = on;
            chkBackground.Enabled = on;
            btnPickWindow.Enabled = on && chkBackground.Checked;
            chkMaxClicks.Enabled = on;
            txtMaxClicks.Enabled = on;
            chkMaxSeconds.Enabled = on;
            txtMaxSeconds.Enabled = on;
        }

        private void PickCursorPosition()
        {
            Native.POINT p;
            if (!Native.GetCursorPos(out p)) return;
            txtX.Text = p.X.ToString();
            txtY.Text = p.Y.ToString();
            rbFixed.Checked = true;
            SetStatus(string.Format("已取坐标：{0}, {1}", p.X, p.Y), ColSub);
        }

        private void ChooseTemplate()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string err = aimer.Load(d.FileName);
                if (err != null)
                {
                    lblAimResult.Text = "载入失败：" + err;
                    return;
                }
                cfg.TemplatePath = d.FileName;
                lblImagePath.Text = ShortPath(d.FileName);
                lblAimResult.Text = "已载入，可点「测试查找」验证";
                SaveSettings();
            }
        }

        private void TestFind()
        {
            if (!aimer.HasTemplate)
            {
                lblAimResult.Text = "先选择目标图片";
                return;
            }
            aimer.Threshold = ReadDouble(txtThreshold, 0.85, 0.5, 0.99);
            int x;
            int y;
            double score;
            Cursor = Cursors.WaitCursor;
            bool ok;
            try { ok = aimer.Find(GetSearchArea(), out x, out y, out score); }
            finally { Cursor = Cursors.Default; }

            if (ok)
            {
                lblAimResult.Text = string.Format("找到：({0},{1})　相似度 {2:0.00}　耗时 {3}ms", x, y, score, aimer.LastMs);
                ShowOverlayAt(x, y, 3000);
            }
            else
            {
                lblAimResult.Text = string.Format("未找到（最佳 {0:0.00} < 阈值 {1:0.00}）{2}", score, aimer.Threshold,
                    string.IsNullOrEmpty(aimer.LastError) ? "" : "　" + aimer.LastError);
            }
        }

        private void ShowOverlayAt(int cx, int cy, int autoHideMs)
        {
            if (overlay == null) overlay = new AimOverlay();
            int w = Math.Max(8, aimer.TemplateWidth);
            int h = Math.Max(8, aimer.TemplateHeight);
            overlay.ShowAt(new Rectangle(cx - w / 2, cy - h / 2, w, h));

            if (autoHideMs > 0)
            {
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                t.Interval = autoHideMs;
                t.Tick += delegate
                {
                    t.Stop();
                    t.Dispose();
                    if (overlay != null) overlay.HideFrame();
                };
                t.Start();
            }
        }

        private void PickWindowDelayed(int kind)
        {
            SetStatus("3 秒后取光标下的窗口，请把鼠标移到目标窗口上…", ColSub);
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 3000;
            t.Tick += delegate(object s, EventArgs e)
            {
                t.Stop();
                t.Dispose();
                Native.POINT p;
                Native.GetCursorPos(out p);
                IntPtr h = Native.RootWindow(Native.WindowFromPoint(p));
                if (h == IntPtr.Zero)
                {
                    SetStatus("没有取到窗口", ColSub);
                    return;
                }
                string title = WindowTitle(h);
                if (kind == 1) cfg.BackgroundHwnd = h.ToInt64();
                else if (kind == 2) cfg.SearchHwnd = h.ToInt64();
                else cfg.ForegroundHwnd = h.ToInt64();

                if (kind == 1) lblBgWindow.Text = title;
                else if (kind == 2) lblSearchWindow.Text = title;
                else lblForegroundWindow.Text = title;

                if (!Native.IsSelfElevated() && Native.IsWindowElevated(h))
                {
                    string problem = EvaluateTarget(h);
                    SetStatus("已选取 —— " + (problem == null ? "该窗口是管理员权限，普通权限点不到" : problem), ColWarn);
                }
                else
                {
                    SetStatus("已选取窗口：" + title, ColSub);
                }
                SaveSettings();
            };
            t.Start();
        }

        // ---------------- 热键 ----------------

        private static string ModsText(int mods)
        {
            string s = "";
            if ((mods & 2) != 0) s += "Ctrl+";
            if ((mods & 1) != 0) s += "Alt+";
            if ((mods & 4) != 0) s += "Shift+";
            if ((mods & 8) != 0) s += "Win+";
            return s;
        }

        private static string HotkeyText(string key, int mods)
        {
            return ModsText(mods) + key;
        }

        private void BeginCapture(int which)
        {
            capturingHotkey = which;
            if (which == 1) btnHkStart.Text = "按新键…";
            else if (which == 2) btnHkStop.Text = "按新键…";
            else btnHkPick.Text = "按新键…";
            SetStatus("请按下要绑定的按键（F 键可裸绑；字母/数字请带 Ctrl/Alt/Shift；Esc 取消）", ColSub);
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (capturingHotkey == 0) return;

            Keys key = e.KeyCode;
            e.Handled = true;
            e.SuppressKeyPress = true;

            if (key == Keys.Escape)
            {
                capturingHotkey = 0;
                RefreshHotkeyButtons();
                return;
            }

            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu ||
                key == Keys.LWin || key == Keys.RWin || key == Keys.None)
            {
                return;
            }

            int mods = 0;
            if ((Control.ModifierKeys & Keys.Control) != 0) mods |= 2;
            if ((Control.ModifierKeys & Keys.Alt) != 0) mods |= 1;
            if ((Control.ModifierKeys & Keys.Shift) != 0) mods |= 4;
            if ((Control.ModifierKeys & Keys.LWin) != 0 || (Control.ModifierKeys & Keys.RWin) != 0) mods |= 8;

            bool functionKey = key >= Keys.F1 && key <= Keys.F24;
            if (mods == 0 && !functionKey)
            {
                SetStatus("裸字母/数字键会把该键从全系统吞掉 —— 请按住 Ctrl / Alt / Shift 再按一次", ColWarn);
                return;
            }

            if (capturingHotkey == 1)
            {
                cfg.HotkeyStart = key.ToString();
                cfg.HotStartMods = mods;
            }
            else if (capturingHotkey == 2)
            {
                cfg.HotkeyStop = key.ToString();
                cfg.HotStopMods = mods;
            }
            else
            {
                cfg.HotkeyPick = key.ToString();
                cfg.HotPickMods = mods;
            }

            capturingHotkey = 0;
            RefreshHotkeyButtons();
            RegisterHotkeys();
            SaveSettings();
        }

        private void RefreshHotkeyButtons()
        {
            btnHkStart.Text = HotkeyText(cfg.HotkeyStart, cfg.HotStartMods);
            btnHkStop.Text = HotkeyText(cfg.HotkeyStop, cfg.HotStopMods);
            btnHkPick.Text = HotkeyText(cfg.HotkeyPick, cfg.HotPickMods);
            if (btnStart != null) btnStart.Text = "▶  开始 (" + HotkeyText(cfg.HotkeyStart, cfg.HotStartMods) + ")";
            if (btnStop != null) btnStop.Text = "■  停止 (" + HotkeyText(cfg.HotkeyStop, cfg.HotStopMods) + ")";
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTitleBar();
            RegisterHotkeys();
        }

        private void UnregisterHotkeys()
        {
            Native.UnregisterHotKey(Handle, 1);
            Native.UnregisterHotKey(Handle, 2);
            Native.UnregisterHotKey(Handle, 3);
        }

        private void RegisterHotkeys()
        {
            if (Handle == IntPtr.Zero) return;
            UnregisterHotkeys();
            hotkeyErrors = "";
            RegisterOne(1, cfg.HotkeyStart, cfg.HotStartMods, "开始");
            RegisterOne(2, cfg.HotkeyStop, cfg.HotStopMods, "停止");
            RegisterOne(3, cfg.HotkeyPick, cfg.HotPickMods, "取坐标");
            if (hotkeyErrors.Length > 0)
            {
                SetStatus("热键被占用：" + hotkeyErrors, ColWarn);
            }
        }

        private void RegisterOne(int id, string name, int mods, string label)
        {
            Keys k;
            if (!Enum.TryParse<Keys>(name, true, out k))
            {
                hotkeyErrors += label + " ";
                return;
            }
            if (!Native.RegisterHotKey(Handle, id, (uint)(mods | (int)MOD_NOREPEAT), (uint)k))
            {
                hotkeyErrors += label + "(" + HotkeyText(name, mods) + ") ";
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_HOTKEY = 0x0312;
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == 1)
                {
                    if (cfg.ActivationMode == 1)
                    {
                        if (!engine.Running)
                        {
                            StartClicking();
                        }
                        if (engine.Running) holding = true;
                    }
                    else
                    {
                        ToggleClicking();
                    }
                }
                else if (id == 2)
                {
                    StopClicking();
                }
                else if (id == 3)
                {
                    PickCursorPosition();
                }
            }
            base.WndProc(ref m);
        }

        private void CheckHoldRelease()
        {
            if (!holding || !engine.Running) return;
            Keys k;
            if (!Enum.TryParse<Keys>(cfg.HotkeyStart, true, out k)) return;
            if ((Native.GetAsyncKeyState((int)k) & 0x8000) == 0)
            {
                StopClicking();
            }
        }

        // ---------------- 宏 ----------------

        private void StartRecording()
        {
            if (engine.Running) StopClicking();
            macro.HasExclude = true;
            macro.ExcludeBounds = Bounds;
            string err = macro.Start();
            if (err != null)
            {
                lblMacroInfo.Text = err;
                return;
            }
            btnRecord.Enabled = false;
            btnStopRecord.Enabled = true;
            lblMacroInfo.Text = "录制中… 点几下目标，然后停止";
        }

        private void StopRecording()
        {
            macro.StopRecord();
            btnRecord.Enabled = true;
            btnStopRecord.Enabled = false;
            lblMacroInfo.Text = string.Format("已记录 {0} 个事件", macro.Count);
        }

        private void PlayMacro()
        {
            if (playThread != null && playThread.IsAlive)
            {
                if (playStop != null) playStop.Set();
                return;
            }
            Macro.Step[] seq = macro.Snapshot();
            if (seq.Length == 0)
            {
                lblPlay.Text = "没有录制内容";
                return;
            }
            int loops = ReadInt(txtLoops, 1, 1, 10000);
            SaveSettings();

            playStop = new ManualResetEvent(false);
            ManualResetEvent stop = playStop;
            playThread = new Thread(delegate() { macro.Play(seq, loops, stop); });
            playThread.IsBackground = true;
            playThread.Start();
            lblPlay.Text = "回放中…";
        }

        private void SaveMacroFile()
        {
            if (macro.Count == 0)
            {
                lblMacroFile.Text = "没有可保存的内容";
                return;
            }
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "宏文件|*.macro|所有文件|*.*";
                d.FileName = "macro1.macro";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string err = macro.Save(d.FileName);
                lblMacroFile.Text = err == null ? "已保存：" + ShortPath(d.FileName) : ("保存失败：" + err);
            }
        }

        private void LoadMacroFile()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "宏文件|*.macro|所有文件|*.*";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string err = macro.Load(d.FileName);
                if (err != null)
                {
                    lblMacroFile.Text = "加载失败：" + err;
                    return;
                }
                lblMacroFile.Text = "已加载：" + ShortPath(d.FileName);
                lblMacroInfo.Text = string.Format("已记录 {0} 个事件", macro.Count);
            }
        }

        // ---------------- 定时刷新 ----------------

        private void UiTimer_Tick(object sender, EventArgs e)
        {
            long c = Interlocked.Read(ref engine.Clicks);

            if (engine.Running)
            {
                DateTime now = DateTime.Now;
                double dt = (now - sampleAt).TotalSeconds;
                if (dt >= 0.5)
                {
                    shownCps = (c - sampleClicks) / dt;
                    sampleClicks = c;
                    sampleAt = now;
                }
                TimeSpan ts = TimeSpan.FromSeconds(engine.ElapsedSeconds);
                string aim = (cfg.PositionMode == 2 && engine.AimInfo.Length > 0) ? "　·　" + engine.AimInfo : "";
                lblStatus.Text = string.Format("运行中 · {0:N0} 次 · {1:0.0} 次/秒 · {2:00}:{3:00}{4}",
                    c, shownCps, (int)ts.TotalMinutes, ts.Seconds, aim);
                lblStatus.ForeColor = ColGreen;
                lastRunning = true;

                if (cfg.PositionMode == 2 && engine.AimHit)
                {
                    ShowOverlayAt(engine.AimHitX, engine.AimHitY, 0);
                }
                else if (overlay != null)
                {
                    overlay.HideFrame();
                }

                if (tray != null)
                {
                    tray.Text = string.Format("中文连点器 · 运行中 {0:N0} 次", c);
                }
            }
            else
            {
                if (lastRunning)
                {
                    lastRunning = false;
                    btnStart.Enabled = true;
                    btnStop.Enabled = false;
                    SetInputsEnabled(true);
                    if (overlay != null) overlay.HideFrame();
                    if (engine.LastError.Length > 0)
                    {
                        SetStatus("已停止（出错：" + engine.LastError + "）", Color.FromArgb(248, 120, 120));
                    }
                    else if (engine.Status.Length > 0)
                    {
                        SetStatus(string.Format("已停止 · 共 {0:N0} 次（{1}）", c, engine.Status), ColSub);
                    }
                    else
                    {
                        SetStatus(string.Format("已停止 · 共 {0:N0} 次", c), ColSub);
                    }
                }
                if (tray != null && tray.Text != "中文连点器 · 就绪")
                {
                    tray.Text = "中文连点器 · 就绪";
                }
            }

            if (macro.Recording)
            {
                lblMacroInfo.Text = string.Format("录制中… 已记录 {0} 个事件", macro.Count);
            }

            if (playThread != null && !playThread.IsAlive)
            {
                playThread = null;
                lblPlay.Text = "回放结束";
            }
            else if (playThread != null && playThread.IsAlive)
            {
                lblPlay.Text = "回放中…";
            }
        }

        private void SetStatus(string text, Color color)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = color;
            if (lblStatusDot != null)
            {
                lblStatusDot.ForeColor = color;
            }
        }

        // ---------------- 生命周期 ----------------

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            int dpi = 96;
            try { dpi = (int)Native.GetDpiForWindow(Handle); }
            catch
            {
                try { using (Graphics g = CreateGraphics()) { dpi = (int)Math.Round(g.DpiX); } }
                catch { }
            }
            if (dpi < 96) dpi = 96;

            uiScale = dpi / 96f;
            if (uiScale < 1f) uiScale = 1f;
            RelayoutUi();
        }

        private static void ScaleBounds(Control c, float s)
        {
            c.Location = new Point((int)Math.Round(c.Left * s), (int)Math.Round(c.Top * s));
            c.Size = new Size((int)Math.Round(c.Width * s), (int)Math.Round(c.Height * s));
            if (c is UiField) return;   // 内部 TextBox 由控件自己按高度排版
            foreach (Control child in c.Controls)
            {
                ScaleBounds(child, s);
            }
        }

        private void AttachDirtyTracking(Control root)
        {
            foreach (Control c in root.Controls)
            {
                TextBox tb = c as TextBox;
                if (tb != null) tb.TextChanged += delegate { MarkDirty(); };

                CheckBox cb = c as CheckBox;
                if (cb != null) cb.CheckedChanged += delegate { MarkDirty(); };

                RadioButton rb = c as RadioButton;
                if (rb != null) rb.CheckedChanged += delegate { MarkDirty(); };

                UiSlider tr = c as UiSlider;
                if (tr != null) tr.ValueChanged += delegate { MarkDirty(); };

                if (c.Controls.Count > 0) AttachDirtyTracking(c);
            }
        }

        private void MarkDirty()
        {
            if (saveTimer == null) return;
            saveTimer.Stop();
            saveTimer.Start();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveSettings();

            if (!exiting && cfg.CloseToTray)
            {
                e.Cancel = true;
                Hide();
                if (tray != null)
                {
                    tray.ShowBalloonTip(1500, "中文连点器", "已最小化到托盘，双击图标恢复。", ToolTipIcon.Info);
                }
                return;
            }

            if (uiTimer != null) uiTimer.Stop();
            if (holdTimer != null) holdTimer.Stop();
            if (saveTimer != null) saveTimer.Stop();
            if (playStop != null) playStop.Set();
            engine.Stop();
            macro.StopRecord();
            UnregisterHotkeys();
            if (overlay != null)
            {
                overlay.Dispose();
                overlay = null;
            }
            if (tray != null)
            {
                tray.Visible = false;
                tray.Dispose();
            }
            base.OnFormClosing(e);
        }

        // ---------------- 工具 ----------------

        /// <summary>判断目标窗口能不能点：能点返回 null，否则返回原因。</summary>
        private string EvaluateTarget(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return null;

            uint pid;
            Native.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0) return null;

            int ptype;
            int psigner;
            int perr = Native.TryGetProtection(pid, out ptype, out psigner);
            if (perr == 0 && ptype != 0)
            {
                return string.Format(
                    "目标进程受系统保护（{0}，签名级别：{1}），即使以管理员运行也无法点击",
                    ptype == 2 ? "PP" : "PPL", Native.ProtectionSignerName(psigner));
            }

            int il;
            int ierr = Native.TryGetIntegrityLevel(pid, out il);
            if (ierr == 0)
            {
                int selfIl;
                if (Native.TryGetIntegrityLevel((uint)Process.GetCurrentProcess().Id, out selfIl) != 0)
                {
                    selfIl = Native.IsSelfElevated() ? 0x3000 : 0x2000;
                }
                if (il >= 0x4000)
                {
                    return "目标窗口属于 SYSTEM 级进程（锁屏/系统界面之类），任何用户态程序都无法点击";
                }
                if (il > selfIl)
                {
                    return "目标窗口以管理员权限运行，普通权限点不到 —— 用「设置 → 以管理员身份重启」";
                }
                return null;
            }

            if (ierr == 5 || perr == 5)
            {
                return "目标进程无法查询（系统级或受保护进程），这类窗口连管理员也点不到";
            }
            return null;
        }

        private void RelayoutUi()
        {
            ClientSize = new Size(
                (int)Math.Round(BaseW * uiScale),
                (int)Math.Round(BaseH * uiScale));

            if (uiScale > 1.02f)
            {
                SuspendLayout();
                foreach (Control c in Controls)
                {
                    ScaleBounds(c, uiScale);
                }
                ResumeLayout(true);
            }

            Rectangle wa = Screen.FromControl(this).WorkingArea;
            Location = new Point(
                wa.X + (wa.Width - Width) / 2,
                wa.Y + (wa.Height - Height) / 2);
        }

        private void ApplyTitleBar()
        {
            int flag = P.Dark ? 1 : 0;
            Native.DwmSetWindowAttribute(Handle, 20, ref flag, 4);
            Native.DwmSetWindowAttribute(Handle, 19, ref flag, 4);

            // Win11：系统是深色模式时，浅色主题也强制浅色标题栏
            int caption = P.Dark ? -1 : 0x00FBF6F3;
            int captionText = P.Dark ? -1 : 0x002A170F;
            Native.DwmSetWindowAttribute(Handle, 35, ref caption, 4);
            Native.DwmSetWindowAttribute(Handle, 36, ref captionText, 4);
        }

        private void SetTheme(bool dark)
        {
            if (cfg.DarkTheme == dark) return;
            SaveSettings();
            if (engine.Running) StopClicking();

            cfg.DarkTheme = dark;
            Theme.Set(dark);
            RebuildUi();
            ApplySettingsToUi();
            AttachDirtyTracking(this);
            SaveSettings();
        }

        private void RebuildUi()
        {
            SuspendLayout();
            for (int i = Controls.Count - 1; i >= 0; i--)
            {
                Control c = Controls[i];
                Controls.RemoveAt(i);
                c.Dispose();
            }
            BackColor = ColBg;
            ForeColor = ColText;
            BuildHeader();
            BuildTabs();
            ApplyTitleBar();
            RelayoutUi();
            ResumeLayout(true);
        }

        private Rectangle GetSearchArea()
        {
            if (cfg.SearchMode == 1 && cfg.SearchHwnd != 0)
            {
                Native.RECT r;
                if (Native.GetWindowRect(new IntPtr(cfg.SearchHwnd), out r))
                {
                    if (r.Right > r.Left && r.Bottom > r.Top)
                    {
                        return new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
                    }
                }
            }
            return SystemInformation.VirtualScreen;
        }

        private static string WindowTitle(IntPtr h)
        {
            int len = Native.GetWindowTextLength(h);
            if (len <= 0) return "(无标题)";
            System.Text.StringBuilder sb = new System.Text.StringBuilder(len + 1);
            Native.GetWindowText(h, sb, sb.Capacity);
            return sb.ToString();
        }

        private static string ShortPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            if (path.Length <= 52) return path;
            return path.Substring(0, 22) + "…" + path.Substring(path.Length - 26);
        }

        private int ReadInt(TextBox tb, int fallback, int min, int max)
        {
            int v;
            if (!int.TryParse((tb.Text ?? "").Trim(), out v)) v = fallback;
            if (v < min) v = min;
            if (v > max) v = max;
            tb.Text = v.ToString();
            return v;
        }

        private double ReadDouble(TextBox tb, double fallback, double min, double max)
        {
            double v;
            if (!double.TryParse((tb.Text ?? "").Trim(), out v)) v = fallback;
            if (v < min) v = min;
            if (v > max) v = max;
            tb.Text = v.ToString("0.00");
            return v;
        }
    }
}
