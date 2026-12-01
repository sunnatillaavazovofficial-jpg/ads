using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace KlaviaturaAlmashtirish.Ui
{
    /// <summary>A screen shown next to the sidebar, with a title line on top.</summary>
    internal abstract class PageBase : ThemedControl
    {
        protected PageBase(string title, string subtitle)
        {
            Title = title;
            Subtitle = subtitle;
        }

        public string Title { get; }

        public string Subtitle { get; }

        protected float HeaderHeight => Theme.SF(70);

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutPage();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible)
            {
                LayoutPage();
            }
        }

        protected abstract void LayoutPage();

        protected override void PaintContent(Graphics g)
        {
            Theme.DrawText(g, Title, Theme.PageTitle, Theme.Text, new RectangleF(Theme.SF(10), 0, Width - Theme.SF(20), Theme.SF(34)));
            Theme.DrawText(g, Subtitle, Theme.BodySmall, Theme.TextMuted, new RectangleF(Theme.SF(10), Theme.SF(34), Width - Theme.SF(20), Theme.SF(24)));
            PaintPage(g);
        }

        protected virtual void PaintPage(Graphics g)
        {
        }
    }

    /// <summary>Home: the cards with all mappings, and the big counter on the right.</summary>
    internal sealed class HomePage : PageBase
    {
        private int count;
        private string status = string.Empty;
        private Color statusColor = Theme.TextMuted;
        private float blockTop;

        public HomePage()
            : base("Almashtirishlar", "Kartani tanlang. O'chirish uchun savat belgisini yoki Delete tugmasini bosing.")
        {
            Grid = new MappingGrid();
            SaveButton = new PillButton("Saqlash va qo'llash", IconKind.Check);
            SaveButton.FitToContent(Theme.S(230));
            Controls.Add(Grid);
            Controls.Add(SaveButton);
        }

        public MappingGrid Grid { get; }

        public PillButton SaveButton { get; }

        private float RightWidth => Math.Min(Theme.SF(290), Math.Max(Theme.SF(230), Width * 0.3f));

        public void SetStatus(int mappingCount, string text, Color color, bool emphasizeSave)
        {
            count = mappingCount;
            status = text;
            statusColor = color;
            SaveButton.Style = emphasizeSave ? PillStyle.Primary : PillStyle.Secondary;
            Invalidate();
        }

        protected override void LayoutPage()
        {
            var bodyHeight = Height - HeaderHeight;
            Grid.Bounds = new Rectangle(0, (int)HeaderHeight, (int)Math.Max(Theme.SF(200), Width - RightWidth - Theme.SF(20)), (int)Math.Max(0, bodyHeight));

            const float blockHeight = 290f;
            blockTop = HeaderHeight + Math.Max(0, (bodyHeight - Theme.SF(blockHeight)) / 2f);
            SaveButton.Location = new Point(Width - SaveButton.Width - Theme.S(10), (int)(blockTop + Theme.SF(blockHeight) - SaveButton.Height));
        }

        protected override void PaintPage(Graphics g)
        {
            var right = Width - Theme.SF(10);
            var left = Width - RightWidth;
            var y = blockTop;

            // Small line on top (like the weather line next to the clock in the design).
            var label = "Holat";
            var labelWidth = Theme.Measure(label, Theme.Body).Width;
            var iconSize = Theme.SF(24);
            Icons.Draw(g, IconKind.Keyboard, new RectangleF(right - labelWidth - iconSize - Theme.SF(6), y + Theme.SF(3), iconSize, iconSize), Theme.Text, 1.7f);
            Theme.DrawText(g, label, Theme.Body, Theme.Text, new RectangleF(left, y, right - left, Theme.SF(30)), StringAlignment.Far, StringAlignment.Center);
            y += Theme.SF(26);

            // Big number, like the clock.
            Theme.DrawText(g, count.ToString(), Theme.Big, Theme.Text, new RectangleF(left - Theme.SF(40), y, right - left + Theme.SF(52), Theme.SF(112)), StringAlignment.Far, StringAlignment.Center);
            y += Theme.SF(108);

            Theme.DrawText(g, "ta almashtirish", Theme.Body, Color.FromArgb(220, Theme.Text), new RectangleF(left, y, right - left, Theme.SF(26)), StringAlignment.Far);
            y += Theme.SF(34);

            Theme.DrawText(g, status, Theme.BodySmall, statusColor, new RectangleF(left, y, right - left, Theme.SF(54)), StringAlignment.Far, StringAlignment.Near, wrap: true);
        }
    }

    /// <summary>One side of a new mapping: "which key" or "what it should do".</summary>
    internal sealed class KeySlot : ThemedControl
    {
        private ushort? code;

        public KeySlot(string step, string caption)
        {
            Step = step;
            Caption = caption;
            DetectButton = new PillButton("Tugmani bosib aniqlash", IconKind.Keyboard, PillStyle.Primary);
            PickButton = new PillButton("Ro'yxatdan tanlash", IconKind.Search, PillStyle.Secondary);
            Controls.Add(DetectButton);
            Controls.Add(PickButton);
        }

        public string Step { get; }

        public string Caption { get; }

        public PillButton DetectButton { get; }

        public PillButton PickButton { get; }

        public ushort? Code
        {
            get => code;
            set
            {
                code = value;
                Invalidate(true); // the buttons sit on the card, so repaint them too
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            var pad = Theme.S(16);
            var w = Math.Max(Theme.S(120), Width - pad * 2);
            PickButton.Bounds = new Rectangle(pad, Height - pad - PickButton.Height, w, PickButton.Height);
            DetectButton.Bounds = new Rectangle(pad, PickButton.Top - Theme.S(10) - DetectButton.Height, w, DetectButton.Height);
        }

        protected override void PaintContent(Graphics g)
        {
            var card = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            Theme.DrawCard(g, card, Theme.SF(12), code.HasValue, false);

            var pad = Theme.SF(18);
            Theme.DrawText(g, Step, Theme.Caption, code.HasValue ? Color.FromArgb(220, 255, 255, 255) : Theme.TextMuted, new RectangleF(pad, pad, Width - pad * 2, Theme.SF(18)));
            Theme.DrawText(g, Caption, Theme.CardTitle, Theme.Text, new RectangleF(pad, pad + Theme.SF(20), Width - pad * 2, Theme.SF(26)));

            var nameTop = pad + Theme.SF(56);
            var nameBottom = DetectButton.Top - Theme.SF(14);
            var nameRect = new RectangleF(pad, nameTop, Width - pad * 2, Math.Max(0, nameBottom - nameTop - Theme.SF(20)));

            if (code.HasValue)
            {
                var name = code.Value == KeyCatalog.Disabled ? "O'chirilgan (hech narsa qilmaydi)" : KeyCatalog.GetName(code.Value);
                Theme.DrawText(g, name, Theme.KeyName, Color.White, nameRect, StringAlignment.Near, StringAlignment.Center, wrap: true);
                Theme.DrawText(g, "Skan-kod: " + KeyCatalog.FormatCode(code.Value), Theme.Small, Color.FromArgb(170, 220, 226, 245),
                    new RectangleF(pad, nameRect.Bottom, Width - pad * 2, Theme.SF(20)));
            }
            else
            {
                Theme.DrawText(g, "Tanlanmagan", Theme.KeyName, Theme.TextDim, nameRect, StringAlignment.Near, StringAlignment.Center);
            }
        }
    }

    /// <summary>Screen for building a new mapping from two key slots.</summary>
    internal sealed class AddPage : PageBase
    {
        public AddPage()
            : base("Yangi almashtirish", "Qaysi tugmani bosganda nima bo'lishini tanlang, so'ng ro'yxatga qo'shing.")
        {
            FromSlot = new KeySlot("1-QADAM", "Men bosadigan tugma");
            ToSlot = new KeySlot("2-QADAM", "U nima bo'lib ishlasin");
            SwapToggle = new ToggleSwitch("Ikkala tugmani o'zaro almashtirish (A ↔ B)");
            AddButton = new PillButton("Ro'yxatga qo'shish", IconKind.Plus);
            AddButton.FitToContent(Theme.S(210));
            Controls.Add(FromSlot);
            Controls.Add(ToSlot);
            Controls.Add(SwapToggle);
            Controls.Add(AddButton);
        }

        public KeySlot FromSlot { get; }

        public KeySlot ToSlot { get; }

        public ToggleSwitch SwapToggle { get; }

        public PillButton AddButton { get; }

        private float ArrowGap => Theme.SF(84);

        protected override void LayoutPage()
        {
            var x0 = Theme.S(10);
            var y0 = (int)HeaderHeight + Theme.S(4);
            var slotWidth = (int)Math.Max(Theme.SF(200), Math.Min(Theme.SF(330), (Width - x0 - ArrowGap - Theme.SF(10)) / 2f));
            var slotHeight = (int)Math.Max(Theme.SF(250), Math.Min(Theme.SF(320), Height - y0 - Theme.SF(80)));

            FromSlot.Bounds = new Rectangle(x0, y0, slotWidth, slotHeight);
            ToSlot.Bounds = new Rectangle((int)(x0 + slotWidth + ArrowGap), y0, slotWidth, slotHeight);

            var rowY = y0 + slotHeight + Theme.S(24);
            SwapToggle.Location = new Point(x0, rowY + (AddButton.Height - SwapToggle.Height) / 2);
            AddButton.Location = new Point(Math.Max(SwapToggle.Right + Theme.S(16), ToSlot.Right - AddButton.Width), rowY);
        }

        protected override void PaintPage(Graphics g)
        {
            var cx = FromSlot.Right + ArrowGap / 2f;
            var cy = FromSlot.Top + FromSlot.Height * 0.42f;
            var d = Theme.SF(54);
            Theme.FillGlow(g, new PointF(cx, cy), d * 1.3f, d * 1.3f, Color.FromArgb(90, Theme.AccentGlow));
            using (var brush = new SolidBrush(Theme.Accent))
            {
                g.FillEllipse(brush, cx - d / 2f, cy - d / 2f, d, d);
            }

            var icon = d * 0.48f;
            Icons.Draw(g, IconKind.ArrowRight, new RectangleF(cx - icon / 2f, cy - icon / 2f, icon, icon), Color.White, 2.4f);
        }

        public void Clear()
        {
            FromSlot.Code = null;
            ToSlot.Code = null;
            SwapToggle.Checked = false;
        }
    }

    /// <summary>A page with a row of big action cards (profiles, restore).</summary>
    internal sealed class ActionsPage : PageBase
    {
        private readonly List<ActionCard> cards = new List<ActionCard>();
        private readonly string note;

        public ActionsPage(string title, string subtitle, string note, params ActionCard[] actionCards)
            : base(title, subtitle)
        {
            this.note = note;
            foreach (var card in actionCards)
            {
                cards.Add(card);
                Controls.Add(card);
            }
        }

        private float CardsBottom { get; set; }

        protected override void LayoutPage()
        {
            if (cards.Count == 0)
            {
                return;
            }

            var gap = Theme.SF(12);
            var available = Width - Theme.SF(4);
            var cardWidth = Math.Max(Theme.SF(160), Math.Min(Theme.SF(220), (available - gap * (cards.Count - 1)) / cards.Count));
            var cardHeight = Math.Max(Theme.SF(220), Math.Min(Theme.SF(270), Height - HeaderHeight - Theme.SF(90)));
            for (var i = 0; i < cards.Count; i++)
            {
                cards[i].Bounds = new Rectangle((int)(Theme.SF(4) + i * (cardWidth + gap)), (int)HeaderHeight, (int)cardWidth, (int)cardHeight);
            }

            CardsBottom = HeaderHeight + cardHeight;
        }

        protected override void PaintPage(Graphics g)
        {
            if (!string.IsNullOrEmpty(note))
            {
                Theme.DrawText(g, note, Theme.BodySmall, Theme.TextMuted,
                    new RectangleF(Theme.SF(10), CardsBottom + Theme.SF(14), Math.Min(Width - Theme.SF(20), Theme.SF(720)), Theme.SF(70)), wrap: true);
            }
        }
    }

    /// <summary>Help screen.</summary>
    internal sealed class InfoPage : PageBase
    {
        private static readonly string[] Steps =
        {
            "Chapdagi «+» belgisini bosing.",
            "«Men bosadigan tugma» va «U nima bo'lib ishlasin» ni tanlang: tugmani bosib aniqlang yoki ro'yxatdan tanlang.",
            "«Ro'yxatga qo'shish» ni bosing. Kerak bo'lsa yana qo'shing.",
            "Bosh sahifada «Saqlash va qo'llash» ni bosing.",
            "Kompyuterni qayta ishga tushiring — tayyor!",
        };

        private static readonly string[][] Notes =
        {
            new[] { "Orqaga qaytarish", "«Qaytarish» bo'limidagi «Asl holatga qaytarish» barcha almashtirishlarni o'chiradi. Dastur ochilmasa, Asl-holatga-qaytarish.reg faylini ikki marta bosing va kompyuterni qayta ishga tushiring." },
            new[] { "Cheklovlar", "Fn va Pause tugmalarini almashtirib bo'lmaydi. Tugma nomlari ingliz (QWERTY) joylashuvi bo'yicha: masalan, ruscha «Ф» tugmasi ro'yxatda «A» deb ko'rinadi." },
            new[] { "Qayerda saqlanadi", "Windows'ning standart «Scancode Map» sozlamasida. Barcha foydalanuvchilar va barcha klaviaturalar uchun amal qiladi, dastur fonda ishlab turmaydi." },
        };

        public InfoPage()
            : base("Yordam", "Dastur qanday ishlaydi va nimalarni bilish kerak.")
        {
        }

        protected override void LayoutPage()
        {
            Invalidate();
        }

        protected override void PaintPage(Graphics g)
        {
            var gap = Theme.SF(18);
            var pad = Theme.SF(22);
            var top = HeaderHeight;
            var width = (Width - Theme.SF(10) - gap) / 2f;
            var leftX = Theme.SF(10);
            var rightX = leftX + width + gap;
            var circle = Theme.SF(26);
            var stepTextWidth = width - pad * 2 - circle - Theme.SF(12);
            var noteWidth = width - pad * 2;

            // Measure first so both cards can be just as tall as their content.
            var stepHeights = new float[Steps.Length];
            var leftHeight = pad + Theme.SF(40);
            for (var i = 0; i < Steps.Length; i++)
            {
                stepHeights[i] = Math.Max(circle, g.MeasureString(Steps[i], Theme.BodySmall, (int)Math.Max(1, stepTextWidth)).Height + Theme.SF(4));
                leftHeight += stepHeights[i] + Theme.SF(14);
            }

            var noteHeights = new float[Notes.Length];
            var rightHeight = pad;
            for (var i = 0; i < Notes.Length; i++)
            {
                noteHeights[i] = g.MeasureString(Notes[i][1], Theme.BodySmall, (int)Math.Max(1, noteWidth)).Height;
                rightHeight += Theme.SF(28) + noteHeights[i] + Theme.SF(18);
            }

            var height = Math.Min(Height - top - Theme.SF(10), Math.Max(leftHeight, rightHeight) + pad - Theme.SF(10));
            var leftCard = new RectangleF(leftX, top, width, height);
            var rightCard = new RectangleF(rightX, top, width, height);
            Theme.DrawCard(g, leftCard, Theme.SF(12), false, false);
            Theme.DrawCard(g, rightCard, Theme.SF(12), false, false);

            // Left: steps.
            var y = leftCard.Y + pad;
            Theme.DrawText(g, "Qanday ishlatiladi", Theme.CardTitle, Theme.Text, new RectangleF(leftCard.X + pad, y, leftCard.Width - pad * 2, Theme.SF(26)));
            y += Theme.SF(40);
            var textX = leftCard.X + pad + circle + Theme.SF(12);
            for (var i = 0; i < Steps.Length; i++)
            {
                using (var brush = new SolidBrush(Theme.Accent))
                {
                    g.FillEllipse(brush, leftCard.X + pad, y, circle, circle);
                }

                Theme.DrawText(g, (i + 1).ToString(), Theme.Badge, Color.White, new RectangleF(leftCard.X + pad, y, circle, circle), StringAlignment.Center, StringAlignment.Center);
                Theme.DrawText(g, Steps[i], Theme.BodySmall, Color.FromArgb(225, Theme.Text), new RectangleF(textX, y + Theme.SF(3), stepTextWidth, stepHeights[i] + Theme.SF(4)), wrap: true);
                y += stepHeights[i] + Theme.SF(14);
            }

            // Right: notes.
            y = rightCard.Y + pad;
            for (var i = 0; i < Notes.Length; i++)
            {
                Theme.DrawText(g, Notes[i][0], Theme.CardTitle, Theme.Text, new RectangleF(rightCard.X + pad, y, noteWidth, Theme.SF(26)));
                y += Theme.SF(28);
                Theme.DrawText(g, Notes[i][1], Theme.BodySmall, Theme.TextMuted, new RectangleF(rightCard.X + pad, y, noteWidth, noteHeights[i] + Theme.SF(4)), wrap: true);
                y += noteHeights[i] + Theme.SF(18);
            }
        }
    }
}
