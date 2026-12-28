using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Unowhy_Tools_PE
{
    internal static class WinPeDisplay
    {
        // DEVMODEW has fixed offsets on both x86 and x64.
        [StructLayout(LayoutKind.Explicit, Size = 220)]
        internal struct Mode
        {
            [FieldOffset(68)] public ushort Size;
            [FieldOffset(84)] public int Orientation;
            [FieldOffset(168)] public int Bits;
            [FieldOffset(172)] public int Width;
            [FieldOffset(176)] public int Height;
            [FieldOffset(180)] public int Flags;
            [FieldOffset(184)] public int Hz;
            public Size Pixels { get { return new Size(Width, Height); } }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettings(string name, int index, ref Mode mode);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int ChangeDisplaySettings(ref Mode mode, int flags);

        // Only the adapter and target IDs are needed from DISPLAYCONFIG_PATH_INFO.
        [StructLayout(LayoutKind.Explicit, Size = 72)]
        private struct PathInfo
        {
            [FieldOffset(20)] public long Adapter;
            [FieldOffset(28)] public uint Target;
        }

        [StructLayout(LayoutKind.Explicit, Size = 80)]
        private struct PreferredMode
        {
            [FieldOffset(0)] public uint Type;
            [FieldOffset(4)] public uint Size;
            [FieldOffset(8)] public long Adapter;
            [FieldOffset(16)] public uint Target;
            [FieldOffset(20)] public int Width;
            [FieldOffset(24)] public int Height;
        }

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(uint flags, ref uint paths, out PathInfo path,
            ref uint count, [Out] byte[] modes, IntPtr topology);
        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(ref PreferredMode info);

        internal static Size ReadEdid(byte[] data)
        {
            if (data == null || data.Length < 128 || BitConverter.ToUInt64(data, 0) != 0x00ffffffffffff00UL ||
                data[18] != 1 || (data[24] & 2) == 0 || BitConverter.ToUInt16(data, 54) == 0 ||
                (data[71] & 128) != 0 || data.Take(128).Sum(b => (int)b) % 256 != 0) return Size.Empty;
            return new Size(data[56] + ((data[58] & 240) << 4), data[59] + ((data[61] & 240) << 4));
        }

        private static Size Preferred()
        {
            // One active path, up to three DISPLAYCONFIG_MODE_INFO records.
            uint paths = 1, count = 3;
            PathInfo path;
            if (QueryDisplayConfig(2, ref paths, out path, ref count, new byte[64 * 3], IntPtr.Zero) == 0 && paths == 1)
            {
                var info = new PreferredMode { Type = 3, Size = 80, Adapter = path.Adapter, Target = path.Target };
                if (DisplayConfigGetDeviceInfo(ref info) == 0 && info.Width > 0 && info.Height > 0)
                    return new Size(info.Width, info.Height);
            }

            // Basic PE display drivers may expose EDID without supporting DisplayConfig.
            const string root = @"SYSTEM\CurrentControlSet\Enum\DISPLAY";
            using (var monitors = Registry.LocalMachine.OpenSubKey(root))
            {
                if (monitors == null) return Size.Empty;
                Size found = Size.Empty;
                foreach (string model in monitors.GetSubKeyNames())
                using (var instances = monitors.OpenSubKey(model))
                {
                    if (instances == null) continue;
                    foreach (string instance in instances.GetSubKeyNames())
                    using (var key = instances.OpenSubKey(instance + @"\Device Parameters"))
                    {
                        if (key == null) continue;
                        Size size = ReadEdid(key.GetValue("EDID") as byte[]);
                        if (size.IsEmpty) continue;
                        if (!found.IsEmpty && found != size) return Size.Empty;
                        found = size;
                    }
                }
                return found;
            }
        }

        internal static IEnumerable<Mode> Ranked(Mode current, Size preferred, IEnumerable<Mode> modes)
        {
            if (current.Orientation == 1 || current.Orientation == 3)
                preferred = new Size(preferred.Height, preferred.Width);
            bool known = preferred.Width > 0 && preferred.Height > 0;
            if (current.Pixels == preferred) yield break;
            double aspect = known ? (double)preferred.Width / preferred.Height : 0;
            var choices = modes.Where(m => m.Bits == 32 && (m.Flags & 2) == 0 &&
                m.Orientation == current.Orientation && m.Width > 0 && m.Height > 0 &&
                m.Pixels != current.Pixels && (m.Pixels == preferred ||
                (m.Width >= current.Width && m.Height >= current.Height &&
                (!known || (m.Width <= preferred.Width && m.Height <= preferred.Height)))));
            foreach (var m in choices.OrderByDescending(c => c.Pixels == preferred)
                .ThenBy(c => known && Math.Abs((double)c.Width / c.Height / aspect - 1) > 0.02)
                .ThenByDescending(c => (long)c.Width * c.Height)
                .ThenBy(c => Math.Abs(c.Hz - (current.Hz > 1 ? current.Hz : 60))))
                yield return m;
        }

        private static Mode Select(Mode current)
        {
            var modes = new List<Mode>();
            var mode = new Mode { Size = 220 };
            for (int i = 0; EnumDisplaySettings(null, i, ref mode); i++) modes.Add(mode);
            foreach (var candidate in Ranked(current, Preferred(), modes))
            {
                mode = candidate;
                if (ChangeDisplaySettings(ref mode, 2) != 0) continue; // CDS_TEST
                if (ChangeDisplaySettings(ref mode, 0) != 0) continue;
                var actual = new Mode { Size = 220 };
                if (EnumDisplaySettings(null, -1, ref actual) && actual.Pixels == mode.Pixels) return actual;
                ChangeDisplaySettings(ref current, 0);
                break;
            }
            return current;
        }

        internal static void Configure()
        {
            using (var pe = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\MiniNT"))
                if (pe == null) return;
            var current = new Mode { Size = 220 };
            if (!EnumDisplaySettings(null, -1, ref current)) return;
            if (Screen.AllScreens.Length == 1 && (Control.ModifierKeys & Keys.Shift) == 0)
            {
                try { current = Select(current); }
                catch (EntryPointNotFoundException) { }
                catch (UnauthorizedAccessException) { }
                catch (System.IO.IOException) { }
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
    }
}
