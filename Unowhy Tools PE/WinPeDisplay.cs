using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Unowhy_Tools_PE
{
    internal static class WinPeDisplay
    {
        // DEVMODEW has fixed offsets on both x86 and x64.
        [StructLayout(LayoutKind.Explicit, Size = 220)]
        private struct Mode
        {
            [FieldOffset(68)] public ushort Size;
            [FieldOffset(84)] public int Orientation;
            [FieldOffset(168)] public int Bits;
            [FieldOffset(172)] public int Width;
            [FieldOffset(176)] public int Height;
            [FieldOffset(180)] public int Flags;
            [FieldOffset(184)] public int Hz;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettings(string name, int index, ref Mode mode);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int ChangeDisplaySettings(ref Mode mode, int flags);

        internal static bool Better(Size current, Size best, Size candidate)
        {
            return candidate.Width >= current.Width && candidate.Height >= current.Height &&
                candidate.Width * candidate.Height > best.Width * best.Height && candidate.Width <= 1920 && candidate.Height <= 1200;
        }

        internal static void Configure()
        {
            using (var pe = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\MiniNT"))
                if (pe == null) return;

            var current = new Mode { Size = 220 };
            if (!EnumDisplaySettings(null, -1, ref current)) return;
            if (Screen.AllScreens.Length == 1 && (current.Height < 900 || current.Width < 1280))
            {
                var best = current;
                var mode = new Mode { Size = 220 };
                for (int i = 0; EnumDisplaySettings(null, i, ref mode); i++)
                {
                    if (mode.Bits != 32 || (mode.Flags & 2) != 0 || mode.Orientation != current.Orientation) continue;
                    if (Better(new Size(current.Width, current.Height), new Size(best.Width, best.Height),
                               new Size(mode.Width, mode.Height)) &&
                        ChangeDisplaySettings(ref mode, 2) == 0) best = mode; // CDS_TEST
                }
                if (best.Width != current.Width || best.Height != current.Height)
                {
                    bool keep = false;
                    if (ChangeDisplaySettings(ref best, 0) == 0)
                    {
                        try { keep = Confirm(best); }
                        finally { if (!keep) ChangeDisplaySettings(ref current, 0); }
                        if (keep) current = best;
                    }
                }
            }

            // MiniNT uses a temporary profile. Keep newly opened consoles readable.
            if (current.Height < 900)
            {
                try
                {
                    using (var console = Registry.CurrentUser.CreateSubKey("Console"))
                    {
                        console.SetValue("FontSize", (current.Height < 700 ? 12 : 14) << 16);
                        console.SetValue("WindowSize", (25 << 16) | 80);
                    }
                }
                catch (UnauthorizedAccessException) { return; }
                catch (System.IO.IOException) { return; }
            }
        }

        private static bool Confirm(Mode mode)
        {
            using (var dialog = new Form { Text = "WinPE display", ClientSize = new Size(340, 90),
                StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog })
            using (var timer = new Timer { Interval = 15000 })
            {
                var ok = new Button { Text = "Keep (Enter)", DialogResult = DialogResult.OK,
                    Bounds = new Rectangle(42, 48, 120, 30) };
                var cancel = new Button { Text = "Revert (Esc)", DialogResult = DialogResult.Cancel,
                    Bounds = new Rectangle(178, 48, 120, 30) };
                dialog.Controls.Add(new Label { Text = "Keep " + mode.Width + " × " + mode.Height +
                    "? Reverting in 15 seconds.", TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 42 });
                dialog.Controls.Add(ok);
                dialog.Controls.Add(cancel);
                dialog.AcceptButton = ok;
                dialog.CancelButton = cancel;
                timer.Tick += (s, e) => dialog.Close();
                timer.Start();
                return dialog.ShowDialog() == DialogResult.OK;
            }
        }
    }
}
