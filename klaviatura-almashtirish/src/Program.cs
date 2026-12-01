using System;
using System.Windows.Forms;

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

            Application.Run(new MainForm());
        }

        private static void ShowCrash(Exception ex)
        {
            MessageBox.Show(
                "Kutilmagan xato yuz berdi:\n\n" + ex.Message,
                "Klaviatura tugmalarini almashtirish",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
