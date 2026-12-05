using System.Windows.Forms;
using FinanceApp.Host.Desktop;

namespace FinanceApp.Host.Desktop.Windows;

public sealed class WindowsNotifyTray : ITray
{
    private readonly Control _gate = new();
    private NotifyIcon? _icon;

    public void Show(string title)
    {
        _ = _gate.Handle;
        if (_gate.InvokeRequired)
        {
            _gate.BeginInvoke(() => Show(title));
            return;
        }

        var text = title.Length <= 63 ? title : title[..63];
        if (_icon is null)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Exit", null, (_, _) => Application.Exit());
            _icon = new NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Application,
                Visible = true,
                Text = text,
                ContextMenuStrip = menu
            };
            return;
        }

        _icon.Text = text;
    }
}
