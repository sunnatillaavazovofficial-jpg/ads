using System;
using System.Drawing;
using System.Windows.Forms;
using KlaviaturaAlmashtirish.Ui;

namespace KlaviaturaAlmashtirish
{
    internal static class Program
    {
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
                    Theme.Scale = Math.Max(1f, g.DpiX / 96f);
                }
            }
            catch (Exception)
            {
                Theme.Scale = 1f;
            }

            Application.Run(new MainForm());
        }

        private static void ShowCrash(Exception ex)
        {
            Console.Error.WriteLine(ex);
            DarkDialog.Info(null, "Kutilmagan xato yuz berdi", ex.Message, DialogKind.Error);
        }
    }
}
