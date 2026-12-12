using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using ECommons.ExcelServices;

namespace Messenger.Configuration;

internal static class XimHistoryImport
{
    private static string ArchiveRoot => Path.Combine(Svc.PluginInterface.GetPluginConfigDirectory(), "ImportedXimHistory");

    private static string CharacterArchive(string player)
        => Path.Combine(ArchiveRoot, "Characters", player);

    internal static string[] ArchiveFolders(string player)
        => XimHistoryFiles.TryDirectMessageName(player, out _, out _)
            ? [Path.Combine(ArchiveRoot, "Shared"), CharacterArchive(player)]
            : [Path.Combine(ArchiveRoot, "Shared")];

    internal static IEnumerable<string> HistoryFiles(string active, string[] archives)
    {
        foreach(var directory in archives.Prepend(active))
        {
            if(!Directory.Exists(directory)) continue;
            foreach(var file in Directory.EnumerateFiles(directory, "*.txt", SearchOption.TopDirectoryOnly))
                yield return file;
        }
    }

    internal static Task<string> Start(string player)
    {
        var root = Directory.GetParent(Svc.PluginInterface.GetPluginConfigDirectory())?.FullName;
        var archiveRoot = ArchiveRoot;
        var worlds = Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.World>()
            .Select(x => x.Name.ToString()).Where(x => x.Length != 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Task.Run(() => Import(root, archiveRoot, player, worlds));
    }

    private static string Import(string root, string archiveRoot, string player, HashSet<string> worlds)
    {
        try
        {
            if(root == null) return "Could not locate the Dalamud settings folder.";
            var source = Path.Combine(root, "Messenger");
            var directory = Path.Combine(archiveRoot, "Shared");
            var configPath = XimPreferences.FindStockConfig(root);
            if(configPath != null)
            {
                using var config = XimPreferences.Read(configPath);
                var json = config.RootElement;
                if(json.TryGetProperty("LogStorageFolder", out var path) && path.ValueKind == JsonValueKind.String &&
                    path.GetString() is { Length: > 0 } custom)
                {
                    if(!Path.IsPathFullyQualified(custom))
                        return "XIM uses a relative chat-log path. Set an absolute log folder in XIM before importing.";
                    source = Path.GetFullPath(custom);
                }
                if(json.TryGetProperty("SplitLogging", out var split) && split.ValueKind == JsonValueKind.True)
                {
                    if(!XimHistoryFiles.TryDirectMessageName(player, out _, out _))
                        return "Log in on the character whose XIM history you want to import.";
                    var isShared = json.TryGetProperty("SplitBlacklist", out var blacklist) && blacklist.ValueKind == JsonValueKind.Array &&
                        blacklist.EnumerateArray().Any(x => x.ValueKind == JsonValueKind.String &&
                        string.Equals(x.GetString(), player, StringComparison.Ordinal));
                    if(!isShared)
                    {
                        source = Path.Combine(source, player);
                        directory = Path.Combine(archiveRoot, "Characters", player);
                    }
                }
            }

            if(!Directory.Exists(source)) return "No saved XIM chat logs were found for this character.";
            if((File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0)
                return "XIM's log folder is a link. Use its actual folder before importing.";
            var normalizedSource = Path.TrimEndingDirectorySeparator(Path.GetFullPath(source));
            var normalizedArchive = Path.TrimEndingDirectorySeparator(Path.GetFullPath(archiveRoot));
            if(normalizedSource.Equals(normalizedArchive, StringComparison.OrdinalIgnoreCase) ||
                normalizedSource.StartsWith(normalizedArchive + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                return "The selected source is already inside Jam's Messenger's import archive.";

            Directory.CreateDirectory(directory);
            // Do not write through a link in the managed archive tree.
            for(var dir = new DirectoryInfo(directory); dir != null; dir = dir.Parent)
            {
                if((dir.Attributes & FileAttributes.ReparsePoint) != 0)
                    return "Cannot import into a linked archive folder.";
                if(string.Equals(dir.FullName, normalizedArchive, StringComparison.OrdinalIgnoreCase)) break;
            }

            var matched = 0;
            var conversations = 0;
            var added = 0;
            var skipped = 0;
            long bytes = 0;
            foreach(var file in Directory.EnumerateFiles(source, "*.txt", SearchOption.TopDirectoryOnly))
            {
                var stem = Path.GetFileNameWithoutExtension(file);
                if(!XimHistoryFiles.TryDirectMessageName(stem, out _, out var world) || !worlds.Contains(world)) continue;
                matched++;
                try
                {
                    var length = new FileInfo(file).Length;
                    if(length > XimHistoryFiles.MaxLogBytes || bytes + length > XimHistoryFiles.MaxImportBytes)
                    {
                        skipped++;
                        continue;
                    }
                    bytes += length;
                    var count = XimHistoryFiles.CopyIntoArchive(file, Path.Combine(directory, stem + ".txt"));
                    if(count != 0)
                    {
                        conversations++;
                        added += count;
                    }
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException)
                {
                    skipped++;
                }
            }

            var message = added > 0 ? $"Imported {added} messages in {conversations} conversations." :
                matched == 0 ? "No saved XIM direct-message logs were found." : skipped == 0 ?
                "No new messages to import." : "No messages could be imported.";
            if(skipped != 0) message += $" Skipped {skipped} unreadable or oversized logs.";
            return message;
        }
        catch(Exception)
        {
            return "Could not finish importing XIM history. The original logs were not changed.";
        }
    }
}
