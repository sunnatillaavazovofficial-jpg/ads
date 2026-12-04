using System;
using System.Drawing;
using System.Windows.Forms;

namespace KlaviaturaAlmashtirish
{
    internal static class Program
    {
        /// <summary>True when running under Mono (used only for previews on Linux).</summary>
        internal static readonly bool IsMono = Type.GetType("Mono.Runtime") != null;

        /// <summary>Screen scale: 1 at 100 %, 1.5 at 150 % and so on.</summary>
        internal static float Scale { get; private set; } = 1f;

        /// <summary>Converts a size in pixels at 100 % to the current screen scale.</summary>
        internal static int S(int pixels) => (int)Math.Round(pixels * Scale);

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ShowCrash(e.Exception);

            try
            {
                using (var g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    Scale = Math.Max(1f, g.DpiX / 96f);
                }
            }
            catch (Exception)
            {
                Scale = 1f;
            }

            Application.Run(new MainForm());
        }

        private static void ShowCrash(Exception ex)
        {
            Console.Error.WriteLine(ex);
            MessageBox.Show(ex.Message, "Kutilmagan xato yuz berdi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
