using System.Diagnostics;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace BudgetLedger.Windows;

/// <summary>
/// Shows the pages with WebView2, the part of Microsoft Edge that comes with Windows, from the files that came with the app.
/// </summary>
internal sealed class AppWindow : Window
{
    /// <summary>No website can have this name, because ".example" is reserved.</summary>
    private const string _site = "https://budget-ledger.example/";

    /// <summary>Opens at the size of a phone, which is what the pages are made for.</summary>
    /// <param name="folder">Where the budget is kept.</param>
    public AppWindow(string folder)
    {
        Title = "Budget Ledger";
        using (var icon = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "icon-150.png")))
        {
            Icon = BitmapFrame.Create(icon, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        }

        Width = 480;
        Height = Math.Min(900, SystemParameters.WorkArea.Height);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Loaded += async (_, _) =>
        {
            try
            {
                await ShowPagesAsync(folder);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                // Only on a few computers with Windows 10.
                MessageBox.Show("Budget Ledger needs WebView2, a free part of Microsoft Edge that this computer doesn't have. Microsoft's page for it opens next.", Title);
                OpensElsewhere("https://developer.microsoft.com/microsoft-edge/webview2/");
                Close();
            }
        };
    }

    private async Task ShowPagesAsync(string folder)
    {
        var pages = new WebView2();
        Content = pages;
        // Otherwise Microsoft gets part of the app's memory when a page crashes.
        var options = new CoreWebView2EnvironmentOptions { IsCustomCrashReportingEnabled = true };
        await pages.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(null, Path.Combine(folder, "Browser"), options));

        var browser = pages.CoreWebView2;
        // Otherwise Microsoft gets the addresses of pages, to check that they are safe. These pages came with the app.
        browser.Settings.IsReputationCheckingRequired = false;
        browser.Settings.IsGeneralAutofillEnabled = false;
        // Otherwise pointing at a link shows its address, which looks like a website's.
        browser.Settings.IsStatusBarEnabled = false;
        browser.SetVirtualHostNameToFolderMapping(new Uri(_site).Host, Path.Combine(AppContext.BaseDirectory, "pages"), CoreWebView2HostResourceAccessKind.Deny);
        browser.AddHostObjectToScript("budgetFile", new BudgetFile(Path.Combine(folder, "budget.txt")));
        browser.NavigationStarting += (_, page) => page.Cancel = OpensElsewhere(page.Uri);
        browser.NewWindowRequested += (_, page) =>
        {
            // Never a second window: it couldn't reach the budget.
            page.Handled = true;
            OpensElsewhere(page.Uri);
        };
        browser.Navigate(_site + "index.html");
    }

    /// <summary>Links to websites open in the person's own browser, so that this window only ever shows the app.</summary>
    /// <param name="address">Where a page wants to go.</param>
    /// <returns>Whether it is outside the app.</returns>
    private static bool OpensElsewhere(string address)
    {
        if (address.StartsWith(_site, StringComparison.Ordinal))
        {
            return false;
        }

        if (address.StartsWith("https://", StringComparison.Ordinal))
        {
            Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose();
        }

        return true;
    }
}
