using System;
using System.Drawing;
using System.Linq;
using Mode = Unowhy_Tools_PE.WinPeDisplay.Mode;
using System.Windows.Forms;
using Unowhy_Tools_PE;

class LayoutTest
{
    [STAThread]
    static void Main(string[] args)
    {
        foreach (var size in new[] { new Size(640,480), new Size(800,600), new Size(1024,768),
            new Size(1366,768), new Size(1920,1080), new Size(1920,1200), new Size(3440,1440), new Size(1080,1920), new Size(3840,2160) })
        foreach (int dpi in new[] { 96, 120, 144, 192, 288 })
        foreach (var form in new Form[] { new Main(), new Power() })
        using (form)
        {
            var area = new Rectangle(25, 30, size.Width, size.Height);
            var layout = new DisplayLayout(form);
            layout.Apply(area, dpi, 0);
            var original = form.Bounds;
            if (size.Height == 1080 && form is Main && form.ClientSize.Height > 490)
                throw new Exception("Oversized at 1080p");
            foreach (int steps in new[] { -4, 8, 0 })
            {
                layout.Apply(area, dpi, steps);
                if (!area.Contains(form.Bounds)) throw new Exception(form.Bounds.ToString());
                foreach (Control c in form.Controls)
                {
                    if (!form.ClientRectangle.Contains(c.Bounds)) throw new Exception(c.Name + " outside " + size);
                    foreach (Control other in form.Controls)
                        if (c != other && c.Bounds.IntersectsWith(other.Bounds))
                            throw new Exception(c.Name + " overlaps " + other.Name + " at " + size);
                }
            }
            if (form.Bounds != original) throw new Exception("Zoom drift");
        }
        var low = new Mode { Width = 1024, Height = 768, Bits = 32, Hz = 60 };
        var hd = new Mode { Width = 1920, Height = 1080, Bits = 32, Hz = 60 };
        var panel = new Mode { Width = 1920, Height = 1200, Bits = 32, Hz = 60 };
        var uhd = new Mode { Width = 3840, Height = 2160, Bits = 32, Hz = 60 };
        var wide = new Mode { Width = 2560, Height = 1080, Bits = 32, Hz = 60 };
        var invalid = uhd;
        invalid.Flags = 2;
        var portrait = low;
        portrait.Orientation = 1;
        var rotated = new Mode { Width = 1200, Height = 1920, Orientation = 1, Bits = 32 };
        var all = new[] { low, wide, hd, uhd, panel };
        if (WinPeDisplay.Ranked(hd, panel.Pixels, all).First().Pixels != panel.Pixels ||
            WinPeDisplay.Ranked(low, uhd.Pixels, new[] { wide, hd, invalid }).First().Pixels != hd.Pixels ||
            WinPeDisplay.Ranked(hd, Size.Empty, all).First().Pixels != uhd.Pixels ||
            WinPeDisplay.Ranked(panel, panel.Pixels, all).Any() ||
            WinPeDisplay.Ranked(low, Size.Empty, new[] { low, invalid }).Any() ||
            WinPeDisplay.Ranked(portrait, panel.Pixels, new[] { hd, rotated }).First().Pixels != rotated.Pixels)
            throw new Exception("Mode ranking");
        var edid = new byte[128];
        for (int i = 1; i <= 6; i++) edid[i] = 255;
        edid[18] = 1; edid[24] = 2; edid[54] = 1;
        edid[56] = 128; edid[58] = 112; edid[59] = 176; edid[61] = 64;
        edid[127] = unchecked((byte)-edid.Sum(b => (int)b));
        if (WinPeDisplay.ReadEdid(edid) != panel.Pixels) throw new Exception("EDID preferred mode");
        edid[54]++;
        if (!WinPeDisplay.ReadEdid(edid).IsEmpty || !WinPeDisplay.ReadEdid(new byte[64]).IsEmpty)
            throw new Exception("Invalid EDID");
        if (args.Length != 0)
            Console.WriteLine("Panel EDID: " + WinPeDisplay.ReadEdid(System.IO.File.ReadAllBytes(args[0])));
        Console.WriteLine("270 layouts, display ranking and EDID checks passed");
    }
}
