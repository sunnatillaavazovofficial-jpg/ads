using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Windows.Forms;
using KlaviaturaAlmashtirish.Ui;

namespace KlaviaturaAlmashtirish
{
    public sealed class MainForm : Form, IBackgroundSource
    {
        private const string AppTitle = "Klaviatura Almashtirish";

        private readonly List<KeyMapping> mappings = new List<KeyMapping>();
        private readonly CircleNavButton[] navButtons;
        private readonly PageBase[] pages;
        private readonly HomePage homePage;
        private readonly AddPage addPage;
        private readonly ToolTip toolTip;

        private List<KeyMapping> saved = new List<KeyMapping>();
        private Bitmap background;
        private string startupWarning;
        private int activePage = -1;

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            Text = AppTitle;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
            StartPosition = FormStartPosition.CenterScreen;

            var area = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(Theme.S(1140), area.Width - Theme.S(40)), Math.Min(Theme.S(700), area.Height - Theme.S(60)));
            MinimumSize = new Size(Math.Min(Theme.S(940), area.Width), Math.Min(Theme.S(620), area.Height));

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch (Exception)
            {
                // The default icon is fine.
            }

            toolTip = new ToolTip { InitialDelay = 300 };

            homePage = new HomePage();
            homePage.Grid.AddRequested += (s, e) => ShowPage(1);
            homePage.Grid.DeleteRequested += (s, e) => DeleteMapping(e.Mapping);
            homePage.SaveButton.Click += (s, e) => Save();

            addPage = new AddPage();
            addPage.FromSlot.DetectButton.Click += (s, e) => DetectKey(addPage.FromSlot, "Qaysi tugmani almashtirmoqchisiz?");
            addPage.ToSlot.DetectButton.Click += (s, e) => DetectKey(addPage.ToSlot, "U qaysi tugma bo'lib ishlasin?");
            addPage.FromSlot.PickButton.Click += (s, e) => PickKey(addPage.FromSlot, "Men bosadigan tugma", includeDisabled: false);
            addPage.ToSlot.PickButton.Click += (s, e) => PickKey(addPage.ToSlot, "U nima bo'lib ishlasin", includeDisabled: true);
            addPage.AddButton.Click += (s, e) => AddFromPage();

            var exportCard = new ActionCard(IconKind.Save, "Faylga saqlash", "Joriy ro'yxatni .reg faylga yozib qo'yish");
            var importCard = new ActionCard(IconKind.Open, "Fayldan ochish", "Saqlangan profilni qayta yuklash");
            exportCard.Click += (s, e) => ExportProfile();
            importCard.Click += (s, e) => ImportProfile();
            var profilesPage = new ActionsPage(
                "Profillar",
                "Sozlamalarni faylga saqlang va istalgan vaqtda qaytaring.",
                "Profil — oddiy .reg fayl. Uni shu yerda ochishingiz yoki ikki marta bosib to'g'ridan-to'g'ri qo'llashingiz mumkin " +
                "(so'ng kompyuterni qayta ishga tushiring).",
                exportCard,
                importCard);

            var resetCard = new ActionCard(IconKind.Undo, "Asl holatga qaytarish", "Barcha almashtirishlarni o'chirish", "Hammasi", danger: true);
            var discardCard = new ActionCard(IconKind.Refresh, "O'zgarishlarni bekor qilish", "Oxirgi saqlangan ro'yxatga qaytish");
            var restartCard = new ActionCard(IconKind.Power, "Qayta ishga tushirish", "O'zgarishlar kuchga kirishi uchun");
            resetCard.Click += (s, e) => ResetToDefault();
            discardCard.Click += (s, e) => DiscardChanges();
            restartCard.Click += (s, e) => ConfirmRestart();
            var restorePage = new ActionsPage(
                "Orqaga qaytarish",
                "Klaviaturani oldingi yoki asl holatiga qaytaring.",
                "Dastur ochilmay qolsa ham qaytarish mumkin: Asl-holatga-qaytarish.reg faylini ikki marta bosing va kompyuterni qayta ishga tushiring.",
                resetCard,
                discardCard,
                restartCard);

            pages = new PageBase[] { homePage, addPage, profilesPage, restorePage, new InfoPage() };
            var navItems = new[]
            {
                (IconKind.Home, "Almashtirishlar"),
                (IconKind.Plus, "Yangi almashtirish"),
                (IconKind.Folder, "Profillar"),
                (IconKind.Undo, "Orqaga qaytarish"),
                (IconKind.Info, "Yordam"),
            };

