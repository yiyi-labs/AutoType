using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AutoTyper
{
    internal sealed class MainForm : Form
    {
        private const string Idle = "输 入";
        private const int StartKey = 1, StopKey = 2;

        private readonly RichTextBox input = new UnicodeTextBox();
        private readonly FlatButton pin = new FlatButton();
        private readonly FlatButton go = new FlatButton();
        private readonly NotifyIcon tray;
        private CancellationTokenSource running;
        private bool hidden, trayHintShown;

        public MainForm(bool startInTray)
        {
            SuspendLayout();
            Text = "自动输入";
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
            {
                Icon = new Icon(stream);
            }
            Font = new Font("Microsoft YaHei UI", 10F);
            BackColor = Theme.Back;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(400, 440);
            MinimumSize = new Size(300, 300);
            StartPosition = FormStartPosition.CenterScreen;

            pin.SetBounds(352, 10, 32, 32);
            pin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            pin.Font = new Font("Segoe MDL2 Assets", 11F);
            pin.Click += delegate { TopMost = !TopMost; PaintPin(); };
            PaintPin();

            var card = new Card();
            card.SetBounds(16, 52, 368, 310);
            card.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            BuildInput(card);

            go.SetBounds(16, 376, 368, 48);
            go.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            go.Font = new Font(Font.FontFamily, 12F, FontStyle.Bold);
            go.Fill = Theme.Accent;
            go.HoverFill = Theme.AccentDark;
            go.ForeColor = Color.White;
            go.Text = Idle;
            go.Click += delegate
            {
                if (running != null) running.Cancel();
                else Start();
            };

            var tips = new ToolTip();
            tips.SetToolTip(pin, "置顶");
            tips.SetToolTip(go, "F8 开始 · F9 停止");

            Controls.AddRange(new Control[] { pin, card, go });
            ResumeLayout(false);
            PerformLayout();

            tray = Tray.Create(Icon, ShowFromTray);
            hidden = startInTray;
            if (hidden) CreateHandle();     // the hotkeys need a window even while it is not shown
        }

        public void ShowFromTray()
        {
            hidden = false;
            Show();
            WindowState = FormWindowState.Normal;
            Win32.SetForegroundWindow(Handle);
        }

        protected override void SetVisibleCore(bool value)
        {
            base.SetVisibleCore(value && !hidden);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win32.RegisterHotKey(Handle, StartKey, Win32.MOD_NOREPEAT, Keys.F8);
            Win32.RegisterHotKey(Handle, StopKey, Win32.MOD_NOREPEAT, Keys.F9);
            int caption = ColorTranslator.ToWin32(Theme.Back);
            Win32.DwmSetWindowAttribute(Handle, 35, ref caption, 4);    // title bar colour, Windows 11
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Win32.WM_HOTKEY)
            {
                if (m.WParam.ToInt32() == StartKey) Start();
                else if (running != null) running.Cancel();
            }
            base.WndProc(ref m);
        }

        // The close button only hides the window; "退出" in the tray menu really quits.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                if (!trayHintShown) tray.ShowBalloonTip(2000, Text, "仍在右下角运行", ToolTipIcon.None);
                trayHintShown = true;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tray.Dispose();
            base.Dispose(disposing);
        }

        private void BuildInput(Card card)
        {
            input.Dock = DockStyle.Fill;
            input.BorderStyle = BorderStyle.None;
            input.BackColor = Color.White;
            input.ForeColor = Theme.Ink;
            input.Font = new Font("Consolas", 12F);
            // Display only: Latin text and code stay in Consolas, Chinese and emoji get a matching font.
            input.LanguageOption = RichTextBoxLanguageOptions.AutoFont | RichTextBoxLanguageOptions.DualFont
                | RichTextBoxLanguageOptions.UIFonts;
            input.ScrollBars = RichTextBoxScrollBars.Vertical;
            input.AcceptsTab = true;
            input.DetectUrls = false;

            var hint = new Label { Text = "粘贴内容", AutoSize = true, ForeColor = Theme.Muted, Cursor = Cursors.IBeam };
            hint.Click += delegate { input.Focus(); };
            input.TextChanged += delegate { hint.Visible = input.TextLength == 0; };
            input.Controls.Add(hint);

            // Paste as plain text only.
            input.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if ((e.Control && e.KeyCode == Keys.V) || (e.Shift && e.KeyCode == Keys.Insert))
                {
                    PasteText();
                    e.SuppressKeyPress = true;
                }
            };
            var menu = new ContextMenuStrip();
            menu.Items.Add("粘贴", null, delegate { PasteText(); });
            menu.Items.Add("全选", null, delegate { input.SelectAll(); });
            // Replacing the selection keeps the zoom level; Clear() would reset it.
            menu.Items.Add("清空", null, delegate { input.SelectAll(); input.SelectedText = ""; });
            input.ContextMenuStrip = menu;

            card.Controls.Add(input);
        }

        private void PasteText()
        {
            if (Clipboard.ContainsText()) input.SelectedText = Clipboard.GetText().Replace("\r\n", "\n");
        }

        private void PaintPin()
        {
            pin.Text = TopMost ? "" : "";
            pin.Fill = TopMost ? Theme.Accent : Theme.Back;
            pin.HoverFill = TopMost ? Theme.AccentDark : Theme.Line;
            pin.ForeColor = TopMost ? Color.White : Theme.Muted;
            pin.Invalidate();
        }

        private async void Start()
        {
            if (running != null) return;
            if (input.TextLength == 0)
            {
                Flash("先粘贴内容");
                return;
            }

            string text = Typer.Prepare(input.Text);
            var cancel = running = new CancellationTokenSource();

            // With our own window in front the caret is not placed yet: wait for a click somewhere else.
            while (!cancel.IsCancellationRequested && Win32.GetForegroundWindow() == Handle)
            {
                go.Text = "点击输入位置";
                await Task.Delay(100);
            }
            await Task.Delay(200);      // let the click finish

            IntPtr target = Win32.GetForegroundWindow();
            var percent = new Progress<int>(ShowProgress);
            ShowProgress(0);
            await Task.Run(() => Typer.Run(text, target, cancel.Token, percent));

            running = null;
            go.Progress = 0;
            Flash(cancel.IsCancellationRequested ? "已停止" : "完成");
        }

        private void ShowProgress(int percent)
        {
            go.Progress = percent;
            go.Text = "停止  " + percent + "%";
        }

        // Shows a short message on the button, then goes back to normal.
        private async void Flash(string message)
        {
            go.Text = message;
            await Task.Delay(1500);
            if (running == null) go.Text = Idle;
        }
    }
}
