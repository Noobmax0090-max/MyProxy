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
        // интерфейс нарисован в точных пикселях, поэтому масштабированием занимается сама Windows
        Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
        Application.Run(new MainForm());
    }
}
