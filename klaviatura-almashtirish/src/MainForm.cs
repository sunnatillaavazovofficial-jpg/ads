using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Windows.Forms;

namespace KlaviaturaAlmashtirish
{
    public sealed class MainForm : Form
    {
        private const string AppTitle = "Klaviatura tugmalarini almashtirish";

        private readonly List<KeyMapping> mappings = new List<KeyMapping>();
        private readonly ComboBox fromCombo;
        private readonly ComboBox toCombo;
        private readonly CheckBox swapCheck;
        private readonly ListView mappingList;
        private readonly Label statusLabel;
        private readonly Button removeButton;

        private int savedCount;
        private bool dirty;

        public MainForm()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.75F);
            Text = AppTitle;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(760, 560);
            MinimumSize = new Size(640, 500);
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch (Exception)
            {
                // The default icon is fine.
            }

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                ColumnCount = 1,
                RowCount = 8,
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // info
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // add caption
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // add controls
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // list caption
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // list
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // list buttons
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // status
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // save / reset

            var infoLabel = new Label
            {
                AutoSize = true,
                Margin = new Padding(3, 0, 3, 8),
                Text = "1) Qaysi tugmani bosganda nima bo'lishini tanlang va «Ro'yxatga qo'shish» ni bosing.\n" +
                       "2) «Saqlash va qo'llash» ni bosing, so'ng kompyuterni qayta ishga tushiring.\n" +
                       "Hammasini qaytarish uchun «Asl holatga qaytarish» tugmasini bosing.",
            };

            // --- "Add a mapping" section -----------------------------------------------------
            var addCaption = new Label
            {
                AutoSize = true,
                Text = "Yangi almashtirish:",
                Font = new Font(Font, FontStyle.Bold),
                Margin = new Padding(3, 4, 3, 2),
            };

