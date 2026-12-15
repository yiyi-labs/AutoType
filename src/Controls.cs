using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoTyper
{
    internal static class Theme
    {
        public static readonly Color Back = Color.FromArgb(244, 245, 249);
        public static readonly Color Line = Color.FromArgb(226, 229, 238);
        public static readonly Color Ink = Color.FromArgb(31, 36, 48);
        public static readonly Color Muted = Color.FromArgb(140, 146, 165);
        public static readonly Color Accent = Color.FromArgb(82, 96, 232);
        public static readonly Color AccentDark = Color.FromArgb(66, 78, 204);

        public static GraphicsPath Rounded(Rectangle area, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(area.Left, area.Top, d, d, 180, 90);
            path.AddArc(area.Right - d, area.Top, d, d, 270, 90);
            path.AddArc(area.Right - d, area.Bottom - d, d, d, 0, 90);
            path.AddArc(area.Left, area.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // A rounded button that never takes focus, so the caret in the other program stays where it is.
    internal sealed class FlatButton : Control
    {
        private bool hover;
        public Color Fill, HoverFill;
        public int Progress;    // 0..100, drawn as a darker bar

        public FlatButton()
        {
            SetStyle(ControlStyles.Selectable, false);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        // The window stops taking focus while the mouse is on a button, so a click leaves the caret alone.
        protected override void OnMouseEnter(EventArgs e) { SetHover(true); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { SetHover(false); base.OnMouseLeave(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        private void SetHover(bool on)
        {
            hover = on;
            Win32.SetNoActivate(FindForm().Handle, on);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent.BackColor);
            using (var path = Theme.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), Height / 4))
            {
                using (var brush = new SolidBrush(hover ? HoverFill : Fill)) g.FillPath(brush, path);
                if (Progress > 0)
                {
                    g.SetClip(path);
                    using (var brush = new SolidBrush(Color.FromArgb(70, Color.Black)))
                    {
                        g.FillRectangle(brush, 0, 0, Width * Progress / 100, Height);
                    }
                    g.ResetClip();
                }
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    // .NET's default rich text control drops emoji; the newer one in msftedit.dll shows them.
    internal sealed class UnicodeTextBox : RichTextBox
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibrary(string name);

        // Ctrl + wheel zooms the text; a touchpad pinch arrives as the same message.
        protected override void WndProc(ref Message m)
        {
            const int WM_MOUSEWHEEL = 0x020A, MK_CONTROL = 0x0008;
            if (m.Msg == WM_MOUSEWHEEL && (m.WParam.ToInt64() & MK_CONTROL) != 0)
            {
                // Proportional to the distance, so that the small steps of a touchpad stay smooth.
                double notches = (short)(m.WParam.ToInt64() >> 16) / 120.0;
                ZoomFactor = (float)Math.Max(0.6, Math.Min(4, ZoomFactor * Math.Pow(1.1, notches)));
                return;
            }
            base.WndProc(ref m);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                LoadLibrary("msftedit.dll");
                CreateParams parameters = base.CreateParams;
                parameters.ClassName = "RICHEDIT50W";
                return parameters;
            }
        }
    }

    // The white rounded box around the text area.
    internal sealed class Card : Panel
    {
        public Card()
        {
            Padding = new Padding(14, 14, 8, 14);
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Theme.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 12))
            using (var pen = new Pen(Theme.Line))
            {
                e.Graphics.FillPath(Brushes.White, path);
                e.Graphics.DrawPath(pen, path);
            }
        }
    }
}
