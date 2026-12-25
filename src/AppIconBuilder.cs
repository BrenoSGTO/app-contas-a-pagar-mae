using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ContasAPagar
{
    // =========================================================================
    // ICON GENERATOR (Generates crisp icon dynamically for Windows Forms & Shortcuts)
    // =========================================================================
    public static class AppIconBuilder
    {
        private static Icon appIcon;

        /// <summary>Ícone único, compartilhado por todas as janelas.</summary>
        public static Icon CreateAppIcon()
        {
            if (appIcon != null) return appIcon;
            using (Bitmap bmp = CreateIconBitmap(64))
            {
                return appIcon = Icon.FromHandle(bmp.GetHicon());
            }
        }

        public static Bitmap CreateIconBitmap(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                float s = size / 64f;

                // Deep Slate rounded rect background
                using (GraphicsPath path = RoundedRect(new Rectangle((int)(3 * s), (int)(3 * s), (int)(size - 6 * s), (int)(size - 6 * s)), Math.Max(2, (int)(8 * s))))
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    new Rectangle(0, 0, size, size),
                    Color.FromArgb(15, 23, 42),
                    Color.FromArgb(30, 41, 59),
                    45f))
                {
                    g.FillPath(bgBrush, path);
                }

                // Emerald top bar
                using (GraphicsPath barPath = RoundedRect(new Rectangle((int)(4 * s), (int)(4 * s), (int)(size - 8 * s), Math.Max(4, (int)(14 * s))), Math.Max(2, (int)(4 * s))))
                using (LinearGradientBrush accentBrush = new LinearGradientBrush(
                    new Rectangle(0, 0, size, Math.Max(4, (int)(16 * s))),
                    Color.FromArgb(16, 185, 129),
                    Color.FromArgb(5, 150, 105),
                    0f))
                {
                    g.FillPath(accentBrush, barPath);
                }

                // Grid subtle lines
                using (SolidBrush gridBrush = new SolidBrush(Color.FromArgb(71, 85, 105)))
                {
                    g.FillRectangle(gridBrush, 12f * s, 26f * s, 16f * s, Math.Max(2f, 3.5f * s));
                    g.FillRectangle(gridBrush, 12f * s, 34f * s, 13f * s, Math.Max(2f, 3.5f * s));
                    g.FillRectangle(gridBrush, 12f * s, 42f * s, 11f * s, Math.Max(2f, 3.5f * s));
                }

                // Emerald check badge
                using (SolidBrush badgeBrush = new SolidBrush(Color.FromArgb(16, 185, 129)))
                {
                    g.FillEllipse(badgeBrush, 28f * s, 26f * s, 26f * s, 26f * s);
                }

                using (Pen pen = new Pen(Color.White, Math.Max(2f, 3.8f * s)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    PointF[] pts = new PointF[]
                    {
                        new PointF(34f * s, 39f * s),
                        new PointF(39f * s, 44f * s),
                        new PointF(48f * s, 34f * s)
                    };
                    g.DrawLines(pen, pts);
                }
            }
            return bmp;
        }

        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            Size size = new Size(diameter, diameter);
            Rectangle arc = new Rectangle(bounds.Location, size);
            GraphicsPath path = new GraphicsPath();

            if (radius == 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
