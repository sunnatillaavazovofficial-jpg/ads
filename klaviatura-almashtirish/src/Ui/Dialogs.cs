using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace KlaviaturaAlmashtirish.Ui
{
    /// <summary>Dark dialog window with a soft blue glow in the corner.</summary>
    internal class DarkForm : Form, IBackgroundSource
    {
        public DarkForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.DialogBackground;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Klaviatura Almashtirish";
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.UseDarkTitleBar(Handle, BackColor);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            PaintBackgroundLayer(e.Graphics);
        }

        public virtual void PaintBackgroundLayer(Graphics g)
        {
            using (var brush = new SolidBrush(BackColor))
            {
                g.FillRectangle(brush, 0, 0, ClientSize.Width, ClientSize.Height);
            }

            Theme.Prepare(g);
            Theme.FillGlow(g, new PointF(0, 0), Theme.SF(300), Theme.SF(170), Color.FromArgb(70, Theme.AccentGlow));
        }
    }

    internal enum DialogKind
    {
        Info,
        Success,
        Warning,
        Error,
        Danger,
    }

    internal sealed class DialogButton
    {
        public DialogButton(string text, DialogResult result, PillStyle style)
        {
            Text = text;
            Result = result;
            Style = style;
        }

        public string Text { get; }
        public DialogResult Result { get; }
        public PillStyle Style { get; }
    }

    /// <summary>Replacement for MessageBox in the app's dark style.</summary>
    internal sealed class DarkDialog : DarkForm
    {
        private readonly string heading;
        private readonly string message;
        private readonly IconKind icon;
        private readonly Color iconColor;
        private readonly float pad;
        private readonly float iconBox;
        private readonly float textX;
        private readonly float textWidth;
        private readonly float headingHeight;

        private DarkDialog(string heading, string message, DialogKind kind, DialogButton[] buttons, int defaultIndex)
        {
            this.heading = heading;
            this.message = message;
            switch (kind)
            {
                case DialogKind.Success:
                    icon = IconKind.Check;
                    iconColor = Theme.Success;
                    break;
                case DialogKind.Warning:
                    icon = IconKind.Warning;
                    iconColor = Theme.Warning;
                    break;
                case DialogKind.Error:
                    icon = IconKind.Close;
                    iconColor = Theme.Danger;
                    break;
                case DialogKind.Danger:
                    icon = IconKind.Warning;
                    iconColor = Theme.Danger;
                    break;
                default:
                    icon = IconKind.Info;
                    iconColor = Theme.AccentHover;
                    break;
            }

            var width = Theme.SF(520);
            pad = Theme.SF(26);
            iconBox = Theme.SF(48);
            textX = pad + iconBox + Theme.SF(18);
            textWidth = width - textX - pad;
            headingHeight = Theme.Measure(heading, Theme.DialogTitle, textWidth).Height;
            var messageHeight = string.IsNullOrEmpty(message) ? 0 : Theme.Measure(message, Theme.Body, textWidth).Height;
            var contentBottom = Math.Max(pad + iconBox, pad + headingHeight + Theme.SF(8) + messageHeight);
            var buttonsY = contentBottom + Theme.SF(28);
            ClientSize = new Size((int)width, (int)(buttonsY + Theme.SF(42) + pad));

            var right = (int)(width - pad);
            PillButton defaultButton = null;
            for (var i = buttons.Length - 1; i >= 0; i--)
            {
                var b = buttons[i];
                var button = new PillButton(b.Text, IconKind.None, b.Style) { DialogResult = b.Result };
                button.FitToContent(Theme.S(110));
                button.Location = new Point(right - button.Width, (int)buttonsY);
                right = button.Left - Theme.S(10);
                Controls.Add(button);

                if (i == defaultIndex)
                {
                    defaultButton = button;
                }

                if (b.Result == DialogResult.Cancel || b.Result == DialogResult.No || buttons.Length == 1)
                {
                    CancelButton = button;
                }
            }

            if (defaultButton != null)
            {
                AcceptButton = defaultButton;
                ActiveControl = defaultButton;
            }
        }

        public static DialogResult Show(IWin32Window owner, string heading, string message, DialogKind kind, int defaultIndex, params DialogButton[] buttons)
        {
            using (var dialog = new DarkDialog(heading, message, kind, buttons, defaultIndex))
            {
                if (owner == null)
                {
                    dialog.StartPosition = FormStartPosition.CenterScreen;
                }

                return dialog.ShowDialog(owner);
            }
        }

        public static void Info(IWin32Window owner, string heading, string message, DialogKind kind = DialogKind.Info)
        {
            Show(owner, heading, message, kind, 0, new DialogButton("Yaxshi", DialogResult.OK, PillStyle.Primary));
        }

        /// <summary>Yes/No question. <paramref name="yesIsDefault"/> = false makes Enter pick "No" (for risky actions).</summary>
        public static bool Confirm(IWin32Window owner, string heading, string message, string yesText, string noText, DialogKind kind = DialogKind.Info, bool yesIsDefault = true)
        {
            var yesStyle = kind == DialogKind.Danger ? PillStyle.Danger : PillStyle.Primary;
            var result = Show(
                owner,
                heading,
                message,
                kind,
                yesIsDefault ? 1 : 0,
                new DialogButton(noText, DialogResult.No, PillStyle.Secondary),
                new DialogButton(yesText, DialogResult.Yes, yesStyle));
            return result == DialogResult.Yes;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Prepare(g);
            using (var brush = new SolidBrush(Color.FromArgb(46, iconColor)))
            {
                g.FillEllipse(brush, pad, pad, iconBox, iconBox);
            }

            var s = iconBox * 0.5f;
            Icons.Draw(g, icon, new RectangleF(pad + (iconBox - s) / 2f, pad + (iconBox - s) / 2f, s, s), iconColor, 2.2f);

            Theme.DrawText(g, heading, Theme.DialogTitle, Theme.Text, new RectangleF(textX, pad - Theme.SF(2), textWidth, headingHeight + Theme.SF(4)), wrap: true);
            if (!string.IsNullOrEmpty(message))
            {
                Theme.DrawText(g, message, Theme.Body, Color.FromArgb(210, Theme.Text),
                    new RectangleF(textX, pad + headingHeight + Theme.SF(6), textWidth, ClientSize.Height), wrap: true);
            }
        }
    }

    /// <summary>Rounded search field with an icon.</summary>
    internal sealed class SearchField : Panel
    {
        public SearchField()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.OptimizedDoubleBuffer, !Theme.IsMono);
            BackColor = Theme.DialogBackground;
            TextBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                Font = Theme.Body,
            };
            Controls.Add(TextBox);
            Cursor = Cursors.IBeam;
        }

        public TextBox TextBox { get; }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            var left = Theme.S(44);
            TextBox.Bounds = new Rectangle(left, (Height - TextBox.PreferredHeight) / 2, Math.Max(10, Width - left - Theme.S(14)), TextBox.PreferredHeight);
        }

        protected override void OnClick(EventArgs e)
        {
            TextBox.Focus();
            base.OnClick(e);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            BackgroundPainter.Paint(this, e.Graphics);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Prepare(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Theme.FillRounded(g, r, Theme.SF(11), Theme.Surface);
            Theme.StrokeRounded(g, r, Theme.SF(11), TextBox.Focused ? Theme.Accent : Color.FromArgb(40, 255, 255, 255), Theme.SF(1.2f));
            var s = Theme.SF(20);
            Icons.Draw(g, IconKind.Search, new RectangleF(Theme.SF(14), (Height - s) / 2f, s, s), Theme.TextMuted, 2f);
        }
    }

    /// <summary>Dark list of keys with a search box.</summary>
    internal sealed class KeyPickerForm : DarkForm
    {
        private readonly List<KeyInfo> allKeys;
        private readonly string heading;
        private readonly SearchField search;
        private readonly ListBox list;

        public KeyPickerForm(string heading, IEnumerable<KeyInfo> keys, ushort? current)
        {
            this.heading = heading;
            allKeys = keys.ToList();
            ClientSize = new Size(Theme.S(470), Theme.S(620));
            var pad = Theme.S(24);

            search = new SearchField { Bounds = new Rectangle(pad, Theme.S(84), ClientSize.Width - pad * 2, Theme.S(46)) };
            search.TextBox.TextChanged += (s, e) => ApplyFilter();
            search.TextBox.KeyDown += OnSearchKeyDown;
            search.TextBox.GotFocus += (s, e) => search.Invalidate();
            search.TextBox.LostFocus += (s, e) => search.Invalidate();

            var buttonY = ClientSize.Height - pad - Theme.S(42);
            list = new ListBox
            {
                Bounds = new Rectangle(pad, Theme.S(144), ClientSize.Width - pad * 2, buttonY - Theme.S(16) - Theme.S(144)),
                BorderStyle = BorderStyle.None,
                BackColor = Theme.DialogBackground,
                ForeColor = Theme.Text,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = Math.Min(255, Theme.S(40)),
                IntegralHeight = false,
                Font = Theme.Body,
            };
            list.DrawItem += OnDrawItem;
            list.DoubleClick += (s, e) => Accept();
            list.HandleCreated += (s, e) => NativeMethods.UseDarkScrollBars(list.Handle);

            var choose = new PillButton("Tanlash", IconKind.Check, PillStyle.Primary);
            choose.FitToContent(Theme.S(130));
            choose.Location = new Point(ClientSize.Width - pad - choose.Width, buttonY);
            choose.Click += (s, e) => Accept();

            var cancel = new PillButton("Bekor qilish", IconKind.None, PillStyle.Secondary) { DialogResult = DialogResult.Cancel };
            cancel.FitToContent(Theme.S(120));
            cancel.Location = new Point(choose.Left - Theme.S(10) - cancel.Width, buttonY);

            Controls.Add(search);
            Controls.Add(list);
            Controls.Add(choose);
            Controls.Add(cancel);
            AcceptButton = choose;
            CancelButton = cancel;
            ActiveControl = search.TextBox;

            ApplyFilter();
            if (current.HasValue)
            {
                var match = list.Items.Cast<KeyInfo>().FirstOrDefault(k => k.Code == current.Value);
                if (match != null)
                {
                    list.SelectedItem = match;
                }
            }
        }

        public KeyInfo SelectedKey { get; private set; }

        private void Accept()
        {
            if (list.SelectedItem is KeyInfo key)
            {
                SelectedKey = key;
                DialogResult = DialogResult.OK;
            }
        }

        private void ApplyFilter()
        {
            var query = search.TextBox.Text.Trim();
            var compactQuery = query.Replace(" ", string.Empty);
            var previous = list.SelectedItem as KeyInfo;

            list.BeginUpdate();
            list.Items.Clear();
            foreach (var key in allKeys)
            {
                if (query.Length == 0 ||
                    key.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    KeyCatalog.FormatCode(key.Code).Replace(" ", string.Empty).Equals(compactQuery, StringComparison.OrdinalIgnoreCase))
                {
                    list.Items.Add(key);
                }
            }

            list.EndUpdate();

            if (previous != null && list.Items.Contains(previous))
            {
                list.SelectedItem = previous;
            }
            else if (list.Items.Count > 0)
            {
                list.SelectedIndex = 0;
            }
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (list.Items.Count == 0)
            {
                return;
            }

            var step = 0;
            switch (e.KeyCode)
            {
                case Keys.Down: step = 1; break;
                case Keys.Up: step = -1; break;
                case Keys.PageDown: step = 8; break;
                case Keys.PageUp: step = -8; break;
            }

            if (step != 0)
            {
                list.SelectedIndex = Math.Max(0, Math.Min(list.Items.Count - 1, list.SelectedIndex + step));
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void OnDrawItem(object sender, DrawItemEventArgs e)
        {
            var g = e.Graphics;
            using (var background = new SolidBrush(Theme.DialogBackground))
            {
                g.FillRectangle(background, e.Bounds);
            }

            if (e.Index < 0 || e.Index >= list.Items.Count)
            {
                return;
            }

            Theme.Prepare(g);
            var key = (KeyInfo)list.Items[e.Index];
            var selected = (e.State & DrawItemState.Selected) != 0;
            var r = new RectangleF(e.Bounds.X + 1, e.Bounds.Y + 2, e.Bounds.Width - 3, e.Bounds.Height - 4);
            if (selected)
            {
                Theme.FillRounded(g, r, Theme.SF(9), Theme.Accent);
            }

            var disabled = key.Code == KeyCatalog.Disabled;
            var x = r.X + Theme.SF(14);
            if (disabled)
            {
                var s = Theme.SF(18);
                Icons.Draw(g, IconKind.Ban, new RectangleF(x, r.Y + (r.Height - s) / 2f, s, s), selected ? Color.White : Theme.Danger, 2f);
                x += s + Theme.SF(10);
            }

            var codeText = disabled ? string.Empty : KeyCatalog.FormatCode(key.Code);
            var codeWidth = Theme.SF(64);
            Theme.DrawText(g, key.Name, Theme.Body, disabled && !selected ? Theme.Danger : Theme.Text,
                new RectangleF(x, r.Y, r.Right - x - codeWidth, r.Height), StringAlignment.Near, StringAlignment.Center);
            Theme.DrawText(g, codeText, Theme.Small, selected ? Color.FromArgb(210, 255, 255, 255) : Theme.TextDim,
                new RectangleF(r.Right - codeWidth - Theme.SF(12), r.Y, codeWidth, r.Height), StringAlignment.Far, StringAlignment.Center);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Prepare(g);
            var pad = Theme.SF(24);
            Theme.DrawText(g, heading, Theme.DialogTitle, Theme.Text, new RectangleF(pad, Theme.SF(20), ClientSize.Width - pad * 2, Theme.SF(30)));
            Theme.DrawText(g, "Nomini yozib qidiring yoki ro'yxatdan tanlang", Theme.BodySmall, Theme.TextMuted, new RectangleF(pad, Theme.SF(50), ClientSize.Width - pad * 2, Theme.SF(24)));
        }
    }
}
