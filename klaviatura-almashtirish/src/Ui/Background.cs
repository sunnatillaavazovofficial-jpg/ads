using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace KlaviaturaAlmashtirish.Ui
{
    /// <summary>A window that paints the base layer (dark fill and blue glow) for everything on it.</summary>
    internal interface IBackgroundSource
    {
        void PaintBackgroundLayer(Graphics g);
    }

    /// <summary>
    /// Paints what is "behind" a control: the window's background plus the content of every
    /// custom-drawn parent (for example the card under a button). Doing this by hand instead of
    /// relying on WinForms' transparent BackColor keeps rounded corners and glows correct everywhere.
    /// </summary>
    internal static class BackgroundPainter
    {
        public static void Paint(Control control, Graphics g)
        {
            var chain = new List<Control>();
            for (var parent = control.Parent; parent != null; parent = parent.Parent)
            {
                chain.Add(parent);
                if (parent is Form)
                {
                    break;
                }
            }

            if (chain.Count == 0)
            {
                g.Clear(Theme.Background);
                return;
            }

            chain.Reverse();
            Theme.Prepare(g);
            foreach (var ancestor in chain)
            {
                var offset = OffsetWithin(control, ancestor);
                var state = g.Save();
                g.TranslateTransform(-offset.X, -offset.Y);

                if (ancestor is IBackgroundSource source)
                {
                    source.PaintBackgroundLayer(g);
                }
                else if (ancestor is ThemedControl themed)
                {
                    themed.PaintLayer(g);
                }
                else if (ancestor == chain[0])
                {
                    using (var brush = new SolidBrush(ancestor.BackColor))
                    {
                        g.FillRectangle(brush, 0, 0, ancestor.Width, ancestor.Height);
                    }
                }

                g.Restore(state);
            }
        }

        private static Point OffsetWithin(Control control, Control ancestor)
        {
            var offset = Point.Empty;
            for (var c = control; c != null && c != ancestor; c = c.Parent)
            {
                offset.Offset(c.Left, c.Top);
            }

            return offset;
        }
    }
}
