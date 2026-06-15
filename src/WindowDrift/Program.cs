using WindowDrift.Services;

namespace WindowDrift;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using Mutex singleInstance = new(true, "WindowDrift.SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "Window Drift is already running in the system tray.",
                "Window Drift",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
