using System;
using System.Drawing;
using System.Windows.Forms;

namespace Unowhy_Tools_PE
{
    internal static class DisplayLayout
    {
        public static void Fit(object sender, EventArgs args)
        {
            var form = (Form)sender;
            using (var graphics = form.CreateGraphics())
                Apply(form, Screen.FromControl(form).WorkingArea, graphics.DpiX);
        }

        internal static void Apply(Form form, Rectangle area, float dpi)
        {
            var frame = form.Size - form.ClientSize;
            // PE often reports 96 DPI even on a high-resolution panel.
            double preferred = Math.Max(dpi / 96.0, Math.Min(area.Width / 1366.0, area.Height / 768.0));
            double fit = Math.Min((area.Width - frame.Width - 16) / (double)form.ClientSize.Width,
                                  (area.Height - frame.Height - 16) / (double)form.ClientSize.Height);
            double scale = Math.Min(preferred, fit);
            Func<int, int> px = value => (int)Math.Round(value * scale);

            form.SuspendLayout();
            form.ClientSize = new Size(px(form.ClientSize.Width), px(form.ClientSize.Height));
            foreach (Control control in form.Controls)
            {
                var button = control as Button;
                if (button != null && button.Image != null && scale != 1)
                {
                    var icon = new Bitmap(button.Image, px(button.Image.Width), px(button.Image.Height));
                    button.Image = icon;
                    button.Disposed += delegate { icon.Dispose(); };
                }
                var rect = control.Bounds;
                control.Bounds = Rectangle.FromLTRB(px(rect.Left), px(rect.Top), px(rect.Right), px(rect.Bottom));
                if (control is Button || control is Label)
                {
                    var font = control.Font;
                    control.Font = new Font(font.FontFamily, (float)(font.SizeInPoints * scale * 96 / 72),
                                            font.Style, GraphicsUnit.Pixel);
                }
            }
            form.ResumeLayout(true);
            form.Location = new Point(area.Left + (area.Width - form.Width) / 2,
                                      area.Top + (area.Height - form.Height) / 2);
        }
    }
}
