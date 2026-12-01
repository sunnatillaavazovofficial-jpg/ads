using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KlaviaturaAlmashtirish.Ui;

namespace KlaviaturaAlmashtirish
{
    /// <summary>
    /// Small dialog that waits for one key press and reports its scan code.
    /// Uses a low-level keyboard hook so that every key (Win, Alt, Tab, Esc, Print Screen...)
    /// can be detected, and swallows the press so it does not trigger anything else.
    /// </summary>
    internal sealed class KeyCaptureForm : DarkForm
    {
        private const ushort Ignore = 0xFFFF;
        private const ushort Unsupported = 0xFFFE;

        private readonly NativeMethods.LowLevelKeyboardProc hookProc;
        private readonly string heading;
        private string prompt = "Kerakli tugmani klaviaturada bosing...";
        private Color promptColor = Theme.Text;
        private string detail = "Istalgan tugma ishlaydi: Win, Alt, Esc, Caps Lock va boshqalar.\nFn tugmasini aniqlab ham, almashtirib ham bo'lmaydi.";
        private Color detailColor = Theme.TextMuted;
        private bool captured;
        private IntPtr hook = IntPtr.Zero;
        private bool hasCaptured;
        private bool finishing;

        public KeyCaptureForm(string title)
        {
            hookProc = HookCallback;
            heading = title;
            ClientSize = new Size(Theme.S(540), Theme.S(340));

            // Esc must stay detectable, so there is deliberately no CancelButton shortcut.
            var cancelButton = new PillButton("Bekor qilish", IconKind.None, PillStyle.Secondary) { DialogResult = DialogResult.Cancel, TabStop = false };
            cancelButton.FitToContent(Theme.S(150));
            cancelButton.Location = new Point((ClientSize.Width - cancelButton.Width) / 2, ClientSize.Height - Theme.S(24) - cancelButton.Height);
            Controls.Add(cancelButton);
        }

        public override void PaintBackgroundLayer(Graphics g)
        {
            base.PaintBackgroundLayer(g);
            Theme.FillGlow(g, new PointF(ClientSize.Width / 2f, Theme.SF(84)), Theme.SF(230), Theme.SF(130), Color.FromArgb(captured ? 70 : 110, captured ? Theme.Success : Theme.AccentGlow));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Prepare(g);
            var w = ClientSize.Width;
            var pad = Theme.SF(24);

            Theme.DrawText(g, heading, Theme.Caption, Theme.TextMuted, new RectangleF(pad, Theme.SF(18), w - pad * 2, Theme.SF(20)), StringAlignment.Center);

            var d = Theme.SF(78);
            var circle = new RectangleF((w - d) / 2f, Theme.SF(46), d, d);
            using (var brush = new SolidBrush(captured ? Color.FromArgb(220, 46, 160, 98) : Theme.Accent))
            {
                g.FillEllipse(brush, circle);
            }

            var icon = d * 0.5f;
            Icons.Draw(g, captured ? IconKind.Check : IconKind.Keyboard, new RectangleF(circle.X + (d - icon) / 2f, circle.Y + (d - icon) / 2f, icon, icon), Color.White, 1.9f);

            Theme.DrawText(g, prompt, Theme.PageTitle, promptColor, new RectangleF(pad, circle.Bottom + Theme.SF(16), w - pad * 2, Theme.SF(64)), StringAlignment.Center, StringAlignment.Near, wrap: true);
            Theme.DrawText(g, detail, Theme.BodySmall, detailColor, new RectangleF(pad, circle.Bottom + Theme.SF(72), w - pad * 2, Theme.SF(60)), StringAlignment.Center, StringAlignment.Near, wrap: true);
        }

        /// <summary>Scan code of the pressed key (valid when the dialog returns OK).</summary>
        public ushort CapturedCode { get; private set; }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                hook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, hookProc, NativeMethods.GetModuleHandle(null), 0);
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                hook = IntPtr.Zero;
            }

            if (hook == IntPtr.Zero)
            {
                DarkDialog.Info(this, "Klaviaturani kuzatib bo'lmadi", "Iltimos, tugmani «Ro'yxatdan tanlash» orqali tanlang.", DialogKind.Warning);
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            RemoveHook();
            base.OnFormClosed(e);
        }

        private void RemoveHook()
        {
            if (hook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(hook);
                hook = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode < 0 || finishing)
            {
                return NativeMethods.CallNextHookEx(hook, nCode, wParam, lParam);
            }

            var data = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));
            if ((data.flags & NativeMethods.LLKHF_INJECTED) != 0)
            {
                // Generated by software, not a real key press.
                return NativeMethods.CallNextHookEx(hook, nCode, wParam, lParam);
            }

            var message = wParam.ToInt32();
            var isDown = message == NativeMethods.WM_KEYDOWN || message == NativeMethods.WM_SYSKEYDOWN;
            var isUp = message == NativeMethods.WM_KEYUP || message == NativeMethods.WM_SYSKEYUP;

            if (!hasCaptured)
            {
                if (!isDown)
                {
                    // Release of a key that was already held when the dialog opened.
                    return NativeMethods.CallNextHookEx(hook, nCode, wParam, lParam);
                }

                var code = ToScanCode(data);
                if (code == Ignore)
                {
                    return (IntPtr)1;
                }

                if (code == Unsupported)
                {
                    BeginInvoke((Action)ShowUnsupported);
                    return (IntPtr)1;
                }

                hasCaptured = true;
                CapturedCode = code;
                BeginInvoke((Action)ShowCaptured);
                return (IntPtr)1;
            }

            if (isUp)
            {
                // Close once the key is released, so the release is swallowed too.
                finishing = true;
                BeginInvoke((Action)Finish);
            }

            return (IntPtr)1;
        }

        private static ushort ToScanCode(NativeMethods.KBDLLHOOKSTRUCT data)
        {
            var extended = (data.flags & NativeMethods.LLKHF_EXTENDED) != 0;
            var scan = data.scanCode;

            if (data.vkCode == NativeMethods.VK_UNASSIGNED)
            {
                return Ignore;
            }

            // "Fake" shift that some keyboards send before arrow/navigation keys.
            if (extended && scan == 0x2A)
            {
                return Ignore;
            }

            if (data.vkCode == NativeMethods.VK_LSHIFT)
            {
                return 0x002A;
            }

            if (data.vkCode == NativeMethods.VK_RSHIFT)
            {
                return 0x0036;
            }

            if (data.vkCode == NativeMethods.VK_NUMLOCK)
            {
                return 0xE045;
            }

            // Pause/Break uses a special E1 prefix that the Scancode Map cannot express.
            if (data.vkCode == NativeMethods.VK_PAUSE || scan == 0 || scan > 0xFF)
            {
                return Unsupported;
            }

            return (ushort)((extended ? 0xE000u : 0u) | scan);
        }

        private void ShowCaptured()
        {
            captured = true;
            prompt = "Aniqlandi: " + KeyCatalog.GetName(CapturedCode);
            promptColor = Theme.Success;
            detail = "Tugmani qo'yib yuboring.";
            detailColor = Theme.TextMuted;
            Invalidate();
        }

        private void ShowUnsupported()
        {
            detail = "Bu tugmani (masalan, Pause/Break) almashtirib bo'lmaydi. Boshqa tugmani bosing.";
            detailColor = Theme.Danger;
            Invalidate();
        }

        private void Finish()
        {
            RemoveHook();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
