using ECommons.GameHelpers;
using Messenger.Configuration;
using Messenger.Gui;
using System.IO;
using System.Text.RegularExpressions;

namespace Messenger;

public partial class MessageHistory
{
    private const int LoadBytes = 128 * 1024;
    internal Sender HistoryPlayer;
    internal List<SavedMessage> Messages;
    internal List<SavedMessage> LoadedMessages;
    internal ChatWindow ChatWindow;
    internal volatile int DoScroll = 0;
    internal volatile bool LogLoaded = false;
    internal string LogFile;
    private int? SetFocus = null;
    internal bool IsEngagement => HistoryPlayer.HomeWorld == Utils.EngagementID;

    internal void SetFocusAtNextFrame() => SetFocus = ImGui.GetFrameCount() + 1;
    internal void UnsetFocus() => SetFocus = null;
    internal bool ShouldSetFocus() => SetFocus != null && ImGui.GetFrameCount() >= SetFocus;


    internal MessageHistory(Sender player)
    {
        HistoryPlayer = player;
        Init();
    }

    internal void Scroll()
    {
        DoScroll = 10;
    }

    private void Init()
    {
        ChatWindow = new(this);
        P.WindowSystemChat.AddWindow(ChatWindow);
        LoadHistory();
    }

    public void LoadHistory()
    {
        Messages = [];
        LoadedMessages = [];
        LogLoaded = false;

        LogFile = Path.Combine(Utils.GetLogStorageFolder(), HistoryPlayer.GetPlayerName() + ".txt");

        var currentPlayer = Player.NameWithWorld;
        var archiveFolders = XimHistoryImport.ArchiveFolders(currentPlayer);
        var lastMessageTime = C.LastMessageTime.SafeSelect(HistoryPlayer.ToString());
        S.ThreadPool.Run(delegate
        {
            Safe(delegate
            {
                var batches = new List<IEnumerable<XimHistoryFiles.Line>>();
                if(File.Exists(LogFile))
                {
                    batches.Add(XimHistoryFiles.Read(LogFile, false, LoadBytes));
                }
                foreach(var directory in archiveFolders)
                {
                    var path = Path.Combine(directory, Path.GetFileName(LogFile));
                    if(!File.Exists(path)) continue;
                    try { batches.Add(XimHistoryFiles.Read(path, true, LoadBytes)); }
                    catch(IOException) { }
                    catch(UnauthorizedAccessException) { }
                }

                var importedMessages = new HashSet<SavedMessage>();
                foreach(var line in XimHistoryFiles.Merge(batches.ToArray()))
                {
                    var parsed = MessageRegex().Match(line.Text);
                    SavedMessage item;
                    if(parsed.Success)
                    {
                        var name = parsed.Groups[2].Value + "@" + parsed.Groups[3].Value;
                        item = new()
                        {
                            IsIncoming = name != currentPlayer,
                            Message = parsed.Groups[4].Value,
                            Time = line.Time.ToUnixTimeMilliseconds(),
                            OverrideName = name,
                            ParsedMessage = new(parsed.Groups[4].Value.ReplaceLineEndings("")),
                        };
                    }
                    else
                    {
                        var systemMessage = SystemMessageRegex().Match(line.Text);
                        if(!systemMessage.Success) continue;
                        var message = systemMessage.Groups[2].Value.ReplaceLineEndings("");
                        item = new()
                        {
                            IsIncoming = false,
                            Message = message,
                            Time = line.Time.ToUnixTimeMilliseconds(),
                            IsSystem = true,
                            ParsedMessage = new(message),
                        };
                    }
                    LoadedMessages.Add(item);
                    if(line.Imported) importedMessages.Add(item);
                    lastMessageTime = Math.Max(lastMessageTime, item.Time);
                }
                LoadedMessages.Reverse();
                if(LoadedMessages.Count > C.HistoryAmount)
                {
                    LoadedMessages = LoadedMessages.Take(C.HistoryAmount).ToList();
                }
                LoadedMessages.Insert(0, new()
                {
                    IsSystem = true,
                    Message = $"Loaded {LoadedMessages.Count} messages from history.",
                });
                new TickScheduler(() =>
                {
                    HistoryPlayer.UpdateLastMessageTime(lastMessageTime);
                    foreach(var x in LoadedMessages)
                    {
                        if(x.IsIncoming && C.TranslateHistory && !x.IsSystem && !importedMessages.Contains(x))
                        {
                            x.RequestTranslationIfPossible();
                        }
                    }
                });
            });
            LogLoaded = true;
        });
    }

    [GeneratedRegex("^\\[(.+)\\] From (.+)@([a-zA-Z\\u4e00-\\u9fa5]+): (.+)$")]
    private static partial Regex MessageRegex();
    [GeneratedRegex("^\\[(.+)\\] System: (.+)$")]
    private static partial Regex SystemMessageRegex();
}
