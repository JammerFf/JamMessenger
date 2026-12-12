using System;
using System.IO;
using System.Linq;
using Messenger.Configuration;

internal static class XimHistoryTests
{
    internal static void Run()
    {
        const string old = "[2026.01.01 08:00:00 +00:00] From Sample Player@Omega: old";
        const string shared = "[2026.01.01 09:00:00 +00:00] From Sample Player@Omega: repeated";
        const string latest = "[2026.01.01 12:00:00 +01:00] From Sample Player@Omega: new";
        Check(XimHistoryFiles.TryDirectMessageName("Sample Player@Omega", out var who, out var world)
            && who == "Sample Player" && world == "Omega");
        Check(!XimHistoryFiles.TryDirectMessageName("../Sample Player@Omega", out _, out _));
        Check(!XimHistoryFiles.TryDirectMessageName("Sample Player@Omega@Omega", out _, out _));
        Check(!XimHistoryFiles.TryLine("not a chat record", true, out _));

        var root = Path.Combine(Path.GetTempPath(), "JamMessengerHistoryTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var source = Path.Combine(root, "source.txt");
        var archive = Path.Combine(root, "archive.txt");
        var active = Path.Combine(root, "active.txt");
        try
        {
            File.WriteAllLines(source, [shared, old, shared, "non-chat text"]);
            File.WriteAllLines(active, [shared, latest]);
            var beforeSource = File.ReadAllText(source);
            var beforeActive = File.ReadAllText(active);
            Check(XimHistoryFiles.CopyIntoArchive(source, archive) == 3);
            Check(XimHistoryFiles.CopyIntoArchive(source, archive) == 0);
            Check(File.ReadAllText(source) == beforeSource && File.ReadAllText(active) == beforeActive);
            Check(File.ReadAllLines(archive).SequenceEqual([old, shared, shared]));
            var merged = XimHistoryFiles.Merge(XimHistoryFiles.Read(active, false), XimHistoryFiles.Read(archive, true));
            Check(merged.Select(x => x.Text).SequenceEqual([old, shared, shared, latest]));
            Check(merged[0].Imported && !merged[1].Imported && merged[2].Imported && !merged[3].Imported);
            File.WriteAllLines(source, [latest]);
            Check(XimHistoryFiles.CopyIntoArchive(source, archive) == 1);
            Check(File.ReadAllLines(archive).SequenceEqual([old, shared, shared, latest]));
            try { XimHistoryFiles.CopyIntoArchive(source, source); throw new Exception("Source overwrite allowed."); }
            catch(IOException) { }
            Check(File.ReadAllLines(source).SequenceEqual([latest]));
        }
        finally
        {
            File.Delete(source);
            File.Delete(archive);
            File.Delete(active);
            Directory.Delete(root);
        }
        Console.WriteLine("XIM history fixture checks passed.");
    }

    private static void Check(bool success)
    {
        if(!success) throw new Exception("XIM history fixture check failed.");
    }
}
