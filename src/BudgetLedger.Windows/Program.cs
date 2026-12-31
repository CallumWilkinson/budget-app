using System.Windows;

namespace BudgetLedger.Windows;

/// <summary>
/// The app as a Windows program: a window that shows the same pages as the browser edition, without a server.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var isOpen = new Mutex(initiallyOwned: true, "BudgetLedger", out var isFirst);

        if (!isFirst)
        {
            // Two windows would overwrite each other's budget.
            MessageBox.Show("Budget Ledger is already open.", "Budget Ledger");

            return;
        }

        var folder = Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA")!, "Budget Ledger");
        var app = new Application();
        app.DispatcherUnhandledException += (_, problem) =>
        {
            // Otherwise the window would just disappear, and Windows could send Microsoft part of the app's memory.
            MessageBox.Show($"Something went wrong, so Budget Ledger has to close. What you saved is still on this computer.\n\n{problem.Exception.Message}", "Budget Ledger");
            problem.Handled = true;
            app.Shutdown();
        };
        app.Startup += (_, _) =>
        {
            Directory.CreateDirectory(folder);
            new AppWindow(folder).Show();
        };
        app.Run();
    }
}
