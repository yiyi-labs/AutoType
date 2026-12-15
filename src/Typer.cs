using System;
using System.Threading;
using System.Windows.Forms;

namespace AutoTyper
{
    // Types text so that it arrives unchanged, even in editors that indent and close brackets by themselves.
    internal static class Typer
    {
        private const string Paired = "()[]{}\"'`";

        public static string Prepare(string text)
        {
            return text.Replace("\r\n", "\n").Replace('\r', '\n')
                .Replace("\t", "    ")      // the Tab key would move the focus in a web form
                .Replace(' ', ' ');
        }

        // Types at full speed into "target". While another window is in front it waits, then carries on.
        public static void Run(string text, IntPtr target, CancellationToken cancel, IProgress<int> percent)
        {
            bool lineHasText = false;
            int i = 0, shown = 0;
            while (i < text.Length && !cancel.IsCancellationRequested && Win32.IsWindow(target))
            {
                if (Win32.GetForegroundWindow() != target)
                {
                    Thread.Sleep(100);
                    continue;
                }

                char c = text[i];
                int length = char.IsSurrogatePair(text, i) ? 2 : 1;

                if (c == '\n') NewLine(lineHasText);
                else if (Paired.IndexOf(c) >= 0) TypePaired(c);
                else Win32.Type(text.Substring(i, length));

                lineHasText = c != '\n' && (lineHasText || !char.IsWhiteSpace(c));
                i += length;
                if (i * 100 / text.Length != shown) percent.Report(shown = i * 100 / text.Length);
            }

            // After a line break the helper "x" stays selected until a character replaces it.
            if (i > 0 && text[i - 1] == '\n' && Win32.GetForegroundWindow() == target) Win32.Press(Keys.Back);
        }

        private static void NewLine(bool lineHasText)
        {
            // An open autocomplete popup would swallow Enter: a space closes it, Backspace removes the space.
            if (lineHasText)
            {
                Win32.Type(" ");
                Win32.Press(Keys.Back);
            }
            Win32.Press(Keys.Enter);

            // Select the indentation the editor added, so that the next character replaces it. The "x"
            // makes sure something is selected. Home goes twice: editors often stop at the first non-blank.
            Win32.Type("x");
            Win32.ShiftPress(Keys.Home);
            Win32.ShiftPress(Keys.Home);
        }

        // Editors auto-close or re-indent on brackets and quotes, but not when letters surround them.
        // So type the character between two "x" and then remove those.
        private static void TypePaired(char c)
        {
            Win32.Type("xx");
            Win32.Press(Keys.Left);
            Win32.Type(c.ToString());
            Win32.Press(Keys.Right);
            Win32.Press(Keys.Back);
            Win32.Press(Keys.Left);
            Win32.Press(Keys.Back);
            Win32.Press(Keys.Right);
        }
    }
}
