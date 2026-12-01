using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace KlaviaturaAlmashtirish.Ui
{
    internal sealed class MappingEventArgs : EventArgs
    {
        public MappingEventArgs(KeyMapping mapping) => Mapping = mapping;

        public KeyMapping Mapping { get; }
    }

    /// <summary>
    /// Grid of cards: the first card adds a new mapping, every other card is one mapping.
    /// The selected card gets the blue "focused" look from the design.
    /// </summary>
    internal sealed class MappingGrid : ThemedControl
    {
        private IReadOnlyList<KeyMapping> items = new KeyMapping[0];
        private Func<KeyMapping, bool> isNew = m => false;
        private int selected;
        private int hover = -1;
        private bool hoverDelete;
        private float scroll;
        private bool hasData;

        public MappingGrid()
        {
            SetStyle(ControlStyles.Selectable, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            TabStop = true;
        }

        public event EventHandler AddRequested;

        public event EventHandler<MappingEventArgs> DeleteRequested;

        private int CardCount => items.Count + 1;

        private float CardWidth => Theme.SF(182);

        private float CardHeight => Theme.SF(226);

        private float Gap => Theme.SF(20);

        private float RowGap => Theme.SF(34);

        private float PadX => Theme.SF(10);

        private float PadTop => Theme.SF(10);

        private int Columns => Math.Max(1, (int)((Width - PadX * 2 + Gap) / (CardWidth + Gap)));

        private float ContentHeight
        {
            get
            {
                var rows = (CardCount + Columns - 1) / Columns;
                return PadTop + rows * (CardHeight + RowGap) + Theme.SF(40);
            }
        }

        private float MaxScroll => Math.Max(0, ContentHeight - Height);

        public void SetData(IReadOnlyList<KeyMapping> mappings, Func<KeyMapping, bool> isNewMapping, KeyMapping select = null)
        {
            items = mappings.ToList();
            isNew = isNewMapping ?? (m => false);

            if (select != null)
            {
                var index = items.ToList().FindIndex(m => m.From == select.From);
                selected = index >= 0 ? index + 1 : 0;
            }
            else if (!hasData && items.Count > 0)
            {
                // Start with the first mapping highlighted, like the focused card in the design.
                selected = 1;
            }

            selected = Math.Max(0, Math.Min(selected, CardCount - 1));
            hasData = true;

            hover = -1;
            ClampScroll();
            EnsureVisible(selected);
            Invalidate();
        }

        private RectangleF CardRect(int index)
        {
            var col = index % Columns;
            var row = index / Columns;
            return new RectangleF(
                PadX + col * (CardWidth + Gap),
                PadTop + row * (CardHeight + RowGap) - scroll,
                CardWidth,
                CardHeight);
        }

        private RectangleF DeleteButtonRect(RectangleF card)
        {
            var d = Theme.SF(32);
            return new RectangleF(card.Right - d - Theme.SF(10), card.Y + Theme.SF(10), d, d);
        }

        private int HitTest(Point p, out bool onDelete)
        {
            onDelete = false;
            for (var i = 0; i < CardCount; i++)
            {
                var r = CardRect(i);
                if (r.Contains(p))
                {
                    if (i > 0 && (i == selected || i == hover))
                    {
                        onDelete = DeleteButtonRect(r).Contains(p);
                    }

                    return i;
                }
            }

            return -1;
        }

        private void ClampScroll()
        {
            scroll = Math.Max(0, Math.Min(scroll, MaxScroll));
        }

        private void EnsureVisible(int index)
        {
            if (index < 0 || Height <= 0)
            {
                return;
            }

            var r = CardRect(index);
            if (r.Y - PadTop < 0)
            {
                scroll += r.Y - PadTop;
            }
            else if (r.Bottom + RowGap > Height)
            {
                scroll += r.Bottom + RowGap - Height;
            }

            ClampScroll();
        }

        private void Select(int index)
        {
            index = Math.Max(0, Math.Min(CardCount - 1, index));
            if (index != selected)
            {
                selected = index;
                EnsureVisible(selected);
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            ClampScroll();
            base.OnResize(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            var index = HitTest(e.Location, out var onDelete);
            if (index != hover || onDelete != hoverDelete)
            {
                hover = index;
                hoverDelete = onDelete;
                Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -1;
            hoverDelete = false;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            Focus();
            var index = HitTest(e.Location, out var onDelete);
            if (index < 0)
            {
                return;
            }

            if (index > 0 && onDelete)
            {
                DeleteRequested?.Invoke(this, new MappingEventArgs(items[index - 1]));
                return;
            }

            Select(index);
            if (index == 0)
            {
                AddRequested?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            scroll -= e.Delta / 120f * Theme.SF(70);
            ClampScroll();
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                    return true;
            }

            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left:
                    Select(selected - 1);
                    e.Handled = true;
                    break;
                case Keys.Right:
                    Select(selected + 1);
                    e.Handled = true;
                    break;
                case Keys.Up:
                    Select(selected - Columns);
                    e.Handled = true;
                    break;
                case Keys.Down:
                    Select(selected + Columns);
                    e.Handled = true;
                    break;
                case Keys.Enter:
                case Keys.Space:
                    if (selected == 0)
                    {
                        AddRequested?.Invoke(this, EventArgs.Empty);
                    }

                    e.Handled = true;
                    break;
                case Keys.Delete:
                case Keys.Back:
                    if (selected > 0)
                    {
                        DeleteRequested?.Invoke(this, new MappingEventArgs(items[selected - 1]));
                    }

                    e.Handled = true;
                    break;
            }

            base.OnKeyDown(e);
        }

        protected override void PaintContent(Graphics g)
        {
            for (var i = 0; i < CardCount; i++)
            {
                var r = CardRect(i);
                if (r.Bottom < -RowGap || r.Y > Height + RowGap)
                {
                    continue;
                }

                var focused = i == selected;
                var hovered = i == hover;
                if (focused)
                {
                    r.Inflate(Theme.SF(6), Theme.SF(6));
                }

                if (i == 0)
                {
                    PaintAddCard(g, r, focused, hovered);
                }
                else
                {
                    PaintMappingCard(g, r, items[i - 1], focused, hovered);
                }

                if (focused)
                {
                    Theme.DrawFocusBar(g, r);
                    if (Focused && ShowFocusCues)
                    {
                        Theme.StrokeRounded(g, r, Theme.SF(10), Color.FromArgb(220, 255, 255, 255), Theme.SF(1.5f));
                    }
                }
            }

            if (items.Count == 0)
            {
                var first = CardRect(0);
                var hintX = Columns > 1 ? first.Right + Gap + Theme.SF(6) : first.X;
                var hintY = Columns > 1 ? first.Y + first.Height * 0.35f : first.Bottom + RowGap;
                Theme.DrawText(
                    g,
                    "Hozircha hech qanday almashtirish yo'q.\n«Yangi almashtirish» kartasini bosing va\nqaysi tugma nima bo'lishini tanlang.",
                    Theme.Body,
                    Theme.TextMuted,
                    new RectangleF(hintX, hintY, Math.Max(Theme.SF(200), Width - hintX - Theme.SF(10)), Theme.SF(90)),
                    wrap: true);
            }

            if (MaxScroll > 0)
            {
                var trackHeight = Height - Theme.SF(8);
                var thumbHeight = Math.Max(Theme.SF(36), trackHeight * Height / ContentHeight);
                var thumbY = Theme.SF(4) + (trackHeight - thumbHeight) * (scroll / MaxScroll);
                Theme.FillRounded(g, new RectangleF(Width - Theme.SF(6), thumbY, Theme.SF(4), thumbHeight), Theme.SF(2), Color.FromArgb(80, 255, 255, 255));
            }
        }

        private void PaintAddCard(Graphics g, RectangleF r, bool focused, bool hovered)
        {
            if (focused)
            {
                Theme.DrawCard(g, r, Theme.SF(10), true, hovered);
            }
            else
            {
                Theme.FillRounded(g, r, Theme.SF(10), Color.FromArgb(hovered ? 70 : 40, 60, 64, 78));
                using (var path = Theme.RoundedRect(r, Theme.SF(10)))
                using (var pen = new Pen(Color.FromArgb(hovered ? 130 : 80, 255, 255, 255), Theme.SF(1.3f)) { DashStyle = DashStyle.Dash })
                {
                    g.DrawPath(pen, path);
                }
            }

            var circle = Theme.SF(52);
            var cx = r.X + r.Width / 2f;
            var cy = r.Y + r.Height * 0.38f;
            using (var brush = new SolidBrush(focused ? Color.White : Theme.Accent))
            {
                g.FillEllipse(brush, cx - circle / 2f, cy - circle / 2f, circle, circle);
            }

            var icon = Theme.SF(24);
            Icons.Draw(g, IconKind.Plus, new RectangleF(cx - icon / 2f, cy - icon / 2f, icon, icon), focused ? Theme.Accent : Color.White, 2.4f);

            var pad = Theme.SF(14);
            Theme.DrawText(g, "Yangi almashtirish", Theme.CardTitle, Theme.Text,
                new RectangleF(r.X + pad, cy + circle / 2f + Theme.SF(16), r.Width - pad * 2, Theme.SF(24)), StringAlignment.Center);
            Theme.DrawText(g, "Qo'shish uchun bosing", Theme.CardSubtitle, focused ? Color.FromArgb(210, 220, 226, 245) : Theme.TextMuted,
                new RectangleF(r.X + pad, cy + circle / 2f + Theme.SF(40), r.Width - pad * 2, Theme.SF(22)), StringAlignment.Center);
        }

        private void PaintMappingCard(Graphics g, RectangleF r, KeyMapping mapping, bool focused, bool hovered)
        {
            Theme.DrawCard(g, r, Theme.SF(10), focused, hovered);

            var pad = Theme.SF(16);
            var disabled = mapping.To == KeyCatalog.Disabled;
            var swapped = items.Any(m => m.From == mapping.To && m.To == mapping.From);

            if (isNew(mapping))
            {
                Theme.FillRounded(g, new RectangleF(r.X + Theme.SF(12), r.Y + Theme.SF(12), Theme.Measure("Yangi", Theme.Badge).Width + Theme.SF(18), Theme.SF(26)), Theme.SF(7), focused ? Theme.AccentHover : Theme.Accent);
                Theme.DrawText(g, "Yangi", Theme.Badge, Color.White,
                    new RectangleF(r.X + Theme.SF(12), r.Y + Theme.SF(12), Theme.Measure("Yangi", Theme.Badge).Width + Theme.SF(18), Theme.SF(26)),
                    StringAlignment.Center, StringAlignment.Center);
            }

            if (focused || hovered)
            {
                var del = DeleteButtonRect(r);
                var overDelete = hovered && hoverDelete;
                using (var brush = new SolidBrush(overDelete ? Theme.DangerFill : Color.FromArgb(focused ? 60 : 40, 255, 255, 255)))
                {
                    g.FillEllipse(brush, del);
                }

                var s = del.Width * 0.52f;
                Icons.Draw(g, IconKind.Trash, new RectangleF(del.X + (del.Width - s) / 2f, del.Y + (del.Height - s) / 2f, s, s), Color.White, 2f);
            }

            var subtitleRect = new RectangleF(r.X + pad, r.Bottom - pad - Theme.SF(20), r.Width - pad * 2, Theme.SF(20));
            var titleRect = new RectangleF(r.X + pad, subtitleRect.Y - Theme.SF(46), r.Width - pad * 2, Theme.SF(44));
            var iconRect = new RectangleF(r.X + pad, titleRect.Y - Theme.SF(36), Theme.SF(28), Theme.SF(28));

            var iconKind = disabled ? IconKind.Ban : (swapped ? IconKind.Swap : IconKind.Keyboard);
            Icons.Draw(g, iconKind, iconRect, disabled && !focused ? Theme.Danger : Color.White, 1.8f);

            Theme.DrawText(g, KeyCatalog.GetName(mapping.From), Theme.CardTitle, Theme.Text, titleRect, StringAlignment.Near, StringAlignment.Far, wrap: true);

            var subtitle = "→  " + (disabled ? "O'chirilgan" : KeyCatalog.GetName(mapping.To));
            var subColor = disabled ? (focused ? Color.FromArgb(255, 190, 190) : Theme.Danger) : (focused ? Color.FromArgb(220, 222, 228, 246) : Theme.TextMuted);
            Theme.DrawText(g, subtitle, Theme.CardSubtitle, subColor, subtitleRect, StringAlignment.Near, StringAlignment.Center);
        }
    }
}
