using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Windows.Forms;
using static KlaviaturaAlmashtirish.Program;

namespace KlaviaturaAlmashtirish
{
    /// <summary>
    /// The only window: an on-screen keyboard. Pick a key (mouse click or a press on the real
    /// keyboard), then pick the key it should become. «Saqlash» writes the result to Windows.
    /// </summary>
    public sealed class MainForm : Form, IMessageFilter
    {
        private const string AppTitle = "Klaviatura Almashtirish";

        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private const ushort LeftAlt = 0x38;
        private const ushort RightAlt = 0xE038;
        private const ushort F4 = 0x3E;

        private static readonly Color Back = Color.FromArgb(0xF4, 0xF5, 0xF7);
        private static readonly Color Surface = Color.White;
        private static readonly Color Line = Color.FromArgb(0xE5, 0xE7, 0xEB);
        private static readonly Color TextDark = Color.FromArgb(0x1F, 0x29, 0x37);
        private static readonly Color Muted = Color.FromArgb(0x6B, 0x72, 0x80);
        private static readonly Color Accent = Color.FromArgb(0x25, 0x63, 0xEB);
        private static readonly Color AccentHover = Color.FromArgb(0x1D, 0x4E, 0xD8);
        private static readonly Color AccentPale = Color.FromArgb(0xA8, 0xC1, 0xF7);
        private static readonly Color Success = Color.FromArgb(0x15, 0x80, 0x3D);
        private static readonly Color Warning = Color.FromArgb(0xB4, 0x53, 0x09);
        private static readonly Color StepBack = Color.FromArgb(0xEA, 0xF2, 0xFF);
        private static readonly Color StepText = Color.FromArgb(0x1E, 0x3A, 0x8A);
        private static readonly Color PendingBack = Color.FromArgb(0xFF, 0xF4, 0xDB);
        private static readonly Color PendingLine = Color.FromArgb(0xF5, 0xC2, 0x6B);
        private static readonly Color PendingText = Color.FromArgb(0x92, 0x40, 0x0E);

        private readonly List<KeyMapping> mappings = new List<KeyMapping>();
        private readonly KeyboardHook hook = new KeyboardHook();
        private readonly HashSet<ushort> held = new HashSet<ushort>();
        private readonly ToolTip toolTip = new ToolTip();
        private readonly KeyboardView keyboard;
        private readonly Label noteLabel;

        private Label activeLabel;
        private Label stepLabel;
        private Button disableButton;
        private Button restoreButton;
        private Button cancelButton;
        private CheckBox swapCheck;
        private Button saveButton;
        private Label listTitle;
        private ListView list;
        private Label statusLabel;
        private Panel pendingBar;

        private List<KeyMapping> saved = new List<KeyMapping>();
        private ushort? source;
        private bool combo;
        private bool hookActive;
        private bool pendingRestart;
        private string message;
        private Color messageColor;
        private string startupWarning;

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9.75f);
            Text = AppTitle;
            BackColor = Back;
            ForeColor = TextDark;
            StartPosition = FormStartPosition.CenterScreen;

            var area = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(Math.Min(S(1220), area.Width - S(20)), Math.Min(S(790), area.Height - S(20)));
            MinimumSize = new Size(Math.Min(S(980), area.Width), Math.Min(S(620), area.Height));

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch (Exception)
            {
                // The default icon is fine.
            }

            // Docking order: the keyboard fills whatever the top and bottom bars leave.
            keyboard = new KeyboardView
            {
                Dock = DockStyle.Fill,
                BackColor = Back,
                Padding = new Padding(S(14), S(8), S(14), S(4)),
            };
            keyboard.KeyClicked += key => ChooseKey(key.Code);
            Controls.Add(keyboard);

            noteLabel = new Label
            {
                Dock = DockStyle.Bottom,
                Height = S(24),
                Padding = new Padding(S(20), 0, S(20), 0),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                ForeColor = Muted,
                Text = "Eslatma: almashtirishlar kuchga kirgach (qayta ishga tushirilgandan keyin) almashtirilgan tugmani " +
                       "bossangiz, ekranda uning yangi vazifasi yonadi. Bunday tugmani sichqoncha bilan tanlang.",
            };
            Controls.Add(noteLabel);
            Controls.Add(BuildListPanel());
            Controls.Add(BuildStatusBar());
            Controls.Add(BuildStepBar());
            Controls.Add(BuildPendingBar());
            Controls.Add(BuildHeader());

