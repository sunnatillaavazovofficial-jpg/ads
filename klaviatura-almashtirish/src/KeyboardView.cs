using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace KlaviaturaAlmashtirish
{
    /// <summary>
    /// Full on-screen keyboard. Keys can be clicked with the mouse; physical presses are shown with
    /// <see cref="SetPressed"/>. Remapped keys show their new job under the key name.
    /// </summary>
    internal sealed class KeyboardView : Control
    {
        private const float Gap = 0.05f;
        private const float Edge = 0.25f;

        private static readonly Color Plate = Color.FromArgb(0xE3, 0xE6, 0xEB);
        private static readonly Color PlateBorder = Color.FromArgb(0xD3, 0xD7, 0xDE);
        private static readonly Color KeyFace = Color.White;
        private static readonly Color KeyBorder = Color.FromArgb(0xC9, 0xCE, 0xD6);
        private static readonly Color KeyText = Color.FromArgb(0x1F, 0x29, 0x37);
        private static readonly Color KeyShadow = Color.FromArgb(0xB4, 0xBA, 0xC4);
        private static readonly Color SelectedFace = Color.FromArgb(0x25, 0x63, 0xEB);
        private static readonly Color SelectedBorder = Color.FromArgb(0x1D, 0x4E, 0xD8);
        private static readonly Color SelectedSub = Color.FromArgb(0xDB, 0xEA, 0xFE);
        private static readonly Color MappedFace = Color.FromArgb(0xDC, 0xE8, 0xFF);
        private static readonly Color MappedBorder = Color.FromArgb(0x3B, 0x82, 0xF6);
        private static readonly Color MappedSub = Color.FromArgb(0x1D, 0x4E, 0xD8);
        private static readonly Color OffFace = Color.FromArgb(0xFD, 0xE2, 0xE2);
        private static readonly Color OffBorder = Color.FromArgb(0xEF, 0x44, 0x44);
        private static readonly Color OffSub = Color.FromArgb(0xB9, 0x1C, 0x1C);
        private static readonly Color DisabledFace = Color.FromArgb(0xEE, 0xF0, 0xF3);
        private static readonly Color DisabledBorder = Color.FromArgb(0xDA, 0xDD, 0xE2);
        private static readonly Color DisabledText = Color.FromArgb(0xA0, 0xA7, 0xB2);
        private static readonly Color UnsavedDot = Color.FromArgb(0xF5, 0x9E, 0x0B);
        private static readonly Color CaptionText = Color.FromArgb(0x6B, 0x72, 0x80);

        private readonly HashSet<ushort> pressed = new HashSet<ushort>();
        private readonly ToolTip toolTip = new ToolTip { InitialDelay = 450, ReshowDelay = 150, AutoPopDelay = 10000 };
        private readonly StringFormat centered = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap,
            Trimming = StringTrimming.EllipsisCharacter,
        };

        private IReadOnlyDictionary<ushort, ushort> mappings = new Dictionary<ushort, ushort>();
        private ICollection<ushort> unsaved = new HashSet<ushort>();
        private ushort? selected;
        private KeyDef hover;
        private KeyDef mouseDown;
        private string tooltipText;

        private float unit;
        private PointF origin;
        private float fontUnit = -1f;
        private Font capFont;
        private Font midCapFont;
        private Font longCapFont;
        private Font targetFont;
        private Font captionFont;

        public KeyboardView()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
            SetStyle(ControlStyles.OptimizedDoubleBuffer, !Program.IsMono);
            SetStyle(ControlStyles.Selectable, false);
        }

        /// <summary>Raised when a key is clicked with the mouse.</summary>
        public event Action<KeyDef> KeyClicked;

        /// <summary>Short text for "what this key does now", drawn under a remapped key.</summary>
        public static string TargetLabel(ushort to)
        {
            if (to == KeyCatalog.Disabled)
            {
                return "o'chiq";
            }

            var key = KeyboardLayout.Find(to);
            if (key != null)
            {
                return key.Short;
            }

            var name = KeyCatalog.GetName(to);
            return name.Length <= 8 ? name : KeyCatalog.FormatCode(to);
        }

        public void SetState(IReadOnlyDictionary<ushort, ushort> currentMappings, ICollection<ushort> unsavedKeys, ushort? selectedKey)
        {
            mappings = currentMappings;
            unsaved = unsavedKeys;
            selected = selectedKey;
            UpdateTooltip();
            Invalidate();
        }

        public void SetPressed(ushort code, bool down)
        {
            if (down ? pressed.Add(code) : pressed.Remove(code))
            {
                Invalidate();
            }
        }

        public void ClearPressed()
        {
            if (pressed.Count > 0)
            {
                pressed.Clear();
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                toolTip.Dispose();
                centered.Dispose();
                DisposeFonts();
            }

            base.Dispose(disposing);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ComputeLayout();
        }

        protected override void OnPaddingChanged(EventArgs e)
        {
            base.OnPaddingChanged(e);
            ComputeLayout();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var back = new SolidBrush(BackColor))
            {
                g.FillRectangle(back, ClientRectangle);
            }

            if (unit <= 0f)
            {
                ComputeLayout();
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            DrawPlate(g, -0.2f, -0.2f, KeyboardLayout.Width + 0.4f, KeyboardLayout.MainHeight + 0.4f);
            DrawPlate(g, -0.2f, KeyboardLayout.ExtrasY - 0.2f, KeyboardLayout.Width + 0.4f, 1.4f);

            using (var brush = new SolidBrush(CaptionText))
            {
                g.DrawString(
                    "Qo'shimcha tugmalar: ovoz, musiqa va dasturlar (ko'p klaviaturalarda bor; boshqa tugmaga vazifa sifatida ham berish mumkin)",
                    captionFont,
                    brush,
                    origin.X + 0.05f * unit,
                    origin.Y + KeyboardLayout.ExtrasLabelY * unit - 0.06f * unit);
            }

            foreach (var key in KeyboardLayout.Keys)
            {
                DrawKey(g, key);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var key = HitTest(e.Location);
            if (key == hover)
            {
                return;
            }

            hover = key;
            Cursor = key != null && key.Enabled ? Cursors.Hand : Cursors.Default;
            UpdateTooltip();
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != null || mouseDown != null)
            {
                hover = null;
                mouseDown = null;
                UpdateTooltip();
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                mouseDown = HitTest(e.Location);
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            var down = mouseDown;
            mouseDown = null;
            Invalidate();

            var key = HitTest(e.Location);
            if (key != null && key == down)
            {
                KeyClicked?.Invoke(key);
            }
        }

        private void ComputeLayout()
        {
            var width = Math.Max(1, ClientSize.Width - Padding.Horizontal);
            var height = Math.Max(1, ClientSize.Height - Padding.Vertical);
            unit = Math.Max(6f, Math.Min(
                width / (KeyboardLayout.Width + 2 * Edge),
                height / (KeyboardLayout.Height + 2 * Edge)));

            origin = new PointF(
                Padding.Left + (width - KeyboardLayout.Width * unit) / 2f,
                Padding.Top + (height - KeyboardLayout.Height * unit) / 2f);

            if (Math.Abs(unit - fontUnit) > 0.01f)
            {
                DisposeFonts();
                var family = Font.FontFamily;
                capFont = new Font(family, Math.Max(6f, unit * 0.30f), FontStyle.Regular, GraphicsUnit.Pixel);
                midCapFont = new Font(family, Math.Max(6f, unit * 0.25f), FontStyle.Regular, GraphicsUnit.Pixel);
                longCapFont = new Font(family, Math.Max(6f, unit * 0.22f), FontStyle.Regular, GraphicsUnit.Pixel);
                targetFont = new Font(family, Math.Max(6f, unit * 0.19f), FontStyle.Bold, GraphicsUnit.Pixel);
                captionFont = new Font(family, Math.Max(6f, unit * 0.22f), FontStyle.Regular, GraphicsUnit.Pixel);
                fontUnit = unit;
            }
        }

        private void DisposeFonts()
        {
            capFont?.Dispose();
            midCapFont?.Dispose();
            longCapFont?.Dispose();
            targetFont?.Dispose();
            captionFont?.Dispose();
            capFont = midCapFont = longCapFont = targetFont = captionFont = null;
            fontUnit = -1f;
        }

        private RectangleF KeyRect(KeyDef key) => new RectangleF(
            origin.X + (key.X + Gap) * unit,
            origin.Y + (key.Y + Gap) * unit,
            (key.W - 2 * Gap) * unit,
            (key.H - 2 * Gap) * unit);

        private KeyDef HitTest(Point point)
        {
            foreach (var key in KeyboardLayout.Keys)
            {
                if (KeyRect(key).Contains(point))
                {
                    return key;
                }
            }

            return null;
        }

        private void DrawPlate(Graphics g, float x, float y, float w, float h)
        {
            var rect = new RectangleF(origin.X + x * unit, origin.Y + y * unit, w * unit, h * unit);
            using (var path = RoundedRect(rect, unit * 0.22f))
            using (var fill = new SolidBrush(Plate))
            using (var pen = new Pen(PlateBorder, 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
        }

        private void DrawKey(Graphics g, KeyDef key)
        {
            var rect = KeyRect(key);
            var isSelected = selected == key.Code;
            var isHover = hover == key && key.Enabled;
            var isPressed = pressed.Contains(key.Code) || (mouseDown == key && hover == key);
            var hasMapping = mappings.TryGetValue(key.Code, out var to);

            Color face, border, text, sub;
            if (!key.Enabled)
            {
                face = DisabledFace;
                border = DisabledBorder;
                text = DisabledText;
                sub = DisabledText;
            }
            else if (isSelected)
            {
                face = SelectedFace;
                border = SelectedBorder;
                text = Color.White;
                sub = SelectedSub;
            }
            else if (hasMapping && to == KeyCatalog.Disabled)
            {
                face = OffFace;
                border = OffBorder;
                text = KeyText;
                sub = OffSub;
            }
            else if (hasMapping)
            {
                face = MappedFace;
                border = MappedBorder;
                text = KeyText;
                sub = MappedSub;
            }
            else
            {
                face = KeyFace;
                border = KeyBorder;
                text = KeyText;
                sub = MappedSub;
            }

            var borderWidth = Math.Max(1f, unit * 0.02f);
            if (isHover && !isSelected)
            {
                face = Darken(face, 0.05f);
                if (selected.HasValue)
                {
                    // Choosing the new job: show which key will be picked.
                    border = SelectedFace;
                    borderWidth = Math.Max(2f, unit * 0.045f);
                }
            }

            var radius = unit * 0.12f;
            var lip = unit * 0.06f;
            if (isPressed)
            {
                face = Darken(face, 0.14f);
                rect.Offset(0, lip * 0.7f);
            }
            else
            {
                var shadow = rect;
                shadow.Offset(0, lip);
                using (var path = RoundedRect(shadow, radius))
                using (var brush = new SolidBrush(isSelected ? SelectedBorder : Darken(KeyShadow, hasMapping ? 0.05f : 0f)))
                {
                    g.FillPath(brush, path);
                }
            }

            using (var path = RoundedRect(rect, radius))
            using (var brush = new SolidBrush(face))
            using (var pen = new Pen(border, borderWidth))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            var inner = RectangleF.Inflate(rect, -unit * 0.06f, 0);
            var capFontToUse = key.Cap.Length <= 2 ? capFont : key.Cap.Length <= 4 ? midCapFont : longCapFont;
            if (hasMapping)
            {
                var top = new RectangleF(inner.X, rect.Y + rect.Height * 0.05f, inner.Width, rect.Height * 0.52f);
                var bottom = new RectangleF(inner.X, rect.Y + rect.Height * 0.55f, inner.Width, rect.Height * 0.38f);
                if (key.H > 1.5f)
                {
                    top = new RectangleF(inner.X, rect.Y, inner.Width, rect.Height * 0.5f);
                    bottom = new RectangleF(inner.X, rect.Y + rect.Height * 0.5f, inner.Width, rect.Height * 0.3f);
                }

                DrawFitted(g, key.Cap, capFontToUse, text, top);
                DrawFitted(g, "→ " + TargetLabel(to), targetFont, sub, bottom);
            }
            else
            {
                DrawFitted(g, key.Cap, capFontToUse, text, inner);
            }

            if (unsaved.Contains(key.Code))
            {
                var d = unit * 0.15f;
                using (var brush = new SolidBrush(UnsavedDot))
                using (var pen = new Pen(Color.White, Math.Max(1f, unit * 0.025f)))
                {
                    var dot = new RectangleF(rect.Right - d - unit * 0.07f, rect.Y + unit * 0.07f, d, d);
                    g.FillEllipse(brush, dot);
                    g.DrawEllipse(pen, dot);
                }
            }
        }

        private void DrawFitted(Graphics g, string text, Font font, Color color, RectangleF rect)
        {
            using (var brush = new SolidBrush(color))
            {
                var size = g.MeasureString(text, font);
                if (size.Width <= rect.Width || size.Width <= 0f)
                {
                    g.DrawString(text, font, brush, rect, centered);
                    return;
                }

                var em = Math.Max(font.Size * 0.62f, font.Size * rect.Width / size.Width);
                using (var smaller = new Font(font.FontFamily, em, font.Style, GraphicsUnit.Pixel))
                {
                    g.DrawString(text, smaller, brush, rect, centered);
                }
            }
        }

        private void UpdateTooltip()
        {
            var text = hover == null ? null : TooltipFor(hover);
            if (text != tooltipText)
            {
                tooltipText = text;
                toolTip.SetToolTip(this, text);
            }
        }

        private string TooltipFor(KeyDef key)
        {
            if (!key.Enabled)
            {
                return "Pause/Break: Windows bu tugmani almashtirishga ruxsat bermaydi.";
            }

            var text = KeyCatalog.GetName(key.Code);
            if (mappings.TryGetValue(key.Code, out var to))
            {
                text += "\nEndi: " + (to == KeyCatalog.Disabled ? "o'chirilgan (hech narsa qilmaydi)" : KeyCatalog.GetName(to));
            }

            if (unsaved.Contains(key.Code))
            {
                text += "\n(o'zgarish hali saqlanmagan)";
            }

            return text;
        }

        private static Color Darken(Color color, float amount) => Color.FromArgb(
            color.A,
            (int)(color.R * (1f - amount)),
            (int)(color.G * (1f - amount)),
            (int)(color.B * (1f - amount)));

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            var d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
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
    }
}
