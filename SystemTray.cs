using System;
using System.Drawing;
using System.Windows.Forms;

public static class SystemTray
{
    private static NotifyIcon _trayIcon;
    private static Form _mainForm;

    public static void InitializeTrayIcon(Form form)
    {
        _mainForm = form;

        // Try to load icon, fallback to system icon if file missing

        _trayIcon = new NotifyIcon
        {
            Icon = new Icon("./Resources/icon.ico"),
            Visible = true,
            Text = "MidiToKeyboard"
        };

        var contextMenu = new ContextMenuStrip();
        // Add "Show" option
        contextMenu.Items.Add("Show", null, (s, e) => ShowForm());
        // Add "Exit" option
        contextMenu.Items.Add("Exit", null, OnExitClicked);

        _trayIcon.ContextMenuStrip = contextMenu;

        // Double click tray icon to show app
        _trayIcon.DoubleClick += (s, e) => ShowForm();
    }

    private static void ShowForm()
    {
        if (_mainForm != null)
        {
            _mainForm.Show();
            _mainForm.WindowState = FormWindowState.Normal;
            _mainForm.Activate();
        }
    }

    private static void OnExitClicked(object sender, EventArgs e)
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Application.Exit();
        Environment.Exit(0);
    }
}