            var addLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 3,
                Margin = new Padding(0),
            };
            addLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            addLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            addLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            fromCombo = CreateKeyCombo(includeDisabled: false);
            toCombo = CreateKeyCombo(includeDisabled: true);

            addLayout.Controls.Add(CreateRowLabel("Men bosadigan tugma:"), 0, 0);
            addLayout.Controls.Add(fromCombo, 1, 0);
            addLayout.Controls.Add(CreateDetectButton(fromCombo, "Qaysi tugmani almashtirmoqchisiz?"), 2, 0);

            addLayout.Controls.Add(CreateRowLabel("U nima bo'lib ishlasin:"), 0, 1);
            addLayout.Controls.Add(toCombo, 1, 1);
            addLayout.Controls.Add(CreateDetectButton(toCombo, "U qaysi tugma bo'lib ishlasin?"), 2, 1);

            swapCheck = new CheckBox
            {
                Text = "Ikkala tugmani o'zaro almashtirish (A → B va B → A)",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 8, 3, 3),
            };
            addLayout.Controls.Add(swapCheck, 0, 2);
            addLayout.SetColumnSpan(swapCheck, 2);

            var addButton = CreateButton("+  Ro'yxatga qo'shish", OnAddClicked);
            addButton.Font = new Font(Font, FontStyle.Bold);
            addButton.Anchor = AnchorStyles.Right;
            addButton.Margin = new Padding(3, 8, 3, 3);
            addLayout.Controls.Add(addButton, 2, 2);

            // --- Mapping list ---------------------------------------------------------------
            var listCaption = new Label
            {
                AutoSize = true,
                Text = "Almashtirishlar ro'yxati:",
                Font = new Font(Font, FontStyle.Bold),
                Margin = new Padding(3, 12, 3, 4),
            };

            mappingList = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                HideSelection = false,
                MultiSelect = true,
            };
            mappingList.Columns.Add("Men bosadigan tugma");
            mappingList.Columns.Add("Endi nima bo'ladi");
            mappingList.Columns.Add("Skan-kod");
            mappingList.Resize += (s, e) => ResizeColumns();
            mappingList.SelectedIndexChanged += (s, e) => removeButton.Enabled = mappingList.SelectedItems.Count > 0;
            mappingList.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete)
                {
                    RemoveSelected();
                }
            };

            var listButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                Margin = new Padding(0, 4, 0, 0),
            };
            removeButton = CreateButton("Tanlanganni o'chirish", (s, e) => RemoveSelected());
            removeButton.Enabled = false;
            listButtons.Controls.Add(removeButton);
            listButtons.Controls.Add(CreateButton("Ro'yxatni tozalash", OnClearClicked));
            listButtons.Controls.Add(CreateButton("Profilni faylga saqlash...", OnExportClicked));
            listButtons.Controls.Add(CreateButton("Profilni fayldan ochish...", OnImportClicked));

            statusLabel = new Label
            {
                AutoSize = true,
                Margin = new Padding(3, 10, 3, 6),
            };

            // --- Save / reset ---------------------------------------------------------------
            var bottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
            };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            var resetButton = CreateButton("Asl holatga qaytarish", OnResetClicked);
            resetButton.Anchor = AnchorStyles.Left;
            resetButton.Padding = new Padding(10, 6, 10, 6);

            var saveButton = CreateButton("Saqlash va qo'llash", OnSaveClicked);
            saveButton.Anchor = AnchorStyles.Right;
            saveButton.Padding = new Padding(16, 6, 16, 6);
            saveButton.Font = new Font(Font, FontStyle.Bold);

            bottom.Controls.Add(resetButton, 0, 0);
            bottom.Controls.Add(saveButton, 1, 0);

            root.Controls.Add(infoLabel, 0, 0);
            root.Controls.Add(addCaption, 0, 1);
            root.Controls.Add(addLayout, 0, 2);
            root.Controls.Add(listCaption, 0, 3);
            root.Controls.Add(mappingList, 0, 4);
            root.Controls.Add(listButtons, 0, 5);
            root.Controls.Add(statusLabel, 0, 6);
            root.Controls.Add(bottom, 0, 7);
            Controls.Add(root);

            AcceptButton = addButton;
            ResumeLayout(false);
            PerformLayout();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            LoadFromRegistry();
            ResizeColumns();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (dirty && e.CloseReason == CloseReason.UserClosing)
            {
                var answer = MessageBox.Show(
                    this,
                    "Ro'yxatdagi o'zgarishlar hali saqlanmagan.\nSaqlamasdan chiqasizmi?",
                    AppTitle,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                {
                    e.Cancel = true;
                }
            }

            base.OnFormClosing(e);
        }

        // ---------------------------------------------------------------------------------
        // Building blocks
        // ---------------------------------------------------------------------------------

        private static ComboBox CreateKeyCombo(bool includeDisabled)
        {
            var combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                MaxDropDownItems = 20,
                Margin = new Padding(3, 4, 3, 4),
            };

            if (includeDisabled)
            {
                combo.Items.Add(new KeyInfo(KeyCatalog.Disabled, KeyCatalog.DisabledName));
            }

            foreach (var key in KeyCatalog.All)
            {
                combo.Items.Add(key);
            }

            return combo;
        }

        private static Label CreateRowLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 4, 8, 4),
            };
        }

        private static Button CreateButton(string text, EventHandler onClick)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(8, 3, 8, 3),
                UseVisualStyleBackColor = true,
            };
            button.Click += onClick;
            return button;
        }

        private Button CreateDetectButton(ComboBox target, string dialogTitle)
        {
            var button = CreateButton("Tugmani bosib aniqlash", (s, e) =>
            {
                using (var dialog = new KeyCaptureForm(dialogTitle))
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        SelectCode(target, dialog.CapturedCode);
                    }
                }
            });
            button.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            button.Margin = new Padding(3, 3, 3, 3);
            return button;
        }

        private static void SelectCode(ComboBox combo, ushort code)
        {
            foreach (var item in combo.Items)
            {
                if (item is KeyInfo key && key.Code == code)
                {
                    combo.SelectedItem = item;
                    return;
                }
            }

            // A key that is not in the catalog: add it so it can still be used.
            var extra = new KeyInfo(code, KeyCatalog.GetName(code));
            combo.Items.Insert(0, extra);
            combo.SelectedItem = extra;
        }

        private void ResizeColumns()
        {
            if (mappingList.Columns.Count < 3)
            {
                return;
            }

            var width = mappingList.ClientSize.Width;
            var codeWidth = Math.Max(90, width / 6);
            var rest = Math.Max(100, width - codeWidth - 4);
            mappingList.Columns[0].Width = rest / 2;
            mappingList.Columns[1].Width = rest - rest / 2;
            mappingList.Columns[2].Width = codeWidth;
        }

        // ---------------------------------------------------------------------------------
        // List handling
        // ---------------------------------------------------------------------------------

        private void RefreshList()
        {
            mappingList.BeginUpdate();
            mappingList.Items.Clear();
            foreach (var m in mappings)
            {
                var item = new ListViewItem(KeyCatalog.GetName(m.From)) { Tag = m };
                item.SubItems.Add(m.To == KeyCatalog.Disabled ? "[O'chirilgan]" : KeyCatalog.GetName(m.To));
                item.SubItems.Add(KeyCatalog.FormatCode(m.From) + "  →  " + KeyCatalog.FormatCode(m.To));
                if (m.To == KeyCatalog.Disabled)
                {
                    item.ForeColor = Color.Firebrick;
                }

                mappingList.Items.Add(item);
            }

            mappingList.EndUpdate();
            removeButton.Enabled = false;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (dirty)
            {
                statusLabel.ForeColor = Color.FromArgb(176, 90, 0);
                statusLabel.Text = "Ro'yxat o'zgardi, lekin hali saqlanmadi. «Saqlash va qo'llash» tugmasini bosing.";
            }
            else if (savedCount == 0)
            {
                statusLabel.ForeColor = Color.FromArgb(16, 124, 16);
                statusLabel.Text = "Klaviatura asl holatida: hech qanday almashtirish saqlanmagan.";
            }
            else
            {
                statusLabel.ForeColor = Color.FromArgb(0, 84, 166);
                statusLabel.Text = "Kompyuterda " + savedCount + " ta almashtirish saqlangan " +
                                   "(qayta ishga tushirilgandan keyin ishlaydi).";
            }
        }

        private void MarkDirty()
        {
            dirty = true;
            RefreshList();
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

        private void OnAddClicked(object sender, EventArgs e)
        {
            if (!(fromCombo.SelectedItem is KeyInfo from))
            {
                ShowWarning("Avval qaysi tugmani bosishingizni tanlang (birinchi qator).");
                return;
            }

            if (!(toCombo.SelectedItem is KeyInfo to))
            {
                ShowWarning("U nima bo'lib ishlashini tanlang (ikkinchi qator).");
                return;
            }

            if (from.Code == to.Code)
            {
                ShowWarning("Ikkala tomonda bir xil tugma tanlangan.");
                return;
            }

            if (swapCheck.Checked && to.Code == KeyCatalog.Disabled)
            {
                ShowWarning("O'chirilgan tugma bilan o'zaro almashtirib bo'lmaydi. «Ikkala tugmani o'zaro almashtirish» belgisini olib tashlang.");
                return;
            }

            var replaced = new List<string>();
            if (mappings.Any(m => m.From == from.Code))
            {
                replaced.Add(from.Name);
            }

            if (swapCheck.Checked && mappings.Any(m => m.From == to.Code))
            {
                replaced.Add(to.Name);
            }

            if (replaced.Count > 0)
            {
                var answer = MessageBox.Show(
                    this,
                    "Ro'yxatda bu tugma uchun almashtirish allaqachon bor: " + string.Join(", ", replaced) +
                    ".\nYangisi bilan almashtirilsinmi?",
                    AppTitle,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
            }

            SetOrReplace(from.Code, to.Code);
            if (swapCheck.Checked)
            {
                SetOrReplace(to.Code, from.Code);
            }

            MarkDirty();
        }

        private void RemoveSelected()
        {
            if (mappingList.SelectedItems.Count == 0)
            {
                return;
            }

            foreach (ListViewItem item in mappingList.SelectedItems)
            {
                mappings.Remove((KeyMapping)item.Tag);
            }

            MarkDirty();
        }

        private void OnClearClicked(object sender, EventArgs e)
        {
            if (mappings.Count == 0)
            {
                return;
            }

            var answer = MessageBox.Show(
                this,
                "Ro'yxatdagi barcha almashtirishlar olib tashlansinmi?\n" +
                "(Kompyuterga faqat «Saqlash va qo'llash» bosilganda yoziladi.)",
                AppTitle,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (answer == DialogResult.Yes)
            {
                mappings.Clear();
                MarkDirty();
            }
        }

        // ---------------------------------------------------------------------------------
        // Registry
        // ---------------------------------------------------------------------------------

        private void LoadFromRegistry()
        {
            mappings.Clear();
            try
            {
                mappings.AddRange(ScancodeMap.Decode(RegistryStore.Read()));
            }
            catch (FormatException ex)
            {
                ShowWarning("Kompyuterda saqlangan almashtirishlarni o'qib bo'lmadi: " + ex.Message +
                            "\n«Saqlash va qo'llash» yoki «Asl holatga qaytarish» uni qayta yozadi.");
            }
            catch (Exception ex) when (ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException)
            {
                ShowWarning("Registrni o'qib bo'lmadi: " + ex.Message);
            }

            savedCount = mappings.Count;
            dirty = false;
            RefreshList();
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
                ShowError("Saqlash uchun administrator huquqi kerak.\n\n" +
                          "Dastur faylini sichqonchaning o'ng tugmasi bilan bosing va " +
                          "«Run as administrator» (Administrator sifatida ishga tushirish) ni tanlang.");
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException)
            {
                ShowError("Saqlab bo'lmadi: " + ex.Message);
            }

            return false;
        }

        private void OnSaveClicked(object sender, EventArgs e)
        {
            if (!TryWriteRegistry(ScancodeMap.Encode(mappings)))
            {
                return;
            }

            savedCount = mappings.Count;
            dirty = false;
            UpdateStatus();

            AskRestart(mappings.Count == 0
                ? "Saqlandi. Barcha almashtirishlar o'chirildi."
                : "Saqlandi! " + mappings.Count + " ta almashtirish kompyuterga yozildi.");
        }

        private void OnResetClicked(object sender, EventArgs e)
        {
            var answer = MessageBox.Show(
                this,
                "Barcha almashtirishlar o'chiriladi va klaviatura asl (zavod) holatiga qaytadi.\n\n" +
                "Maslahat: keyin qayta tiklamoqchi bo'lsangiz, avval «Profilni faylga saqlash...» orqali " +
                "joriy ro'yxatni saqlab qo'ying.\n\nDavom etasizmi?",
                AppTitle,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                return;
            }

            if (!TryWriteRegistry(null))
            {
                return;
            }

            mappings.Clear();
            savedCount = 0;
            dirty = false;
            RefreshList();

            AskRestart("Klaviatura asl holatiga qaytarildi.");
        }

        private void AskRestart(string headline)
        {
            var answer = MessageBox.Show(
                this,
                headline + "\n\n" +
                "O'zgarishlar kompyuter qayta ishga tushirilgandan keyin kuchga kiradi.\n" +
                "Hozir qayta ishga tushirilsinmi?\n\n" +
                "(Ochiq fayllaringizni avval saqlab oling!)",
                AppTitle,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                return;
            }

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
                ShowError("Qayta ishga tushirib bo'lmadi: " + ex.Message + "\nKompyuterni o'zingiz qayta ishga tushiring.");
            }
        }

        // ---------------------------------------------------------------------------------
        // Profiles (.reg files)
        // ---------------------------------------------------------------------------------

        private void OnExportClicked(object sender, EventArgs e)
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
                    ShowError("Faylni saqlab bo'lmadi: " + ex.Message);
                    return;
                }

                MessageBox.Show(
                    this,
                    "Profil saqlandi:\n" + dialog.FileName + "\n\n" +
                    "Keyinchalik uni «Profilni fayldan ochish...» orqali yuklashingiz mumkin.",
                    AppTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private void OnImportClicked(object sender, EventArgs e)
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
                    ShowError("Bu fayl klaviatura profili emas yoki buzilgan.\n" + ex.Message);
                    return;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException)
                {
                    ShowError("Faylni ochib bo'lmadi: " + ex.Message);
                    return;
                }

                mappings.Clear();
                mappings.AddRange(loaded);
                MarkDirty();

                MessageBox.Show(
                    this,
                    "Profil yuklandi: " + loaded.Count + " ta almashtirish.\n" +
                    "Kompyuterga yozish uchun «Saqlash va qo'llash» tugmasini bosing.",
                    AppTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        // ---------------------------------------------------------------------------------

        private void ShowWarning(string text)
        {
            MessageBox.Show(this, text, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void ShowError(string text)
        {
            MessageBox.Show(this, text, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
