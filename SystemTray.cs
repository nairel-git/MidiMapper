using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ShinkaShell.Core
{
    public static class SystemTray
    {
        private static NotifyIcon? _trayIcon;

        public static void InitializeTrayIcon()
        {
                _trayIcon = new NotifyIcon
                {
                    Icon = new Icon("./Resources/icon.ico"),
                    Visible = true,
                    Text = "ShinkaShell"
                };

                var contextMenu = new ContextMenuStrip();
                contextMenu.Items.Add("Exit", null, OnExitClicked);

                _trayIcon.ContextMenuStrip = contextMenu;
        }

        private static void OnExitClicked(object? sender, EventArgs e)
        {   
            _trayIcon?.Dispose();
            Application.Exit();
            Environment.Exit(0);
        }
    }
}