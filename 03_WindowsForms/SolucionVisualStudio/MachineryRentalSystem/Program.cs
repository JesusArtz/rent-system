using System;
using System.Windows.Forms;
using MachineryRentalSystem.Forms.Auth;
using MachineryRentalSystem.Services;

namespace MachineryRentalSystem
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using var loginForm = new FrmLogin();
            if (loginForm.ShowDialog() == DialogResult.OK || SessionContext.IsAuthenticated)
            {
                using var dashboard = new FrmMainDashboard();
                Application.Run(dashboard);
            }
        }
    }
}
