using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Messenger.Configuration;

internal static partial class XimHistoryFiles
{
    internal const long MaxLogBytes = 32 * 1024 * 1024;
    internal const long MaxImportBytes = 128 * 1024 * 1024;
    internal record Line(string Text, DateTimeOffset Time, bool Imported);

    [GeneratedRegex(@"^(?<player>[\p{L}\p{M}'-]+(?: [\p{L}\p{M}'-]+)+)@(?<world>[\p{L}\p{M}]+)$")]
    private static partial Regex DirectMessageFile();

    internal static bool TryDirectMessageName(string stem, out string player, out string world)
    {
        player = world = "";
        if(string.IsNullOrEmpty(stem) || stem.Length > 120) return false;
        var match = DirectMessageFile().Match(stem);
        if(!match.Success) return false;
        player = match.Groups["player"].Value;
        world = match.Groups["world"].Value;
        return true;
    }

    internal static bool TryLine(string text, bool imported, out Line line)
    {
        line = null;
        if(text.Length is < 30 or > 16384 || text[0] != '[') return false;
        var end = text.IndexOf(']');
        if(end < 2 || !DateTimeOffset.TryParseExact(text.AsSpan(1, end - 1), "yyyy.MM.dd HH:mm:ss zzz",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)) return false;
        var body = text.AsSpan(end + 1);
        if(!body.StartsWith(" From ", StringComparison.Ordinal) && !body.StartsWith(" System: ", StringComparison.Ordinal))
            return false;
        line = new(text, time, imported);
        return true;
    }

    // Keep the largest number of identical lines present in any one file. This
    // preserves real repeated tells without duplicating an overlapping import.
    internal static List<Line> Merge(params IEnumerable<Line>[] sources)
    {
        var merged = new List<Line>();
        var mostSeen = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach(var source in sources)
        {
            var seen = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach(var line in source)
            {
                var count = seen.GetValueOrDefault(line.Text) + 1;
                seen[line.Text] = count;
                if(count <= mostSeen.GetValueOrDefault(line.Text)) continue;
                mostSeen[line.Text] = count;
                merged.Add(line);
            }
        }
        // OrderBy is stable for multiple messages stamped in the same second.
        return merged.OrderBy(x => x.Time).ToList();
    }

    internal static List<Line> Read(string path, bool imported, int tailBytes = 0)
    {
        var result = new List<Line>();
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if(tailBytes == 0 && stream.Length > MaxLogBytes)
            throw new InvalidDataException("Chat log exceeds the supported size.");
        var seek = tailBytes > 0 && stream.Length > tailBytes;
        if(seek) stream.Seek(-tailBytes, SeekOrigin.End);
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        if(seek) reader.ReadLine(); // A partial record is not a message.
        string text;
        while((text = reader.ReadLine()) != null)
            if(TryLine(text, imported, out var line)) result.Add(line);
        return result;
    }

    internal static int CopyIntoArchive(string source, string destination)
    {
        if(string.Equals(Path.GetFullPath(source), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
            throw new IOException("Source and archive are the same file.");
        if((File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Linked chat logs are not imported.");
        var incoming = Read(source, true);
        if(incoming.Count == 0) return 0;
        var existing = new List<Line>();
        if(File.Exists(destination))
        {
            if((File.GetAttributes(destination) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Linked archive logs are not changed.");
            existing = Read(destination, true);
        }
        var merged = Merge(existing, incoming);
        var added = merged.Count - existing.Count;
        if(added <= 0) return 0;

        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using(var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using var writer = new StreamWriter(stream, new UTF8Encoding(false));
                foreach(var line in merged) writer.WriteLine(line.Text);
                writer.Flush();
                if(stream.Length > MaxLogBytes)
                    throw new InvalidDataException("Merged chat log exceeds the supported size.");
            }
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            if(File.Exists(temporary)) File.Delete(temporary);
        }
        return added;
    }
}
