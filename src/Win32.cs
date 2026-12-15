using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace AutoTyper
{
    // Everything that talks to Windows directly.
    internal static class Win32
    {
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_NOREPEAT = 0x4000;
        private const uint EXTENDEDKEY = 1, KEYUP = 2, UNICODE = 4;
        private const int GWL_EXSTYLE = -20, WS_EX_NOACTIVATE = 0x08000000;
        private const int SwitchPauseMs = 15;
        private static bool lastWasCharacters;

        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int processId);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, Keys key);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr window, int index, int value);
        [DllImport("user32.dll")] private static extern uint MapVirtualKey(Keys key, uint mapType);
        [DllImport("user32.dll")] private static extern uint SendInput(uint count, Input[] inputs, int size);

        [StructLayout(LayoutKind.Sequential)]
        private struct Input
        {
            public uint Type;
            public InputData Data;
        }

        // The mouse member is unused; it is the largest one and gives Input its correct size.
        [StructLayout(LayoutKind.Explicit)]
        private struct InputData
        {
            [FieldOffset(0)] public MouseData Mouse;
            [FieldOffset(0)] public KeyData Key;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseData
        {
            public int X, Y;
            public uint Data, Flags, Time;
            public IntPtr Extra;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyData
        {
            public ushort VirtualKey, Scan;
            public uint Flags, Time;
            public IntPtr Extra;
        }

        // While on, clicking the window leaves the focus in the other program, like an on-screen keyboard.
        public static void SetNoActivate(IntPtr window, bool on)
        {
            int style = GetWindowLong(window, GWL_EXSTYLE);
            SetWindowLong(window, GWL_EXSTYLE, on ? style | WS_EX_NOACTIVATE : style & ~WS_EX_NOACTIVATE);
        }

        // Sends text as characters, bypassing the keyboard layout and the input method.
        public static void Type(string text)
        {
            var inputs = new Input[text.Length * 2];
            for (int i = 0; i < text.Length; i++)
            {
                inputs[i * 2] = Make(0, text[i], UNICODE);
                inputs[i * 2 + 1] = Make(0, text[i], UNICODE | KEYUP);
            }
            Send(true, inputs);
        }

        public static void Press(Keys key)
        {
            Send(false, Real(key, 0), Real(key, KEYUP));
        }

        public static void ShiftPress(Keys key)
        {
            Send(false, Real(Keys.ShiftKey, 0), Real(key, 0), Real(key, KEYUP), Real(Keys.ShiftKey, KEYUP));
        }

        private static Input Real(Keys key, uint flags)
        {
            if (key == Keys.Home || key == Keys.Left || key == Keys.Right) flags |= EXTENDEDKEY;
            return Make((ushort)key, (char)MapVirtualKey(key, 0), flags);
        }

        private static Input Make(ushort virtualKey, char scan, uint flags)
        {
            var input = new Input { Type = 1 };
            input.Data.Key = new KeyData { VirtualKey = virtualKey, Scan = scan, Flags = flags };
            return input;
        }

        // Browsers deliver characters and keys along separate routes, and at full speed one can overtake
        // the other. So pause briefly whenever the input changes from one kind to the other.
        private static void Send(bool characters, params Input[] inputs)
        {
            if (characters != lastWasCharacters) Thread.Sleep(SwitchPauseMs);
            lastWasCharacters = characters;
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(Input)));
        }
    }
}
