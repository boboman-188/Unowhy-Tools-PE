using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Unowhy_Tools_PE
{
    internal sealed class DisplayLayout
    {
        private readonly Form form;
        private readonly Size design;
        private readonly Rectangle[] bounds;
        private readonly Font[] fonts;
        private readonly Image[] icons;
        private readonly string title;
        private static int zoom;
        private double appliedScale;
        private List<IDisposable> scaled = new List<IDisposable>();

        internal DisplayLayout(Form window)
        {
            form = window;
            design = form.ClientSize;
            title = form.Text;
            var controls = form.Controls.Cast<Control>().ToArray();
            bounds = controls.Select(c => c.Bounds).ToArray();
            fonts = controls.Select(c => c.Font).ToArray();
            icons = controls.Select(c => c is Button ? ((Button)c).Image : null).ToArray();
        }

        public static void Fit(object sender, EventArgs args)
        {
            var form = (Form)sender;
            var layout = new DisplayLayout(form);
            form.KeyPreview = true;
            form.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F6) zoom = Math.Max(-4, zoom - 1);
                else if (e.KeyCode == Keys.F7) zoom = Math.Min(8, zoom + 1);
                else if (e.KeyCode == Keys.F8) zoom = 0;
                else return;
                e.SuppressKeyPress = true;
                layout.Refresh();
            };
            form.VisibleChanged += (s, e) => { if (form.Visible) layout.Refresh(); };
            form.Disposed += (s, e) => { foreach (var resource in layout.scaled) resource.Dispose(); };
            layout.Refresh();
        }

        private void Refresh()
        {
            using (var graphics = form.CreateGraphics())
                Apply(Screen.FromControl(form).WorkingArea, graphics.DpiX, zoom);
            form.Text = title + "   F6 -   F7 +   F8 Auto";
        }

        internal void Apply(Rectangle area, float dpi, int steps)
        {
            var frame = form.Size - form.ClientSize;
            double fit = Math.Min((area.Width - frame.Width - 16) / (double)design.Width,
                                  (area.Height - frame.Height - 16) / (double)design.Height);
            double reference = Math.Min(area.Width / 1440.0, area.Height / 960.0);
            double preferred = Math.Max(0.85, Math.Min(reference, Math.Max(dpi / 96.0, Math.Sqrt(reference))));
            double scale = Math.Min(fit, Math.Max(0.75, preferred * Math.Pow(1.12, steps)));
            Func<int, int> px = value => Math.Max(1, (int)Math.Round(value * scale));

            if (scale == appliedScale) return;
            appliedScale = scale;
            form.SuspendLayout();
            var previous = scaled;
            scaled = new List<IDisposable>();
            form.ClientSize = new Size(px(design.Width), px(design.Height));
            for (int i = 0; i < form.Controls.Count; i++)
            {
                Control c = form.Controls[i];
                var icon = icons[i];
                if (icon != null)
                    scaled.Add(((Button)c).Image = new Bitmap(icon, px(icon.Width), px(icon.Height)));
                var rect = bounds[i];
                c.Bounds = Rectangle.FromLTRB(px(rect.Left), px(rect.Top), px(rect.Right), px(rect.Bottom));
                if (c is Button || c is Label)
                    scaled.Add(c.Font = new Font(fonts[i].FontFamily, (float)(fonts[i].SizeInPoints * scale * 96 / 72),
                                      fonts[i].Style, GraphicsUnit.Pixel));
            }
            form.ResumeLayout(true);
            foreach (var resource in previous) resource.Dispose();
            form.Location = new Point(area.Left + (area.Width - form.Width) / 2,
                                      area.Top + (area.Height - form.Height) / 2);
        }
    }
}
