using System;
using System.Drawing;
using System.Windows.Forms;
using Unowhy_Tools_PE;

class LayoutTest
{
    [STAThread]
    static void Main()
    {
        foreach (var size in new[] { new Size(640,480), new Size(800,600), new Size(1024,768),
            new Size(1366,768), new Size(1920,1080), new Size(3440,1440), new Size(1080,1920), new Size(3840,2160) })
        foreach (int dpi in new[] { 96, 120, 144, 192, 288 })
        foreach (var form in new Form[] { new Main(), new Power() })
        using (form)
        {
            var area = new Rectangle(25, 30, size.Width, size.Height);
            DisplayLayout.Apply(form, area, dpi);
            if (!area.Contains(form.Bounds)) throw new Exception(form.Bounds.ToString());
            foreach (Control c in form.Controls)
            {
                if (!form.ClientRectangle.Contains(c.Bounds)) throw new Exception(c.Name + " outside " + size);
                foreach (Control other in form.Controls)
                    if (c != other && c.Bounds.IntersectsWith(other.Bounds))
                        throw new Exception(c.Name + " overlaps " + other.Name + " at " + size);
            }
        }
        Console.WriteLine("80 layouts passed");
    }
}
