using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace KlaviaturaAlmashtirish.Ui
{
    internal enum IconKind
    {
        None,
        Home,
        Plus,
        Folder,
        Undo,
        Info,
        Keyboard,
        ArrowRight,
        Search,
        Save,
        Open,
        Power,
        Close,
        Swap,
        Trash,
        Refresh,
        Check,
        Warning,
        Ban,
    }

    /// <summary>Simple outline icons drawn on a 24×24 grid.</summary>
    internal static class Icons
    {
        public static void Draw(Graphics g, IconKind kind, RectangleF box, Color color, float stroke = 2f)
        {
            if (kind == IconKind.None || box.Width <= 0 || box.Height <= 0)
            {
                return;
            }

            var state = g.Save();
            var size = Math.Min(box.Width, box.Height);
            g.TranslateTransform(box.X + (box.Width - size) / 2f, box.Y + (box.Height - size) / 2f);
            g.ScaleTransform(size / 24f, size / 24f);

            using (var pen = new Pen(color, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var brush = new SolidBrush(color))
            {
                switch (kind)
                {
                    case IconKind.Home:
                        g.DrawPolygon(pen, new[] { P(4, 10.5f), P(12, 3.8f), P(20, 10.5f), P(20, 20), P(4, 20) });
                        g.DrawLines(pen, new[] { P(10, 20), P(10, 14.5f), P(14, 14.5f), P(14, 20) });
                        break;

                    case IconKind.Plus:
                        g.DrawLine(pen, 12, 5, 12, 19);
                        g.DrawLine(pen, 5, 12, 19, 12);
                        break;

                    case IconKind.Folder:
                        g.DrawPolygon(pen, new[] { P(3, 6), P(9.5f, 6), P(11.5f, 8.5f), P(21, 8.5f), P(21, 19), P(3, 19) });
                        break;

                    case IconKind.Undo:
                        g.DrawArc(pen, 4, 4, 16, 16, 215, 300);
                        g.DrawLines(pen, new[] { P(4.6f, 3.4f), P(5.4f, 7.6f), P(9.6f, 7.2f) });
                        break;

                    case IconKind.Refresh:
                        g.DrawArc(pen, 4, 4, 16, 16, -35, 290);
                        g.DrawLines(pen, new[] { P(19.4f, 3.4f), P(18.6f, 7.6f), P(14.4f, 7.2f) });
                        break;

                    case IconKind.Info:
                        g.DrawEllipse(pen, 3, 3, 18, 18);
                        g.DrawLine(pen, 12, 11, 12, 16.5f);
                        g.FillEllipse(brush, 10.8f, 6.6f, 2.4f, 2.4f);
                        break;

                    case IconKind.Keyboard:
                        using (var path = Theme.RoundedRect(new RectangleF(2.5f, 6f, 19f, 12.5f), 2.2f))
                        {
                            g.DrawPath(pen, path);
                        }

                        foreach (var x in new[] { 6.5f, 9.6f, 12.7f, 15.8f })
                        {
                            g.FillEllipse(brush, x - 0.9f, 9.1f, 1.8f, 1.8f);
                        }

                        g.FillEllipse(brush, 17.6f, 9.1f, 1.8f, 1.8f);
                        g.FillEllipse(brush, 5.6f, 12.4f, 1.8f, 1.8f);
                        g.FillEllipse(brush, 16.6f, 12.4f, 1.8f, 1.8f);
                        g.DrawLine(pen, 9f, 15.2f, 15f, 15.2f);
                        break;

                    case IconKind.ArrowRight:
                        g.DrawLine(pen, 4, 12, 20, 12);
                        g.DrawLines(pen, new[] { P(14, 6), P(20, 12), P(14, 18) });
                        break;

                    case IconKind.Search:
                        g.DrawEllipse(pen, 4, 4, 13, 13);
                        g.DrawLine(pen, 15.4f, 15.4f, 20, 20);
                        break;

                    case IconKind.Save:
                        g.DrawLine(pen, 12, 4, 12, 15);
                        g.DrawLines(pen, new[] { P(7.5f, 10.5f), P(12, 15), P(16.5f, 10.5f) });
                        g.DrawLines(pen, new[] { P(4, 15), P(4, 20), P(20, 20), P(20, 15) });
                        break;

                    case IconKind.Open:
                        g.DrawLine(pen, 12, 15, 12, 4);
                        g.DrawLines(pen, new[] { P(7.5f, 8.5f), P(12, 4), P(16.5f, 8.5f) });
                        g.DrawLines(pen, new[] { P(4, 15), P(4, 20), P(20, 20), P(20, 15) });
                        break;

                    case IconKind.Power:
                        g.DrawArc(pen, 4.5f, 5f, 15f, 15f, -55, 290);
                        g.DrawLine(pen, 12, 3, 12, 11);
                        break;

                    case IconKind.Close:
                        g.DrawLine(pen, 6, 6, 18, 18);
                        g.DrawLine(pen, 18, 6, 6, 18);
                        break;

                    case IconKind.Swap:
                        g.DrawLine(pen, 4, 8, 19, 8);
                        g.DrawLines(pen, new[] { P(15, 4), P(19, 8), P(15, 12) });
                        g.DrawLine(pen, 20, 16, 5, 16);
                        g.DrawLines(pen, new[] { P(9, 12), P(5, 16), P(9, 20) });
                        break;

                    case IconKind.Trash:
                        g.DrawLine(pen, 4, 7, 20, 7);
                        g.DrawLines(pen, new[] { P(9, 7), P(9, 4.5f), P(15, 4.5f), P(15, 7) });
                        g.DrawLines(pen, new[] { P(6, 7), P(7, 20), P(17, 20), P(18, 7) });
                        g.DrawLine(pen, 10.2f, 11, 10.2f, 16);
                        g.DrawLine(pen, 13.8f, 11, 13.8f, 16);
                        break;

                    case IconKind.Check:
                        g.DrawLines(pen, new[] { P(5, 12.5f), P(10, 17.5f), P(19, 7) });
                        break;

                    case IconKind.Warning:
                        g.DrawPolygon(pen, new[] { P(12, 3.5f), P(21.5f, 20), P(2.5f, 20) });
                        g.DrawLine(pen, 12, 10, 12, 14);
                        g.FillEllipse(brush, 10.8f, 15.8f, 2.4f, 2.4f);
                        break;

                    case IconKind.Ban:
                        g.DrawEllipse(pen, 3.5f, 3.5f, 17, 17);
                        g.DrawLine(pen, 6.2f, 6.2f, 17.8f, 17.8f);
                        break;
                }
            }

            g.Restore(state);
        }

        private static PointF P(float x, float y) => new PointF(x, y);
    }
}
