using System;
using System.Windows.Forms;
using CurrencyConverter.Forms;
using CurrencyConverter.Services;

namespace CurrencyConverter
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK || !login.IsAuthenticated)
                    return;
            }

            IExchangeRateService service = new ExchangeRateService();
            Application.Run(new MainForm(service));
        }
    }
}