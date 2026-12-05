using System.Windows.Forms;
using FinanceApp.Host.Desktop;

namespace FinanceApp.Host.Desktop.Windows;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var tray = new WindowsNotifyTray();
        tray.Show("Household ledger");
        _ = Task.Run(() => WorkerHost.RunBatchAsync(tray, CancellationToken.None));
        Application.Run(new ApplicationContext());
    }
}
