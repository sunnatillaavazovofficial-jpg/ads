using System;
using System.Drawing;
using System.Windows.Forms;

namespace KlaviaturaAlmashtirish.Ui
{
    /// <summary>Base class: custom painted, double buffered, see-through background, hover tracking.</summary>
    internal abstract class ThemedControl : Control
    {
        protected ThemedControl()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw,
                true);

            // Double buffering prevents flicker on Windows. Mono's WinForms (used only for
            // previews on Linux) draws nothing for double-buffered child controls, so skip it there.
            SetStyle(ControlStyles.OptimizedDoubleBuffer, !Theme.IsMono);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
        }

        protected bool Hovered { get; private set; }

        protected bool Pressed { get; private set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            Hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            Hovered = false;
            Pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Pressed = true;
                Invalidate();
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            Pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            Invalidate();
            base.OnTextChanged(e);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            BackgroundPainter.Paint(this, e.Graphics);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.Prepare(e.Graphics);
            PaintContent(e.Graphics);
        }

        /// <summary>Paints this control's own content as the backdrop of a child control.</summary>
        internal void PaintLayer(Graphics g)
        {
            PaintContent(g);
        }

        protected abstract void PaintContent(Graphics g);
    }

    /// <summary>Base for things that behave like a button (click with mouse, Enter or Space).</summary>
    internal abstract class ClickableControl : ThemedControl
    {
        protected ClickableControl()
        {
            SetStyle(ControlStyles.Selectable, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        protected bool ShowFocus => Focused && ShowFocusCues;

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }

            base.OnKeyDown(e);
        }
    }

    /// <summary>Round sidebar button (like the menu circles in the design).</summary>
    internal sealed class CircleNavButton : ClickableControl
    {
        private bool active;

        public CircleNavButton(IconKind icon)
        {
            Icon = icon;
            Size = new Size(Theme.S(52), Theme.S(52));
        }

        public IconKind Icon { get; }

        public bool Active
        {
            get => active;
            set
            {
                active = value;
                Invalidate();
            }
        }

        protected override void PaintContent(Graphics g)
        {
            var d = Math.Min(Width, Height) - 2f;
            var r = new RectangleF((Width - d) / 2f, (Height - d) / 2f, d, d);

            Color fill;
            if (active)
            {
                fill = Pressed ? Theme.AccentPressed : (Hovered ? Theme.AccentHover : Theme.Accent);
            }
            else
            {
                fill = Pressed ? Theme.Surface : (Hovered ? Theme.SurfaceHover : Theme.Surface);
            }

            using (var brush = new SolidBrush(fill))
            {
                g.FillEllipse(brush, r);
            }

            if (ShowFocus || (Hovered && !active))
            {
                using (var pen = new Pen(Theme.WithAlpha(Theme.AccentHover, ShowFocus ? 255 : 120), Theme.SF(1.5f)))
                {
                    var ring = r;
                    ring.Inflate(-Theme.SF(1), -Theme.SF(1));
                    g.DrawEllipse(pen, ring);
                }
            }

            var iconSize = d * 0.44f;
            Icons.Draw(g, Icon, new RectangleF(r.X + (d - iconSize) / 2f, r.Y + (d - iconSize) / 2f, iconSize, iconSize), Color.White, 1.9f);
        }
    }

    internal enum PillStyle
    {
        Primary,
        Secondary,
        Danger,
    }

    /// <summary>Rounded button. Implements IButtonControl so it works as AcceptButton / CancelButton.</summary>
    internal sealed class PillButton : ClickableControl, IButtonControl
    {
        private PillStyle style;
        private bool isDefault;

        public PillButton(string text, IconKind icon = IconKind.None, PillStyle style = PillStyle.Primary)
        {
            Text = text;
            Icon = icon;
            this.style = style;
            Font = Theme.Button;
            FitToContent();
        }

        public IconKind Icon { get; set; }

        public PillStyle Style
        {
            get => style;
            set
            {
                style = value;
                Invalidate();
            }
        }

        public DialogResult DialogResult { get; set; } = DialogResult.None;

        public void FitToContent(int minWidth = 0)
        {
            var textWidth = Theme.Measure(Text, Font).Width;
            var width = Theme.SF(22) * 2 + textWidth + (Icon == IconKind.None ? 0 : Theme.SF(26));
            Size = new Size(Math.Max(minWidth, (int)Math.Ceiling(width)), Theme.S(42));
        }

        public void NotifyDefault(bool value)
        {
            isDefault = value;
            Invalidate();
        }

        public void PerformClick()
        {
            if (Enabled && Visible)
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (DialogResult != DialogResult.None)
            {
                var form = FindForm();
                if (form != null)
                {
                    form.DialogResult = DialogResult;
                }
            }
        }

        protected override void PaintContent(Graphics g)
        {
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            var radius = Theme.SF(11);
            Color fill, text;
            Color? border = null;

            switch (style)
            {
                case PillStyle.Primary:
                    fill = Pressed ? Theme.AccentPressed : (Hovered ? Theme.AccentHover : Theme.Accent);
                    text = Color.White;
                    break;
                case PillStyle.Danger:
                    fill = Pressed ? Color.FromArgb(180, 50, 58) : (Hovered ? Color.FromArgb(232, 82, 90) : Theme.DangerFill);
                    text = Color.White;
                    break;
                default:
                    fill = Pressed ? Color.FromArgb(160, 30, 32, 38) : Color.FromArgb(Hovered ? 230 : 200, Hovered ? Theme.SurfaceHover : Theme.Surface);
                    text = Theme.Text;
                    border = Color.FromArgb(Hovered ? 70 : 40, 255, 255, 255);
                    break;
            }

            if (!Enabled)
            {
                fill = Theme.WithAlpha(fill, 90);
                text = Theme.WithAlpha(text, 120);
            }

            Theme.FillRounded(g, r, radius, fill);
            if (border.HasValue)
            {
                Theme.StrokeRounded(g, r, radius, border.Value, Theme.SF(1));
            }

            if (ShowFocus || (isDefault && Focused))
            {
                var ring = r;
                ring.Inflate(-Theme.SF(2), -Theme.SF(2));
                Theme.StrokeRounded(g, ring, radius - Theme.SF(2), Color.FromArgb(200, 255, 255, 255), Theme.SF(1.2f));
            }

            var textSize = g.MeasureString(Text ?? string.Empty, Font);
            var iconSize = Theme.SF(18);
            var contentWidth = textSize.Width + (Icon == IconKind.None ? 0 : iconSize + Theme.SF(8));
            var x = (Width - contentWidth) / 2f;
            if (Icon != IconKind.None)
            {
                Icons.Draw(g, Icon, new RectangleF(x, (Height - iconSize) / 2f, iconSize, iconSize), text, 2.2f);
                x += iconSize + Theme.SF(8);
            }

            Theme.DrawText(g, Text, Font, text, new RectangleF(x, 0, Width - x, Height), StringAlignment.Near, StringAlignment.Center);
        }
    }

    /// <summary>On/off switch with a label.</summary>
    internal sealed class ToggleSwitch : ClickableControl
    {
        private bool isChecked;

        public ToggleSwitch(string text)
        {
            Text = text;
            Font = Theme.Body;
            var w = Theme.SF(46) + Theme.SF(12) + Theme.Measure(text, Font).Width + Theme.SF(6);
            Size = new Size((int)Math.Ceiling(w), Theme.S(32));
        }

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get => isChecked;
            set
            {
                if (isChecked == value)
                {
                    return;
                }

                isChecked = value;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void PaintContent(Graphics g)
        {
            var track = new RectangleF(1, (Height - Theme.SF(24)) / 2f, Theme.SF(44), Theme.SF(24));
            Theme.FillRounded(g, track, track.Height / 2f, isChecked ? (Hovered ? Theme.AccentHover : Theme.Accent) : Color.FromArgb(Hovered ? 80 : 55, 255, 255, 255));
            if (ShowFocus)
            {
                Theme.StrokeRounded(g, track, track.Height / 2f, Color.White, Theme.SF(1.2f));
            }

            var knob = Theme.SF(18);
            var knobX = isChecked ? track.Right - knob - Theme.SF(3) : track.X + Theme.SF(3);
            using (var brush = new SolidBrush(Color.White))
            {
                g.FillEllipse(brush, knobX, track.Y + (track.Height - knob) / 2f, knob, knob);
            }

            var textX = track.Right + Theme.SF(12);
            Theme.DrawText(g, Text, Font, Theme.Text, new RectangleF(textX, 0, Width - textX, Height), StringAlignment.Near, StringAlignment.Center);
        }
    }

    /// <summary>Big clickable card with an icon, title and subtitle (focus style on hover).</summary>
    internal sealed class ActionCard : ClickableControl
    {
        public ActionCard(IconKind icon, string title, string subtitle, string badge = null, bool danger = false)
        {
            Icon = icon;
            Title = title;
            Subtitle = subtitle;
            BadgeText = badge;
            Danger = danger;
            Size = new Size(Theme.S(210), Theme.S(262));
        }

        public IconKind Icon { get; }
        public string Title { get; }
        public string Subtitle { get; }
        public string BadgeText { get; }
        public bool Danger { get; }

        protected override void PaintContent(Graphics g)
        {
            var focused = Hovered || Focused;
            var inset = focused ? 0f : Theme.SF(7);
            var card = new RectangleF(inset + 0.5f, inset + 0.5f, Width - inset * 2 - 1, Height - Theme.SF(18) - inset * 2);
            Theme.DrawCard(g, card, Theme.SF(10), focused, Hovered);

            var pad = Theme.SF(18);
            if (!string.IsNullOrEmpty(BadgeText))
            {
                Theme.DrawBadge(g, BadgeText, new PointF(card.Right - Theme.SF(12), card.Y + Theme.SF(12)), Danger ? Theme.DangerFill : (focused ? Theme.AccentHover : Theme.Accent));
            }

            var subtitleRect = new RectangleF(card.X + pad, card.Bottom - pad - Theme.SF(54), card.Width - pad * 2, Theme.SF(54));
            var titleRect = new RectangleF(card.X + pad, subtitleRect.Y - Theme.SF(26), card.Width - pad * 2, Theme.SF(24));
            var iconRect = new RectangleF(card.X + pad, titleRect.Y - Theme.SF(40), Theme.SF(30), Theme.SF(30));

            Icons.Draw(g, Icon, iconRect, Danger && !focused ? Theme.Danger : Color.White, 1.8f);
            Theme.DrawText(g, Title, Theme.CardTitle, Theme.Text, titleRect, StringAlignment.Near, StringAlignment.Far);
            Theme.DrawText(g, Subtitle, Theme.CardSubtitle, focused ? Color.FromArgb(200, 214, 220, 240) : Theme.TextMuted, subtitleRect, StringAlignment.Near, StringAlignment.Near, wrap: true);

            if (focused)
            {
                Theme.DrawFocusBar(g, card);
            }

            if (ShowFocus)
            {
                Theme.StrokeRounded(g, card, Theme.SF(10), Color.White, Theme.SF(1.5f));
            }
        }
    }
}
