using System;
using System.Threading;
using System.Windows.Forms;

namespace AutoTyper
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool first;
            using (new Mutex(true, "AutoTyper.SingleInstance", out first))
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "AutoTyper.Show"))
            {
                if (!first)
                {
                    // Already running, probably in the tray: bring that window up instead.
                    Win32.AllowSetForegroundWindow(-1);
                    show.Set();
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var form = new MainForm(Array.IndexOf(args, "--tray") >= 0))
                {
                    ThreadPool.RegisterWaitForSingleObject(show,
                        delegate { form.BeginInvoke((Action)form.ShowFromTray); }, null, -1, false);
                    Application.Run(form);
                }
            }
        }
    }
}
