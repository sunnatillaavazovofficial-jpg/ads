using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace KlaviaturaAlmashtirish.Ui
{
    /// <summary>Colors, fonts and drawing helpers for the dark "TV" style interface.</summary>
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(18, 19, 23);
        public static readonly Color BackgroundBottom = Color.FromArgb(12, 13, 16);
        public static readonly Color DialogBackground = Color.FromArgb(24, 25, 30);
        public static readonly Color Surface = Color.FromArgb(36, 38, 45);
        public static readonly Color SurfaceHover = Color.FromArgb(50, 53, 62);
        public static readonly Color Accent = Color.FromArgb(58, 94, 247);
        public static readonly Color AccentHover = Color.FromArgb(84, 118, 255);
        public static readonly Color AccentPressed = Color.FromArgb(42, 74, 214);
        public static readonly Color AccentGlow = Color.FromArgb(46, 82, 255);
        public static readonly Color Orange = Color.FromArgb(247, 140, 74);
        public static readonly Color Text = Color.FromArgb(242, 244, 250);
        public static readonly Color TextMuted = Color.FromArgb(146, 151, 166);
        public static readonly Color TextDim = Color.FromArgb(104, 109, 124);
        public static readonly Color Danger = Color.FromArgb(255, 110, 110);
        public static readonly Color DangerFill = Color.FromArgb(214, 64, 72);
        public static readonly Color Success = Color.FromArgb(92, 214, 142);
        public static readonly Color Warning = Color.FromArgb(255, 186, 82);

        public static readonly Font HeaderBold = new Font("Segoe UI", 20f, FontStyle.Bold);
        public static readonly Font HeaderLight = new Font("Segoe UI Light", 20f);
        public static readonly Font PageTitle = new Font("Segoe UI Semibold", 15f);
        public static readonly Font Body = new Font("Segoe UI", 10.5f);
        public static readonly Font BodySmall = new Font("Segoe UI", 9.5f);
        public static readonly Font Small = new Font("Segoe UI", 8.5f);
        public static readonly Font CardTitle = new Font("Segoe UI Semibold", 10.5f);
        public static readonly Font CardSubtitle = new Font("Segoe UI", 9f);
        public static readonly Font Badge = new Font("Segoe UI Semibold", 8.5f);
        public static readonly Font Button = new Font("Segoe UI Semibold", 10f);
        public static readonly Font KeyName = new Font("Segoe UI Semibold", 17f);
        public static readonly Font Caption = new Font("Segoe UI Semibold", 8.5f);
        public static readonly Font Big = new Font("Segoe UI Light", 60f);
        public static readonly Font DialogTitle = new Font("Segoe UI Semibold", 12.5f);

        /// <summary>True when running on Mono (Linux preview), not on Windows' .NET Framework.</summary>
        public static readonly bool IsMono = Type.GetType("Mono.Runtime") != null;

        /// <summary>Screen DPI / 96. Set once at start-up.</summary>
        public static float Scale { get; set; } = 1f;

        public static int S(float value) => (int)Math.Round(value * Scale);

        public static float SF(float value) => value * Scale;

        public static Color WithAlpha(Color color, int alpha) => Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), color);

        /// <summary>Text size at the screen's DPI (works before any window exists).</summary>
        public static SizeF Measure(string text, Font font)
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                return g.MeasureString(text ?? string.Empty, font);
            }
        }

        public static SizeF Measure(string text, Font font, float width)
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                return g.MeasureString(text ?? string.Empty, font, (int)Math.Max(1, width));
            }
        }

        public static void Prepare(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            var d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d < 1f)
            {
                path.AddRectangle(r);
                return path;
            }

            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, RectangleF r, float radius, Color color)
        {
            using (var path = RoundedRect(r, radius))
            using (var brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
        }

        public static void StrokeRounded(Graphics g, RectangleF r, float radius, Color color, float width)
        {
            using (var path = RoundedRect(r, radius))
            using (var pen = new Pen(color, width))
            {
                g.DrawPath(pen, path);
            }
        }

        /// <summary>Soft radial light, like the blue haze in the background.</summary>
        public static void FillGlow(Graphics g, PointF center, float radiusX, float radiusY, Color color)
        {
            if (radiusX < 1 || radiusY < 1)
            {
                return;
            }

            using (var path = new GraphicsPath())
            {
                path.AddEllipse(center.X - radiusX, center.Y - radiusY, radiusX * 2, radiusY * 2);
                using (var brush = new PathGradientBrush(path))
                {
                    brush.CenterPoint = center;
                    brush.CenterColor = color;
                    brush.SurroundColors = new[] { Color.FromArgb(0, color) };
                    brush.Blend = new Blend
                    {
                        Positions = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f },
                        Factors = new[] { 0f, 0.12f, 0.38f, 0.72f, 1f },
                    };
                    g.FillPath(brush, path);
                }
            }
        }

        /// <summary>
        /// Card in the style of the design: dark translucent glass, or (when focused)
        /// a blue gradient that fades to dark at the bottom.
        /// </summary>
        public static void DrawCard(Graphics g, RectangleF r, float radius, bool focused, bool hover)
        {
            if (r.Width < 2 || r.Height < 2)
            {
                return;
            }

            using (var path = RoundedRect(r, radius))
            {
                if (focused)
                {
                    using (var brush = new LinearGradientBrush(
                        new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2),
                        Color.FromArgb(250, 52, 86, 232),
                        Color.FromArgb(245, 30, 32, 40),
                        LinearGradientMode.Vertical))
                    {
                        brush.Blend = new Blend
                        {
                            Positions = new[] { 0f, 0.45f, 1f },
                            Factors = new[] { 0f, 0.72f, 1f },
                        };
                        g.FillPath(brush, path);
                    }

                    var state = g.Save();
                    g.SetClip(path);
                    FillGlow(g, new PointF(r.X + r.Width * 0.15f, r.Y), r.Width * 0.9f, r.Height * 0.5f, Color.FromArgb(120, 110, 140, 255));
                    g.Restore(state);

                    using (var pen = new Pen(Color.FromArgb(110, 140, 165, 255), SF(1f)))
                    {
                        g.DrawPath(pen, path);
                    }
                }
                else
                {
                    using (var brush = new LinearGradientBrush(
                        new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2),
                        Color.FromArgb(hover ? 150 : 120, 64, 67, 80),
                        Color.FromArgb(hover ? 140 : 110, 40, 42, 51),
                        LinearGradientMode.Vertical))
                    {
                        g.FillPath(brush, path);
                    }

                    using (var pen = new Pen(Color.FromArgb(hover ? 60 : 26, 255, 255, 255), SF(1f)))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }
        }

        /// <summary>The small glowing bar under the focused card.</summary>
        public static void DrawFocusBar(Graphics g, RectangleF card)
        {
            var cx = card.X + card.Width / 2f;
            FillGlow(g, new PointF(cx, card.Bottom - SF(10)), SF(56), SF(30), Color.FromArgb(150, 90, 130, 255));
            FillRounded(g, new RectangleF(cx - SF(28), card.Bottom + SF(4), SF(56), SF(5)), SF(2.5f), Accent);
        }

        public static SizeF DrawBadge(Graphics g, string text, PointF topRight, Color fill)
        {
            var size = g.MeasureString(text, Badge);
            var r = new RectangleF(topRight.X - size.Width - SF(18), topRight.Y, size.Width + SF(18), SF(26));
            FillRounded(g, r, SF(7), fill);
            DrawText(g, text, Badge, Color.White, r, StringAlignment.Center, StringAlignment.Center);
            return r.Size;
        }

        public static void DrawText(
            Graphics g,
            string text,
            Font font,
            Color color,
            RectangleF rect,
            StringAlignment horizontal = StringAlignment.Near,
            StringAlignment vertical = StringAlignment.Near,
            bool wrap = false)
        {
            if (string.IsNullOrEmpty(text) || rect.Width <= 0 || rect.Height <= 0)
            {
                return;
            }

            var flags = wrap ? StringFormatFlags.LineLimit : StringFormatFlags.NoWrap;
            using (var format = new StringFormat(flags)
            {
                Alignment = horizontal,
                LineAlignment = vertical,
                Trimming = StringTrimming.EllipsisCharacter,
            })
            using (var brush = new SolidBrush(color))
            {
                g.DrawString(text, font, brush, rect, format);
            }
        }

        /// <summary>Square app logo: blue tile, white "K" and an orange dot.</summary>
        public static void DrawLogo(Graphics g, RectangleF box)
        {
            var k = box.Width / 100f;
            PointF P(float x, float y) => new PointF(box.X + x * k, box.Y + y * k);

            FillRounded(g, box, 8 * k, Accent);
            using (var white = new SolidBrush(Color.White))
            {
                g.FillPolygon(white, new[] { P(22, 22), P(37, 22), P(37, 78), P(22, 78) });
                g.FillPolygon(white, new[] { P(37, 45), P(57, 22), P(74, 22), P(37, 64) });
                g.FillPolygon(white, new[] { P(45, 49), P(71, 78), P(53, 78), P(37, 59) });
            }

            FillRounded(g, new RectangleF(P(75, 64).X, P(75, 64).Y, 13 * k, 14 * k), 3 * k, Orange);
        }
    }
}
