using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AutoTyper
{
    // The icon at the bottom right of the screen, and the "start with Windows" switch.
    internal static class Tray
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunName = "AutoTyper";

        public static NotifyIcon Create(Icon icon, Action open)
        {
            var startup = new ToolStripMenuItem("开机启动");
            startup.Click += delegate { StartsWithWindows = !startup.Checked; };

            var menu = new ContextMenuStrip();
            menu.Items.Add("打开", null, delegate { open(); });
            menu.Items.Add(startup);
            menu.Items.Add("退出", null, delegate { Application.Exit(); });
            menu.Opening += delegate { startup.Checked = StartsWithWindows; };

            var tray = new NotifyIcon
            {
                Icon = new Icon(icon, SystemInformation.SmallIconSize),
                Text = "自动输入",
                ContextMenuStrip = menu,
                Visible = true
            };
            tray.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) open();
            };
            return tray;
        }

        private static bool StartsWithWindows
        {
            get
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    return key.GetValue(RunName) != null;
                }
            }
            set
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) key.SetValue(RunName, "\"" + Application.ExecutablePath + "\" --tray");
                    else key.DeleteValue(RunName, false);
                }
            }
        }
    }
}