            hook.KeyChanged += (code, down, repeat) => HandlePhysicalKey(code, down, repeat);
            Application.AddMessageFilter(this);

            UpdateActiveLabel(false);
            LoadFromRegistry(showErrors: false);
        }

        // ---------------------------------------------------------------------------------
        // Layout
        // ---------------------------------------------------------------------------------

        private Control BuildHeader()
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(64),
                BackColor = Surface,
                Padding = new Padding(S(20), S(8), S(16), S(8)),
            };
            header.Paint += (s, e) => DrawLine(e.Graphics, header, bottom: true);

            var title = new Label
            {
                AutoSize = true,
                Text = AppTitle,
                Font = new Font(Font.FontFamily, 14f, FontStyle.Bold),
                ForeColor = TextDark,
                Location = new Point(S(18), S(6)),
            };

            activeLabel = new Label
            {
                AutoSize = true,
                Font = new Font(Font.FontFamily, 9f),
                Location = new Point(S(21), S(38)),
            };

            var buttons = NewFlow(Surface, S(7));
            var resetButton = MakeButton("Asl holatga qaytarish", false, ResetToDefault);
            var discardButton = MakeButton("O'zgarishlarni bekor qilish", false, DiscardChanges);
            saveButton = MakeButton("Saqlash", true, Save);
            buttons.Controls.AddRange(new Control[] { resetButton, discardButton, saveButton });
            toolTip.SetToolTip(resetButton, "Barcha almashtirishlarni o'chiradi: klaviatura zavod holatiga qaytadi");
            toolTip.SetToolTip(discardButton, "Saqlanmagan o'zgarishlarni o'chirib, oxirgi saqlangan holatga qaytadi");
            toolTip.SetToolTip(saveButton, "O'zgarishlarni Windows'ga yozadi (qayta ishga tushirilgandan keyin ishlaydi)");

            header.Controls.Add(title);
            header.Controls.Add(activeLabel);
            header.Controls.Add(buttons);
            return header;
        }

        private Control BuildStepBar()
        {
            var bar = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(58),
                BackColor = StepBack,
                Padding = new Padding(S(20), 0, S(16), 0),
            };

            stepLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                ForeColor = StepText,
                Font = new Font(Font.FontFamily, 10.5f),
            };

            var flow = NewFlow(StepBack, S(12));
            disableButton = MakeButton("Tugmani o'chirib qo'yish", false, DisableSource);
            restoreButton = MakeButton("Asl holiga qaytarish", false, RestoreSource);
            cancelButton = MakeButton("Tanlovni bekor qilish", false, CancelSource);
            swapCheck = new CheckBox
            {
                Text = "O'zaro almashtirish (A ↔ B)",
                AutoSize = true,
                TabStop = false,
                ForeColor = StepText,
                Cursor = Cursors.Hand,
                Margin = new Padding(S(16), S(7), 0, 0),
            };
            toolTip.SetToolTip(disableButton, "Bu tugma bosilganda hech narsa bo'lmaydi");
            toolTip.SetToolTip(restoreButton, "Bu tugma yana o'z vazifasini bajaradi");
            toolTip.SetToolTip(swapCheck, "Belgilansa, ikkala tugma o'rin almashadi: A → B va B → A");
            flow.Controls.AddRange(new Control[] { disableButton, restoreButton, cancelButton, swapCheck });

            bar.Controls.Add(stepLabel);
            bar.Controls.Add(flow);
            return bar;
        }

        private Control BuildListPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = S(176),
                BackColor = Back,
                Padding = new Padding(S(20), S(2), S(20), S(10)),
            };

            var top = new Panel { Dock = DockStyle.Top, Height = S(40), BackColor = Back };
            listTitle = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font(Font.FontFamily, 10f, FontStyle.Bold),
                ForeColor = TextDark,
            };

            var files = NewFlow(Back, S(2));
            var exportButton = MakeButton("Faylga saqlash", false, ExportProfile);
            var importButton = MakeButton("Fayldan ochish", false, ImportProfile);
            toolTip.SetToolTip(exportButton, "Ro'yxatni .reg faylga yozib qo'yish (profil)");
            toolTip.SetToolTip(importButton, "Oldin saqlangan profilni yuklash");
            files.Controls.AddRange(new Control[] { exportButton, importButton });
            top.Controls.Add(listTitle);
            top.Controls.Add(files);

            list = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                MultiSelect = false,
                HideSelection = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                BorderStyle = BorderStyle.FixedSingle,
                TabStop = false,
            };
            list.Columns.Add("Siz bosadigan tugma", S(280));
            list.Columns.Add("Bosilganda nima ishlaydi", S(360));
            list.Columns.Add("Holat", S(260));
            list.MouseClick += (s, e) =>
            {
                if (list.GetItemAt(e.X, e.Y)?.Tag is ushort code)
                {
                    BeginInvoke(new Action(() => SelectSource(code)));
                }
            };

            panel.Controls.Add(list);
            panel.Controls.Add(top);
            return panel;
        }

        /// <summary>Shown while saved changes are not active yet because Windows has not restarted.</summary>
        private Control BuildPendingBar()
        {
            pendingBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(48),
                BackColor = PendingBack,
                Padding = new Padding(S(20), 0, S(16), 0),
                Visible = false,
            };
            pendingBar.Paint += (s, e) =>
            {
                using (var pen = new Pen(PendingLine))
                {
                    e.Graphics.DrawLine(pen, 0, pendingBar.Height - 1, pendingBar.Width, pendingBar.Height - 1);
                }
            };

            var text = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                ForeColor = PendingText,
                Font = new Font(Font.FontFamily, 9.75f, FontStyle.Bold),
                Text = "⚠  Saqlangan o'zgarishlar hali kuchga kirmagan. Kompyuterni qayta ishga tushiring: " +
                       "Пуск → Выключение → Перезагрузка (Restart). «Завершение работы» (Shut down) qilib yoqish yetmaydi.",
            };

            var flow = NewFlow(PendingBack, S(7));
            var restartButton = MakeButton("Hozir qayta ishga tushirish", false, ConfirmRestart);
            flow.Controls.Add(restartButton);

            pendingBar.Controls.Add(text);
            pendingBar.Controls.Add(flow);
            return pendingBar;
        }

        private Control BuildStatusBar()
        {
            var bar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = S(32),
                BackColor = Surface,
                Padding = new Padding(S(20), 0, S(20), 0),
            };
            bar.Paint += (s, e) => DrawLine(e.Graphics, bar, bottom: false);

            statusLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
            };

            bar.Controls.Add(statusLabel);
            return bar;
        }

        private static FlowLayoutPanel NewFlow(Color back, int top) => new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = back,
            Padding = new Padding(0, top, 0, 0),
        };

        private Button MakeButton(string text, bool primary, Action onClick)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(primary ? S(130) : 0, S(34)),
                Padding = new Padding(S(10), 0, S(10), 0),
                Margin = new Padding(S(8), 0, 0, 0),
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                TabStop = false,
                Cursor = Cursors.Hand,
            };
            if (primary)
            {
                button.Font = new Font(Font.FontFamily, 10f, FontStyle.Bold);
            }

            StyleButton(button, primary, true);
            button.Click += (s, e) => onClick();
            return button;
        }

        private static void StyleButton(Button button, bool primary, bool active)
        {
            if (primary)
            {
                var back = active ? Accent : AccentPale;
                button.BackColor = back;
                button.ForeColor = Color.White;
                button.FlatAppearance.BorderColor = back;
                button.FlatAppearance.MouseOverBackColor = active ? AccentHover : back;
                button.FlatAppearance.MouseDownBackColor = active ? AccentHover : back;
            }
            else
            {
                button.BackColor = Color.White;
                button.ForeColor = TextDark;
                button.FlatAppearance.BorderColor = Color.FromArgb(0xD1, 0xD5, 0xDB);
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(0xF3, 0xF4, 0xF6);
                button.FlatAppearance.MouseDownBackColor = Color.FromArgb(0xE5, 0xE7, 0xEB);
            }
        }

        private static void DrawLine(Graphics g, Control control, bool bottom)
        {
            using (var pen = new Pen(Line))
            {
                var y = bottom ? control.Height - 1 : 0;
                g.DrawLine(pen, 0, y, control.Width, y);
            }
        }

        // ---------------------------------------------------------------------------------
        // Window life cycle and the physical keyboard
        // ---------------------------------------------------------------------------------

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (startupWarning != null)
            {
                MessageBox.Show(this, startupWarning, "Saqlangan sozlamani o'qib bo'lmadi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            hookActive = hook.Install();
            UpdateActiveLabel(true);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            hook.Uninstall();
            hookActive = false;
            held.Clear();
            combo = false;
            keyboard.ClearPressed();
            UpdateActiveLabel(false);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel || !IsDirty || e.CloseReason == CloseReason.WindowsShutDown)
            {
                // On a restart the user has already been asked; a question here would block it.
                return;
            }

            var answer = MessageBox.Show(
                this,
                "Saqlanmagan o'zgarishlar bor. Chiqishdan oldin saqlansinmi?",
                AppTitle,
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel)
            {
                e.Cancel = true;
            }
            else if (answer == DialogResult.Yes)
            {
                Save();
                e.Cancel = IsDirty;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Application.RemoveMessageFilter(this);
            hook.Dispose();
            toolTip.Dispose();
            base.OnFormClosed(e);
        }

        /// <summary>
        /// Used only when the keyboard hook could not be installed: reads the key messages sent to
        /// this window instead. Keys Windows handles itself (Win, Alt+Tab) are not seen in this mode.
        /// </summary>
        public bool PreFilterMessage(ref Message m)
        {
            if (hookActive || (m.Msg != WM_KEYDOWN && m.Msg != WM_KEYUP && m.Msg != WM_SYSKEYDOWN && m.Msg != WM_SYSKEYUP))
            {
                return false;
            }

            if (ActiveForm != this)
            {
                return false;
            }

            var code = CodeFromMessage(m);
            if (code == 0)
            {
                return false;
            }

            // Auto-repeat is recognised by the held-keys set (the repeat bit of lParam is not reliable everywhere).
            HandlePhysicalKey(code, m.Msg == WM_KEYDOWN || m.Msg == WM_SYSKEYDOWN, false);
            return true;
        }

        private static ushort CodeFromMessage(Message m)
        {
            var vk = (Keys)(m.WParam.ToInt64() & 0xFFFF);
            var lParam = m.LParam.ToInt64();
            var scan = (int)((lParam >> 16) & 0xFF);
            var extended = ((lParam >> 24) & 1) != 0;

            if (!IsMono && scan != 0)
            {
                if (vk == Keys.Pause)
                {
                    return KeyboardLayout.PauseCode;
                }

                if (vk == Keys.NumLock)
                {
                    return 0xE045;
                }

                var code = (ushort)((extended ? 0xE000 : 0) | scan);
                if (KeyboardLayout.Find(code) != null || KeyCatalog.IsKnown(code))
                {
                    return code;
                }
            }

            return KeyboardLayout.FindByVirtualKey(vk)?.Code ?? 0;
        }

        /// <summary>
        /// A key counts as chosen when it is pressed and released on its own, so Alt+F4 still closes
        /// the window and holding a key down does not repeat.
        /// </summary>
        private void HandlePhysicalKey(ushort code, bool down, bool repeat)
        {
            if (code == KeyboardHook.NoScanCode)
            {
                if (down && !repeat)
                {
                    BeginInvoke(new Action(() => ShowMessage("Bu tugmani almashtirib bo'lmaydi: u Windows'ga oddiy tugma sifatida kelmaydi.", Warning)));
                }

                return;
            }

            if (code == KeyboardHook.Unsupported)
            {
                code = KeyboardLayout.PauseCode;
            }

            if (down)
            {
                if (repeat || held.Contains(code))
                {
                    return;
                }

                combo |= held.Count > 0;
                held.Add(code);
                keyboard.SetPressed(code, true);

                if (code == F4 && (held.Contains(LeftAlt) || held.Contains(RightAlt)))
                {
                    BeginInvoke(new Action(Close));
                }

                return;
            }

            if (!held.Remove(code))
            {
                return;
            }

            keyboard.SetPressed(code, false);
            var single = !combo;
            if (held.Count == 0)
            {
                combo = false;
            }

            if (single)
            {
                // Leave the hook callback quickly; Windows drops hooks that take too long.
                BeginInvoke(new Action(() => ChooseKey(code)));
            }
        }

        private void UpdateActiveLabel(bool active)
        {
            if (activeLabel == null)
            {
                return;
            }

            activeLabel.Text = active
                ? "●  Klaviatura shu oynada: bosgan tugmangiz ekranda tanlanadi (boshqa dasturlarga bormaydi)"
                : "○  Klaviaturadan foydalanish uchun shu oynani bosing";
            activeLabel.ForeColor = active ? Success : Muted;
        }

        // ---------------------------------------------------------------------------------
        // Choosing keys
        // ---------------------------------------------------------------------------------

        private void ChooseKey(ushort code)
        {
            if (IsDisposed)
            {
                return;
            }

            var key = KeyboardLayout.Find(code);
            if (key != null && !key.Enabled)
            {
                ShowMessage("Pause/Break tugmasini Windows almashtirishga ruxsat bermaydi.", Warning);
                return;
            }

            if (source == null)
            {
                SelectSource(code);
                return;
            }

            var from = source.Value;
            source = null;
            if (code == from)
            {
                // The same key again means "be yourself": back to normal.
                if (mappings.RemoveAll(m => m.From == from) > 0)
                {
                    ShowMessage("«" + KeyCatalog.GetName(from) + "» yana o'z vazifasini bajaradi. Kompyuterga yozish uchun «Saqlash» ni bosing.", Accent);
                }
                else
                {
                    RefreshUi();
                }

                return;
            }

            SetOrReplace(from, code);
            if (swapCheck.Checked)
            {
                SetOrReplace(code, from);
                ShowMessage("«" + KeyCatalog.GetName(from) + "» va «" + KeyCatalog.GetName(code) + "» o'rin almashdi. Kompyuterga yozish uchun «Saqlash» ni bosing.", Accent);
            }
            else
            {
                ShowMessage("Endi «" + KeyCatalog.GetName(from) + "» bosilsa, «" + KeyCatalog.GetName(code) + "» ishlaydi. Kompyuterga yozish uchun «Saqlash» ni bosing.", Accent);
            }
        }

        private void SelectSource(ushort code)
        {
            source = code;
            message = null;
            RefreshUi();
        }

        private void DisableSource()
        {
            if (source is ushort from)
            {
                source = null;
                SetOrReplace(from, KeyCatalog.Disabled);
                ShowMessage("«" + KeyCatalog.GetName(from) + "» o'chirib qo'yildi. Kompyuterga yozish uchun «Saqlash» ni bosing.", Accent);
            }
        }

        private void RestoreSource()
        {
            if (source is ushort from)
            {
                source = null;
                mappings.RemoveAll(m => m.From == from);
                ShowMessage("«" + KeyCatalog.GetName(from) + "» yana o'z vazifasini bajaradi. Kompyuterga yozish uchun «Saqlash» ni bosing.", Accent);
            }
        }

        private void CancelSource()
        {
            source = null;
            RefreshUi();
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

        // ---------------------------------------------------------------------------------
        // Showing the state
        // ---------------------------------------------------------------------------------

        private static Dictionary<ushort, ushort> ToDictionary(IEnumerable<KeyMapping> items)
        {
            var result = new Dictionary<ushort, ushort>();
            foreach (var item in items)
            {
                result[item.From] = item.To;
            }

            return result;
        }

        /// <summary>Keys whose mapping differs from what is saved in Windows.</summary>
        private HashSet<ushort> ChangedKeys()
        {
            var current = ToDictionary(mappings);
            var stored = ToDictionary(saved);
            var changed = new HashSet<ushort>();
            foreach (var code in current.Keys.Concat(stored.Keys))
            {
                if (!current.TryGetValue(code, out var a) || !stored.TryGetValue(code, out var b) || a != b)
                {
                    changed.Add(code);
                }
            }

            return changed;
        }

        private bool IsDirty => ChangedKeys().Count > 0;

        private void ShowMessage(string text, Color color)
        {
            message = text;
            messageColor = color;
            RefreshUi();
        }

        private void RefreshUi()
        {
            var current = ToDictionary(mappings);
            var changed = ChangedKeys();
            keyboard.SetState(current, changed, source);

            SuspendLayout();
            if (source is ushort from)
            {
                var hasTarget = current.TryGetValue(from, out var to);
                var now = hasTarget
                    ? "   (hozir: " + (to == KeyCatalog.Disabled ? "o'chirilgan" : KeyCatalog.GetName(to)) + ")"
                    : string.Empty;
                stepLabel.Text = "2-qadam.  «" + KeyCatalog.GetName(from) + "» bosilganda qaysi tugma ishlasin? O'shani tanlang (klaviaturangizda yo'q bo'lsa ham bo'ladi)." + now;
                disableButton.Visible = !(hasTarget && to == KeyCatalog.Disabled);
                restoreButton.Visible = hasTarget;
                cancelButton.Visible = true;
            }
            else
            {
                stepLabel.Text = "1-qadam.  Siz bosadigan tugmani tanlang (klaviaturangizda bor tugma): ekranda sichqoncha bilan yoki klaviaturaning o'zida bosing.";
                disableButton.Visible = false;
                restoreButton.Visible = false;
                cancelButton.Visible = false;
            }

            RefreshList(changed);
            StyleButton(saveButton, true, changed.Count > 0);
            noteLabel.Visible = saved.Count > 0;

            if (message != null)
            {
                statusLabel.Text = message;
                statusLabel.ForeColor = messageColor;
            }
            else if (changed.Count > 0)
            {
                statusLabel.Text = "Saqlanmagan o'zgarishlar bor: kompyuterga yozish uchun «Saqlash» ni bosing.";
                statusLabel.ForeColor = Warning;
            }
            else if (saved.Count == 0)
            {
                statusLabel.Text = "Klaviatura asl holatida: hech qanday tugma almashtirilmagan.";
                statusLabel.ForeColor = Success;
            }
            else
            {
                statusLabel.Text = "Saqlangan: " + saved.Count + " ta almashtirish. Ular kompyuter qayta ishga tushirilgandan keyin ishlaydi.";
                statusLabel.ForeColor = Muted;
            }

            pendingBar.Visible = pendingRestart;
            ResumeLayout(true);
        }

        private void RefreshList(HashSet<ushort> changed)
        {
            list.BeginUpdate();
            list.Items.Clear();

            foreach (var mapping in mappings)
            {
                var item = new ListViewItem(KeyCatalog.GetName(mapping.From)) { Tag = mapping.From, UseItemStyleForSubItems = false };
                item.SubItems.Add(mapping.To == KeyCatalog.Disabled ? "O'chirilgan (hech narsa qilmaydi)" : KeyCatalog.GetName(mapping.To));
                var isNew = changed.Contains(mapping.From);
                item.SubItems.Add(isNew ? "Yangi, hali saqlanmagan" : "Saqlangan").ForeColor = isNew ? Warning : Success;
                item.Selected = source == mapping.From;
                list.Items.Add(item);
            }

            foreach (var removed in saved.Where(s => mappings.All(m => m.From != s.From)))
            {
                var item = new ListViewItem(KeyCatalog.GetName(removed.From)) { Tag = removed.From, UseItemStyleForSubItems = false };
                item.SubItems.Add("O'z vazifasiga qaytadi");
                item.SubItems.Add("Olib tashlandi, hali saqlanmagan").ForeColor = Warning;
                item.Selected = source == removed.From;
                list.Items.Add(item);
            }

            list.EndUpdate();
            listTitle.Text = mappings.Count == 0
                ? "Almashtirishlar ro'yxati: hozircha bo'sh"
                : "Almashtirishlar ro'yxati: " + mappings.Count + " ta";
        }

        // ---------------------------------------------------------------------------------
        // Windows registry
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
                warning = ex.Message + "\n«Saqlash» yoki «Asl holatga qaytarish» uni qayta yozadi.";
            }
            catch (Exception ex) when (ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException)
            {
                warning = "Registrni o'qib bo'lmadi: " + ex.Message;
            }

            mappings.Clear();
            mappings.AddRange(loaded);
            saved = loaded.ToList();
            source = null;
            pendingRestart |= RegistryStore.IsRestartPending() == true;
            RefreshUi();

            if (warning != null)
            {
                if (showErrors)
                {
                    MessageBox.Show(this, warning, "Saqlangan sozlamani o'qib bo'lmadi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                startupWarning = null;
                return true;
            }
            catch (Exception ex) when (ex is SecurityException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(
                    this,
                    "Administrator huquqi kerak.\n\nDastur faylini sichqonchaning o'ng tugmasi bilan bosing va " +
                    "«Run as administrator» (Administrator sifatida ishga tushirish) ni tanlang.",
                    "Saqlab bo'lmadi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException)
            {
                MessageBox.Show(this, ex.Message, "Saqlab bo'lmadi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return false;
        }

        private void Save()
        {
            if (!IsDirty)
            {
                ShowMessage("Saqlanadigan yangi o'zgarish yo'q.", Muted);
                return;
            }

            source = null;
            if (!TryWriteRegistry(ScancodeMap.Encode(mappings)))
            {
                RefreshUi();
                return;
            }

            saved = mappings.ToList();
            pendingRestart = true;
            var headline = mappings.Count == 0 ? "Saqlandi: barcha almashtirishlar o'chirildi." : "Saqlandi: " + mappings.Count + " ta almashtirish.";
            ShowMessage(headline + " Kompyuter qayta ishga tushirilgandan keyin kuchga kiradi.", Success);
            OfferRestart(headline);
        }

        private void ResetToDefault()
        {
            if (saved.Count == 0 && mappings.Count == 0 && startupWarning == null)
            {
                ShowMessage("Klaviatura allaqachon asl holatida.", Success);
                return;
            }

            if (MessageBox.Show(
                    this,
                    "Barcha almashtirishlar o'chiriladi va klaviatura zavod holatiga qaytadi.\n\nDavom etilsinmi?",
                    "Asl holatga qaytarish",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }

            var hadSaved = saved.Count > 0;
            if (!TryWriteRegistry(null))
            {
                return;
            }

            mappings.Clear();
            saved = new List<KeyMapping>();
            source = null;
            pendingRestart |= hadSaved;
            ShowMessage(
                hadSaved
                    ? "Klaviatura asl holatiga qaytarildi. Kompyuter qayta ishga tushirilgandan keyin kuchga kiradi."
                    : "Klaviatura asl holatida.",
                Success);
            if (hadSaved)
            {
                OfferRestart("Klaviatura asl holatiga qaytarildi.");
            }
        }

        private void DiscardChanges()
        {
            if (!IsDirty)
            {
                ShowMessage("Bekor qiladigan o'zgarish yo'q.", Muted);
                return;
            }

            if (MessageBox.Show(
                    this,
                    "Saqlanmagan o'zgarishlar o'chiriladi va oxirgi saqlangan holat qaytadi.\n\nDavom etilsinmi?",
                    "O'zgarishlarni bekor qilish",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                LoadFromRegistry(showErrors: true);
                ShowMessage("O'zgarishlar bekor qilindi.", Muted);
            }
        }

        private void OfferRestart(string headline)
        {
            if (MessageBox.Show(
                    this,
                    headline + "\n\n" +
                    "O'zgarishlar kompyuter qayta ishga tushirilgandan keyin kuchga kiradi.\n\n" +
                    "Muhim: «Перезагрузка» (Restart) ni tanlang. «Завершение работы» (Shut down) qilib qayta yoqish " +
                    "yetmaydi: Windows tez ishga tushganda klaviatura sozlamasini qayta o'qimaydi.\n\n" +
                    "Kompyuter hozir qayta ishga tushirilsinmi? (Ochiq fayllaringizni avval saqlab oling.)",
                    AppTitle,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                Restart();
            }
        }

        private void ConfirmRestart()
        {
            if (MessageBox.Show(
                    this,
                    "Kompyuter hozir qayta ishga tushirilsinmi?\n\nOchiq fayllaringizni avval saqlab oling!",
                    "Qayta ishga tushirish",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                Restart();
            }
        }

        /// <summary>A full restart (not a Fast Startup shutdown), so the keyboard driver reads the new value.</summary>
        private void Restart()
        {
            if (IsDirty && MessageBox.Show(
                    this,
                    "Saqlanmagan o'zgarishlar bor va ular yo'qoladi. Baribir qayta ishga tushirilsinmi?",
                    AppTitle,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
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
                MessageBox.Show(this, ex.Message + "\nKompyuterni o'zingiz qayta ishga tushiring: Пуск → Выключение → Перезагрузка.", "Qayta ishga tushirib bo'lmadi", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    MessageBox.Show(this, ex.Message, "Faylni saqlab bo'lmadi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                ShowMessage("Profil saqlandi: " + dialog.FileName, Success);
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
                    MessageBox.Show(this, ex.Message, "Bu fayl klaviatura profili emas", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException)
                {
                    MessageBox.Show(this, ex.Message, "Faylni ochib bo'lmadi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                mappings.Clear();
                mappings.AddRange(loaded);
                source = null;
                ShowMessage("Fayldan " + loaded.Count + " ta almashtirish yuklandi. Kompyuterga yozish uchun «Saqlash» ni bosing.", Accent);
            }
        }
    }
}
