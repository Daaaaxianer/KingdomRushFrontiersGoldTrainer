using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class LiveTrainer : Form
{
    const string SettingsFolder = "KRFLocalGoldTrainer";
    const string ChineseGame = "王国保卫战：前线";
    const string EnglishGame = "Kingdom Rush Frontiers";
    static readonly string LanguagePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        SettingsFolder, "language.txt");

    enum Phase { Idle, Searching, Attaching, Ready, Canceled, Detached, Exited, Failed, Closing, Preview }

    readonly GoldSlider slider = new GoldSlider();
    readonly Label heading = new Label(), number = new Label(), stateTitle = new Label(),
        stateDot = new Label(), detail = new Label();
    readonly SoftButton minus = new SoftButton(), plus = new SoftButton(), action = new SoftButton(),
        reset = new SoftButton(), language = new SoftButton();
    readonly ToolTip hints = new ToolTip { UseAnimation = false, UseFading = false };
    readonly System.Windows.Forms.Timer pulse = new System.Windows.Forms.Timer { Interval = 250 };
    readonly Func<CancellationToken, ConnectionSession> connectionFactory;
    readonly Stopwatch attachTime = new Stopwatch();
    readonly bool preview;
    ConnectionSession session;
    CancellationTokenSource cancellation;
    bool closeAfterConnect, english;
    Phase phase;
    Exception lastError;

    [STAThread]
    static void Main()
    {
        bool first;
        using (var mutex = new Mutex(true, @"Local\KRFLocalGoldUI", out first))
        {
            if (!first)
            {
                MessageBox.Show(ReadLanguage()
                    ? "Close the running trainer before opening this version."
                    : "请先退出已打开的修改器，再启动此版本。", EnglishGame);
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LiveTrainer());
        }
    }

    internal LiveTrainer() : this(false) {}
    internal LiveTrainer(bool previewOnly) : this(previewOnly, ConnectionSession.Open) {}
    internal LiveTrainer(bool previewOnly, Func<CancellationToken, ConnectionSession> factory)
    {
        SuspendLayout();
        connectionFactory = factory;
        preview = previewOnly;
        english = !preview && ReadLanguage();
        Font = new Font("Microsoft YaHei UI", 10);
        ClientSize = new Size(480, 350);
        ForeColor = Theme.Ink;
        BackColor = Theme.Paper;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        using (var stream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("AppIcon"))
            if (stream != null) Icon = new Icon(stream);

        PlaceLabel(heading, 28, 23, 320, 35, 17, Theme.Ink, true);
        Setup(language, "", 366, 23, 86, 34, 9, false, 5);
        language.Click += delegate
        {
            SetEnglish(!english);
            if (!preview)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(LanguagePath));
                    File.WriteAllText(LanguagePath, english ? "en" : "zh-CN");
                }
                catch (IOException) {}
                catch (UnauthorizedAccessException) {}
            }
        };

        PlaceLabel(number, 105, 61, 270, 77, 42, Theme.Ink, false);
        number.Font = new Font("Segoe UI", 42);
        number.TextAlign = ContentAlignment.MiddleCenter;
        Setup(minus, "−", 28, 78, 48, 48, 20, false, 0);
        Setup(plus, "+", 404, 78, 48, 48, 20, false, 2);
        minus.Corner = plus.Corner = 24;
        minus.Click += delegate { slider.Value--; };
        plus.Click += delegate { slider.Value++; };
        slider.SetBounds(28, 138, 424, 42);
        slider.TabIndex = 1;
        slider.BackColor = Theme.Paper;
        slider.ValueChanged += delegate { UpdateRate(); };
        Controls.Add(slider);
        PlaceLabel(new Label { Text = "1×" }, 41, 176, 45, 23, 9, Theme.Muted, false);
        PlaceLabel(new Label { Text = "10×", TextAlign = ContentAlignment.TopRight },
            389, 176, 50, 23, 9, Theme.Muted, false);

        PlaceLabel(stateDot, 28, 210, 18, 20, 9, Theme.Muted, false);
        stateDot.Text = "●";
        PlaceLabel(stateTitle, 48, 208, 405, 23, 10, Theme.Ink, true);
        PlaceLabel(detail, 48, 233, 402, 48, 9, Theme.Muted, false);
        detail.AutoEllipsis = true;
        Setup(action, "", 28, 287, 248, 43, 11, true, 3);
        Setup(reset, "", 288, 287, 164, 43, 11, false, 4);
        action.Click += delegate
        {
            if (session != null) Detach(phase == Phase.Attaching ? Phase.Canceled : Phase.Detached);
            else if (cancellation != null) { action.Enabled = false; cancellation.Cancel(); }
            else ConnectAsync();
        };
        reset.Click += delegate { slider.Value = 1; };
        pulse.Tick += delegate { RefreshSession(); };
        pulse.Start();
        FormClosing += OnClosing;
        Deactivate += delegate { slider.Capture = false; };
        phase = preview ? Phase.Preview : Phase.Idle;
        SetEnglish(english);
        UpdateRate();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(true);
    }

    static bool ReadLanguage()
    {
        try { return File.ReadAllText(LanguagePath).Trim() == "en"; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    string T(string chinese, string translation) { return english ? translation : chinese; }

    internal void SetEnglish(bool enabled)
    {
        english = enabled;
        Text = T(ChineseGame + " · 金币倍率", EnglishGame + " · Gold Trainer");
        heading.Text = T("金币倍率", "Gold multiplier");
        language.Text = T("English", "简体中文");
        language.AccessibleName = T("切换到英文", "Switch to Simplified Chinese");
        number.AccessibleName = T("所选金币倍率", "Selected gold multiplier");
        minus.AccessibleName = T("倍率减 1", "Decrease multiplier by 1");
        plus.AccessibleName = T("倍率加 1", "Increase multiplier by 1");
        slider.AccessibleName = T("金币倍率滑块", "Gold multiplier slider");
        reset.Text = T("恢复 1×", "Reset to 1×");
        foreach (var button in new[] { language, minus, plus, action, reset })
            button.ActionLabel = T("按下", "Press");
        hints.SetToolTip(minus, minus.AccessibleName);
        hints.SetToolTip(plus, plus.AccessibleName);
        hints.SetToolTip(slider, T("点击、拖动或用方向键调整倍率。", "Click, drag, or use the arrow keys."));
        hints.SetToolTip(reset, T("恢复正常金币收入并保持连接。", "Restore normal gold income and stay connected."));
        RenderState();
    }

    void PlaceLabel(Label label, int x, int y, int w, int h, float size, Color color, bool bold)
    {
        label.Font = new Font(Font.FontFamily, size, bold ? FontStyle.Bold : FontStyle.Regular);
        label.ForeColor = color;
        label.SetBounds(x, y, w, h);
        Controls.Add(label);
    }

    void Setup(SoftButton button, string text, int x, int y, int w, int h, float size, bool primary, int tab)
    {
        button.Text = text;
        button.SetBounds(x, y, w, h);
        button.Font = new Font(Font.FontFamily, size);
        button.Primary = primary;
        button.TabIndex = tab;
        Controls.Add(button);
    }

    void UpdateRate()
    {
        number.Text = slider.Value + "×";
        minus.Enabled = slider.Value > 1;
        plus.Enabled = slider.Value < 10;
        reset.Enabled = slider.Value != 1;
        if (preview) RenderState();
        if (session == null || phase != Phase.Ready) return;
        try { session.View.Write(0, slider.Value); RenderState(); }
        catch (Exception ex) { Detach(Phase.Failed, ex); }
    }

    void SetPhase(Phase next, Exception error = null)
    {
        phase = next;
        lastError = error;
        RenderState();
    }

    void RenderState()
    {
        string title, message;
        Color color = Theme.Muted;
        string button = T("连接游戏", "Connect to game");
        switch (phase)
        {
            case Phase.Searching:
                title = T("正在等待游戏", "Waiting for game");
                message = T("请从 Steam 启动游戏。找到兼容版本后会继续连接。",
                    "Start the game from Steam. The trainer will connect when it finds a compatible build.");
                button = T("取消连接", "Cancel");
                color = Theme.Blue;
                break;
            case Phase.Attaching:
                title = T("正在连接金币功能", "Waiting for gameplay");
                message = attachTime.Elapsed.TotalSeconds >= 8
                    ? T("如果已经进入关卡，请回到游戏继续运行，或取消后重试。",
                        "If you are already in a level, resume the game or cancel and try again.")
                    : T("如果在菜单中，请进入关卡。如果游戏已暂停，请继续运行。",
                        "Enter a level from the menu, or resume gameplay if paused.");
                button = T("取消连接", "Cancel");
                color = Theme.Blue;
                break;
            case Phase.Ready:
                title = T("已连接", "Connected");
                message = T("后续击杀和提前开波奖励为 " + slider.Value + "×。",
                    "New kill and early-wave rewards are multiplied by " + slider.Value + "×.");
                button = T("断开连接", "Disconnect");
                color = Color.FromArgb(56, 150, 117);
                break;
            case Phase.Canceled:
                title = T("已取消", "Canceled");
                message = T("当前金币收入为 1×，可以重新连接。", "Gold income is 1×. You can reconnect.");
                break;
            case Phase.Detached:
                title = T("已断开", "Disconnected");
                message = T("后续金币收入已恢复 1×。", "New gold income returns to 1×.");
                break;
            case Phase.Exited:
                title = T("游戏已退出", "Game closed");
                message = T("再次启动游戏后可以重新连接。", "You can reconnect when the game is running again.");
                break;
            case Phase.Failed:
                title = T("连接失败", "Connection failed");
                var knownError = lastError as TrainerException;
                message = knownError != null ? knownError.ForLanguage(english)
                    : T("连接中断。请检查游戏状态后重试。", "Connection interrupted. Check the game and try again.");
                button = T("重新连接", "Try again");
                color = Color.FromArgb(174, 87, 71);
                break;
            case Phase.Closing:
                title = T("正在关闭", "Closing");
                message = T("正在结束本次连接。", "Finishing the current connection attempt.");
                break;
            case Phase.Preview:
                title = T("已连接", "Connected");
                message = T("后续击杀和提前开波奖励为 " + slider.Value + "×。",
                    "New kill and early-wave rewards are multiplied by " + slider.Value + "×.");
                button = T("断开连接", "Disconnect");
                color = Color.FromArgb(56, 150, 117);
                break;
            default:
                title = T("未连接", "Ready to connect");
                message = T("可先打开修改器，也可在游戏运行时连接。",
                    "Connect before starting the game or while it is running.");
                break;
        }

        if (stateTitle.Text != title) stateTitle.Text = title;
        if (stateDot.ForeColor != color) stateDot.ForeColor = color;
        if (detail.Text != message)
        {
            detail.Text = message;
            hints.SetToolTip(detail, message);
        }
        if (action.Text != button) action.Text = button;
        action.Enabled = preview || (!closeAfterConnect && (cancellation == null || !cancellation.IsCancellationRequested));
        if (preview) action.TabStop = false;
    }

    async void ConnectAsync()
    {
        if (cancellation != null || preview) return;
        cancellation = new CancellationTokenSource();
        SetPhase(Phase.Searching);
        try
        {
            var token = cancellation.Token;
            var ready = await Task.Run(() => connectionFactory(token));
            if (token.IsCancellationRequested)
            {
                ready.Dispose();
                token.ThrowIfCancellationRequested();
            }
            session = ready;
            attachTime.Restart();
            SetPhase(Phase.Attaching);
            RefreshSession();
        }
        catch (OperationCanceledException) { SetPhase(Phase.Canceled); }
        catch (Exception ex) { Detach(Phase.Failed, ex); }
        finally
        {
            cancellation.Dispose();
            cancellation = null;
            RenderState();
            if (closeAfterConnect) Close();
        }
    }

    void RefreshSession()
    {
        if (session == null) return;
        try
        {
            if (session.Game.HasExited) { Detach(Phase.Exited); return; }
            session.View.Write(8, Connector.GetTickCount64());
            int state = session.View.ReadInt32(4);
            if (state == 2 && phase != Phase.Ready)
            {
                session.View.Write(0, slider.Value);
                SetPhase(Phase.Ready);
            }
            else if (state == 1) RenderState();
            else if (state == 3)
            {
                var bytes = new byte[240];
                session.View.ReadArray(16, bytes, 0, bytes.Length);
                string diagnostic = Encoding.UTF8.GetString(bytes).TrimEnd('\0');
                Detach(Phase.Failed, new TrainerException(
                    "游戏中的金币功能启动失败。请退出游戏后重试。",
                    "The gold feature failed to start. Restart the game and try again.", diagnostic));
            }
        }
        catch (Exception ex) { Detach(Phase.Failed, ex); }
    }

    void Detach(Phase next, Exception error = null)
    {
        if (session != null) { session.Dispose(); session = null; }
        attachTime.Reset();
        slider.Value = 1;
        SetPhase(next, error);
    }

    void OnClosing(object sender, FormClosingEventArgs e)
    {
        if (cancellation != null)
        {
            e.Cancel = true;
            closeAfterConnect = true;
            cancellation.Cancel();
            SetPhase(Phase.Closing);
            return;
        }
        pulse.Stop();
        if (session != null) { session.Dispose(); session = null; }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            pulse.Dispose();
            hints.Dispose();
            if (session != null) { session.Dispose(); session = null; }
        }
        base.Dispose(disposing);
    }
}

internal sealed class TrainerException : IOException
{
    readonly string translation;
    readonly string diagnostic;

    internal TrainerException(string chinese, string english, string diagnostic = null) : base(chinese)
    {
        translation = english;
        this.diagnostic = diagnostic;
    }

    internal string ForLanguage(bool english)
    {
        return (english ? translation : Message) +
            (string.IsNullOrEmpty(diagnostic) ? "" : " (" + diagnostic + ")");
    }
}