            navButtons = new CircleNavButton[navItems.Length];
            for (var i = 0; i < navItems.Length; i++)
            {
                var index = i;
                var button = new CircleNavButton(navItems[i].Item1) { TabIndex = i };
                button.Click += (s, e) => ShowPage(index);
                toolTip.SetToolTip(button, navItems[i].Item2);
                navButtons[i] = button;
                Controls.Add(button);
            }

            foreach (var page in pages)
            {
                page.Visible = false;
                page.TabIndex = 10;
                Controls.Add(page);
            }

            ShowPage(0);
            LayoutChildren();
        }

        // ---------------------------------------------------------------------------------
        // Window, layout and background
        // ---------------------------------------------------------------------------------

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.UseDarkTitleBar(Handle, Theme.Background);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            LoadFromRegistry(showErrors: false);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (startupWarning != null)
            {
                DarkDialog.Info(this, "Saqlangan sozlamani o'qib bo'lmadi", startupWarning, DialogKind.Warning);
                startupWarning = null;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
            {
                return;
            }

            RebuildBackground();
            LayoutChildren();
            Invalidate(true);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (IsDirty && e.CloseReason == CloseReason.UserClosing &&
                !DarkDialog.Confirm(this, "O'zgarishlar saqlanmagan", "Ro'yxatdagi o'zgarishlar hali kompyuterga yozilmagan. Saqlamasdan chiqasizmi?", "Chiqish", "Qolish", DialogKind.Warning, yesIsDefault: false))
            {
                e.Cancel = true;
            }

            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            background?.Dispose();
            base.OnFormClosed(e);
        }

        private void LayoutChildren()
        {
            if (navButtons == null || pages == null)
            {
                // Called from the constructor (setting ClientSize) before the controls exist.
                return;
            }

            var w = ClientSize.Width;
            var h = ClientSize.Height;

            var size = Theme.S(52);
            var x = Theme.S(37);
            var top = Theme.S(132);
            var spacing = Math.Min(Theme.S(78), Math.Max(size + Theme.S(8), (h - top - Theme.S(24) - size) / Math.Max(1, navButtons.Length - 1)));
            for (var i = 0; i < navButtons.Length; i++)
            {
                navButtons[i].Bounds = new Rectangle(x, top + i * spacing, size, size);
            }

            var pageBounds = new Rectangle(Theme.S(124), Theme.S(112), w - Theme.S(124) - Theme.S(36), h - Theme.S(112) - Theme.S(24));
            foreach (var page in pages)
            {
                page.Bounds = pageBounds;
            }
        }

        private void RebuildBackground()
        {
            var w = ClientSize.Width;
            var h = ClientSize.Height;
            var bitmap = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bitmap))
            {
                Theme.Prepare(g);
                using (var brush = new LinearGradientBrush(new Rectangle(0, 0, w, h + 1), Theme.Background, Theme.BackgroundBottom, LinearGradientMode.Vertical))
                {
                    g.FillRectangle(brush, 0, 0, w, h);
                }

                // The big blue haze on the right, like in the design, plus a faint one at the bottom.
                Theme.FillGlow(g, new PointF(w * 0.84f, h * 0.5f), w * 0.4f, h * 0.68f, Color.FromArgb(150, 40, 72, 255));
                Theme.FillGlow(g, new PointF(w * 0.95f, h * 0.18f), w * 0.22f, h * 0.3f, Color.FromArgb(70, 60, 96, 255));
                Theme.FillGlow(g, new PointF(w * 0.35f, h * 1.02f), w * 0.32f, h * 0.28f, Color.FromArgb(45, 40, 72, 255));
            }

            background?.Dispose();
            background = bitmap;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            PaintBackgroundLayer(e.Graphics);
        }

        void IBackgroundSource.PaintBackgroundLayer(Graphics g) => PaintBackgroundLayer(g);

        private void PaintBackgroundLayer(Graphics g)
        {
            if (background == null)
            {
                using (var brush = new SolidBrush(Theme.Background))
                {
                    g.FillRectangle(brush, 0, 0, ClientSize.Width, ClientSize.Height);
                }

                return;
            }

            var mode = g.CompositingMode;
            var interpolation = g.InterpolationMode;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImageUnscaled(background, 0, 0);
            g.CompositingMode = mode;
            g.InterpolationMode = interpolation;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Prepare(g);

            // Header: logo tile + app name (bold + light).
            var logo = new RectangleF(Theme.SF(40), Theme.SF(32), Theme.SF(46), Theme.SF(46));
            Theme.DrawLogo(g, logo);

            var boldWidth = Theme.Measure("Klaviatura", Theme.HeaderBold).Width;
            var textY = logo.Y + (logo.Height - Theme.SF(44)) / 2f;
            Theme.DrawText(g, "Klaviatura", Theme.HeaderBold, Color.White, new RectangleF(logo.Right + Theme.SF(10), textY, boldWidth + Theme.SF(10), Theme.SF(44)), StringAlignment.Near, StringAlignment.Center);
            Theme.DrawText(g, "Almashtirish", Theme.HeaderLight, Color.White, new RectangleF(logo.Right + Theme.SF(14) + boldWidth, textY, Theme.SF(260), Theme.SF(44)), StringAlignment.Near, StringAlignment.Center);
        }

        private void ShowPage(int index)
        {
            if (index == activePage)
            {
                return;
            }

            activePage = index;
            for (var i = 0; i < pages.Length; i++)
            {
                navButtons[i].Active = i == index;
                pages[i].Visible = i == index;
            }

            if (index == 0)
            {
                homePage.Grid.Focus();
            }
        }

        // ---------------------------------------------------------------------------------
        // Mapping list
        // ---------------------------------------------------------------------------------

        private bool IsDirty
        {
            get
            {
                if (saved.Count != mappings.Count)
                {
                    return true;
                }

                return mappings.Any(m => !saved.Any(s => s.From == m.From && s.To == m.To));
            }
        }

        private bool IsNew(KeyMapping mapping) => !saved.Any(s => s.From == mapping.From && s.To == mapping.To);

        private void RefreshUi(KeyMapping select = null)
        {
            homePage.Grid.SetData(mappings, IsNew, select);

            string status;
            Color color;
            if (IsDirty)
            {
                status = "Saqlanmagan o'zgarishlar bor.\n«Saqlash va qo'llash» ni bosing.";
                color = Theme.Warning;
            }
            else if (saved.Count == 0)
            {
                status = "Klaviatura asl holatida.";
                color = Theme.Success;
            }
            else
            {
                status = "Saqlangan. Kompyuter qayta ishga\ntushirilgandan keyin ishlaydi.";
                color = Theme.TextMuted;
            }

            homePage.SetStatus(mappings.Count, status, color, IsDirty);
        }

        private void SetOrReplace(ushort from, ushort to)
        {
            var index = mappings.FindIndex(m => m.From == from);
            var mapping = new KeyMapping(from, to);
            if (index >= 0)
            {
                mappings[index] = mapping;
            }
            else
            {
                mappings.Add(mapping);
            }
        }

        private void DeleteMapping(KeyMapping mapping)
        {
            mappings.Remove(mapping);
            RefreshUi();
        }

        private void DetectKey(KeySlot slot, string title)
        {
            using (var dialog = new KeyCaptureForm(title))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    slot.Code = dialog.CapturedCode;
                }
            }
        }

        private void PickKey(KeySlot slot, string title, bool includeDisabled)
        {
            var keys = new List<KeyInfo>();
            if (includeDisabled)
            {
                keys.Add(new KeyInfo(KeyCatalog.Disabled, KeyCatalog.DisabledName));
            }

            keys.AddRange(KeyCatalog.All);
            if (slot.Code.HasValue && keys.All(k => k.Code != slot.Code.Value))
            {
                keys.Insert(0, new KeyInfo(slot.Code.Value, KeyCatalog.GetName(slot.Code.Value)));
            }

            using (var dialog = new KeyPickerForm(title, keys, slot.Code))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK && dialog.SelectedKey != null)
                {
                    slot.Code = dialog.SelectedKey.Code;
                }
            }
        }

        private void AddFromPage()
        {
            var from = addPage.FromSlot.Code;
            var to = addPage.ToSlot.Code;
            var swap = addPage.SwapToggle.Checked;

            if (!from.HasValue)
            {
                DarkDialog.Info(this, "Tugma tanlanmagan", "Avval 1-qadamda qaysi tugmani bosishingizni tanlang.", DialogKind.Warning);
                return;
            }

            if (!to.HasValue)
            {
                DarkDialog.Info(this, "Vazifa tanlanmagan", "2-qadamda u qaysi tugma bo'lib ishlashini tanlang.", DialogKind.Warning);
                return;
            }

            if (from.Value == to.Value)
            {
                DarkDialog.Info(this, "Bir xil tugma", "Ikkala tomonda bir xil tugma tanlangan.", DialogKind.Warning);
                return;
            }

            if (swap && to.Value == KeyCatalog.Disabled)
            {
                DarkDialog.Info(this, "O'zaro almashtirib bo'lmaydi", "O'chirilgan tugma bilan o'zaro almashtirib bo'lmaydi. «Ikkala tugmani o'zaro almashtirish» ni o'chiring.", DialogKind.Warning);
                return;
            }

            var replaced = new List<string>();
            if (mappings.Any(m => m.From == from.Value))
            {
                replaced.Add(KeyCatalog.GetName(from.Value));
            }

            if (swap && mappings.Any(m => m.From == to.Value))
            {
                replaced.Add(KeyCatalog.GetName(to.Value));
            }

            if (replaced.Count > 0 &&
                !DarkDialog.Confirm(this, "Bu tugma allaqachon ro'yxatda", string.Join(", ", replaced) + " uchun almashtirish bor. Yangisi bilan almashtirilsinmi?", "Almashtirish", "Bekor qilish"))
            {
                return;
            }

            SetOrReplace(from.Value, to.Value);
            if (swap)
            {
                SetOrReplace(to.Value, from.Value);
            }

            var added = mappings.First(m => m.From == from.Value);
            addPage.Clear();
            ShowPage(0);
            RefreshUi(added);
        }

        // ---------------------------------------------------------------------------------
        // Registry
        // ---------------------------------------------------------------------------------

        private void LoadFromRegistry(bool showErrors)
        {
            string warning = null;
            var loaded = new List<KeyMapping>();
            try
            {
                loaded = ScancodeMap.Decode(RegistryStore.Read());
            }
            catch (FormatException ex)
            {
                warning = ex.Message + "\n«Saqlash va qo'llash» yoki «Asl holatga qaytarish» uni qayta yozadi.";
            }
            catch (Exception ex) when (ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException)
            {
                warning = "Registrni o'qib bo'lmadi: " + ex.Message;
            }

            mappings.Clear();
            mappings.AddRange(loaded);
            saved = loaded.ToList();
            RefreshUi();

            if (warning != null)
            {
                if (showErrors)
                {
                    DarkDialog.Info(this, "Saqlangan sozlamani o'qib bo'lmadi", warning, DialogKind.Warning);
                }
                else
                {
                    startupWarning = warning;
                }
            }
        }

        private bool TryWriteRegistry(byte[] data)
        {
            try
            {
                RegistryStore.Write(data);
                return true;
            }
            catch (Exception ex) when (ex is SecurityException || ex is UnauthorizedAccessException)
            {
                DarkDialog.Info(this, "Administrator huquqi kerak",
                    "Dastur faylini sichqonchaning o'ng tugmasi bilan bosing va «Run as administrator» " +
                    "(Administrator sifatida ishga tushirish) ni tanlang.", DialogKind.Error);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException)
            {
                DarkDialog.Info(this, "Saqlab bo'lmadi", ex.Message, DialogKind.Error);
            }

            return false;
        }

        private void Save()
        {
            if (!TryWriteRegistry(ScancodeMap.Encode(mappings)))
            {
                return;
            }

            saved = mappings.ToList();
            RefreshUi();
            AskRestart(mappings.Count == 0
                ? "Saqlandi: barcha almashtirishlar o'chirildi"
                : "Saqlandi: " + mappings.Count + " ta almashtirish yozildi");
        }

        private void ResetToDefault()
        {
            if (!DarkDialog.Confirm(
                    this,
                    "Asl holatga qaytarilsinmi?",
                    "Barcha almashtirishlar o'chiriladi va klaviatura zavod holatiga qaytadi.\n\n" +
                    "Maslahat: keyin qayta tiklamoqchi bo'lsangiz, avval «Profillar» bo'limida joriy ro'yxatni faylga saqlab qo'ying.",
                    "Ha, qaytarish",
                    "Bekor qilish",
                    DialogKind.Danger,
                    yesIsDefault: false))
            {
                return;
            }

            if (!TryWriteRegistry(null))
            {
                return;
            }

            mappings.Clear();
            saved = new List<KeyMapping>();
            RefreshUi();
            ShowPage(0);
            AskRestart("Klaviatura asl holatiga qaytarildi");
        }

        private void DiscardChanges()
        {
            if (!IsDirty)
            {
                DarkDialog.Info(this, "Bekor qiladigan o'zgarish yo'q", "Ro'yxat kompyuterda saqlangan holat bilan bir xil.");
                return;
            }

            if (DarkDialog.Confirm(this, "O'zgarishlar bekor qilinsinmi?", "Saqlanmagan o'zgarishlar o'chiriladi va ro'yxat oxirgi saqlangan holatga qaytadi.", "Bekor qilish", "Yo'q", DialogKind.Warning, yesIsDefault: false))
            {
                LoadFromRegistry(showErrors: true);
                ShowPage(0);
            }
        }

        private void AskRestart(string headline)
        {
            if (DarkDialog.Confirm(
                    this,
                    headline,
                    "O'zgarishlar kompyuter qayta ishga tushirilgandan keyin kuchga kiradi. Hozir qayta ishga tushirilsinmi?\n\n" +
                    "(Ochiq fayllaringizni avval saqlab oling!)",
                    "Qayta ishga tushirish",
                    "Keyinroq",
                    DialogKind.Success,
                    yesIsDefault: false))
            {
                Restart();
            }
        }

        private void ConfirmRestart()
        {
            if (IsDirty)
            {
                DarkDialog.Info(this, "Avval saqlang", "Ro'yxatda saqlanmagan o'zgarishlar bor. Bosh sahifada «Saqlash va qo'llash» ni bosing.", DialogKind.Warning);
                return;
            }

            if (DarkDialog.Confirm(this, "Kompyuter qayta ishga tushirilsinmi?", "Ochiq fayllaringizni avval saqlab oling!", "Qayta ishga tushirish", "Bekor qilish", DialogKind.Warning, yesIsDefault: false))
            {
                Restart();
            }
        }

        private void Restart()
        {
            try
            {
                Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 0")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                });
            }
            catch (Exception ex)
            {
                DarkDialog.Info(this, "Qayta ishga tushirib bo'lmadi", ex.Message + "\nKompyuterni o'zingiz qayta ishga tushiring.", DialogKind.Error);
            }
        }

        // ---------------------------------------------------------------------------------
        // Profiles (.reg files)
        // ---------------------------------------------------------------------------------

        private void ExportProfile()
        {
            using (var dialog = new SaveFileDialog
            {
                Title = "Profilni faylga saqlash",
                Filter = "Registr fayli (*.reg)|*.reg",
                FileName = "klaviatura-profil-" + DateTime.Now.ToString("yyyy-MM-dd") + ".reg",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    File.WriteAllText(dialog.FileName, ScancodeMap.ToRegFile(mappings), Encoding.Unicode);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException)
                {
                    DarkDialog.Info(this, "Faylni saqlab bo'lmadi", ex.Message, DialogKind.Error);
                    return;
                }

                DarkDialog.Info(this, "Profil saqlandi", dialog.FileName + "\n\nKeyinchalik uni «Fayldan ochish» orqali yuklashingiz mumkin.", DialogKind.Success);
            }
        }

        private void ImportProfile()
        {
            using (var dialog = new OpenFileDialog
            {
                Title = "Profilni fayldan ochish",
                Filter = "Registr fayli (*.reg)|*.reg|Barcha fayllar (*.*)|*.*",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                List<KeyMapping> loaded;
                try
                {
                    loaded = ScancodeMap.FromRegFile(File.ReadAllText(dialog.FileName));
                }
                catch (FormatException ex)
                {
                    DarkDialog.Info(this, "Bu fayl klaviatura profili emas", ex.Message, DialogKind.Error);
                    return;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException)
                {
                    DarkDialog.Info(this, "Faylni ochib bo'lmadi", ex.Message, DialogKind.Error);
                    return;
                }

                mappings.Clear();
                mappings.AddRange(loaded);
                ShowPage(0);
                RefreshUi();
                DarkDialog.Info(this, "Profil yuklandi: " + loaded.Count + " ta almashtirish", "Kompyuterga yozish uchun «Saqlash va qo'llash» ni bosing.", DialogKind.Success);
            }
        }
    }
}
