using System;
using System.Threading;
using System.Windows.Forms;

namespace MyProxy;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "MyProxy.SingleInstance.Mutex", out bool created);
        if (!created) return;

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.Run(new MainForm());
    }
}
