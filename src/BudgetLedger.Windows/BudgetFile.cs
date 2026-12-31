using System.Runtime.InteropServices;
using System.Text;

namespace BudgetLedger.Windows;

/// <summary>
/// The whole budget in one file: every saved event, one a line, oldest first. The pages call this instead of the
/// browser's database (see web/src/windowsFile.ts).
/// </summary>
/// <param name="path">Where the file is.</param>
[ComVisible(true)]
public sealed class BudgetFile(string path)
{
    public string Read() => File.Exists(path) ? File.ReadAllText(path) : "";

    /// <summary>The pages ask for this before everything they do, and handing them the whole file each time would be slow.</summary>
    /// <returns>The newest line, or nothing when there is no budget yet.</returns>
    public string LastLine() => File.Exists(path) ? File.ReadLines(path).LastOrDefault("") : "";

    /// <summary>Saves new events. Only they are written, so that saving stays fast.</summary>
    /// <param name="lines">The new events.</param>
    public void Add(string lines) => Replace(lines);

    /// <summary>Writes a new file next to the old one and then swaps them, so that a power cut leaves one of the two whole.</summary>
    /// <param name="lines">What the file should hold.</param>
    public void Replace(string lines)
    {
        var fresh = path + ".new";

        using (var file = File.Create(fresh))
        {
            file.Write(Encoding.UTF8.GetBytes(lines));
            file.Flush(flushToDisk: true);
        }

        File.Move(fresh, path, overwrite: true);
    }
}
