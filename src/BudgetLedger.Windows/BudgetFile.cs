using System.IO;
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

    public void Add(string lines) => Replace(Read() + lines);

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
