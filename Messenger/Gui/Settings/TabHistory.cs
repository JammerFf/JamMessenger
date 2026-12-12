using Dalamud.Interface.Style;
using ECommons;
using Messenger.Configuration;
using System.IO;
using static Dalamud.Interface.Utility.Raii.ImRaii;
using HistoryData = (Messenger.Configuration.Sender Name, string State, long LastMessage, bool Grey);

namespace Messenger.Gui.Settings;

public sealed unsafe class TabHistory
{
    internal volatile bool LoadingFinished = false;
    internal volatile bool LoadingRequested = true;
    private List<Sender> fileChatList = [];
    private string Search = "";
    private bool ConfirmXimHistoryImport;
    private System.Threading.Tasks.Task<string> XimHistoryJob;
    private string XimHistoryResult = "";

    internal void Reload()
    {
        LoadingFinished = false;
        LoadingRequested = true;
        fileChatList = [];
    }

    internal void Draw()
    {
        DrawXimImport();
        if(LoadingRequested)
        {
            LoadingRequested = false;
            var archives = XimHistoryImport.ArchiveFolders(P.CurrentPlayer);
            PluginLog.Debug("Loading chats from files");
            S.ThreadPool.Run(delegate
            {
                try
                {
                    var logFolder = Utils.GetLogStorageFolder();
                    var seen = new HashSet<Sender>();
                    foreach(var file in XimHistoryImport.HistoryFiles(logFolder, archives))
                    {
                        FileInfo fileInfo = new(file);
                        if(file.EndsWith(".txt") && file.Contains("@") && fileInfo.Length > 0)
                        {
                            var t = fileInfo.Name.Replace(".txt", "").Split("@");
                            if(Utils.TryParseWorldWithSubstitutions(t[1], out var worldId))
                            {
                                var sender = new Sender(t[0], worldId);
                                if(seen.Add(sender)) fileChatList.Add(sender);
                            }
                        }
                    }
                }
                catch(Exception e)
                {
                    e.Log();
                }
                LoadingFinished = true;
            });
        }

        if(!LoadingFinished)
        {
            ImGuiEx.Text("Loading...");
        }
        else
        {
            ImGuiEx.SetNextItemFullWidth();
            ImGui.InputTextWithHint("##fltr", "Filter...", ref Search, 50);

            DisplayChats("Private Messages", x => !x.HomeWorld.EqualsAny(0u, Utils.EngagementID));
            DisplayChats("Engagements", x => x.HomeWorld == Utils.EngagementID);
            DisplayChats("Generic Channels", x => x.HomeWorld == 0);

            ImGuiEx.LineCentered("Hist1", () =>
            {
                if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Download, "Load All Chats"))
                {
                    foreach(var x in fileChatList)
                    {
                        P.OpenMessenger(x, false);
                    }
                }
                ImGui.SameLine();
                if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Upload, "Unload All Chats"))
                {
                    Utils.UnloadAllChat();
                }
            });
        }
    }

    private void DrawXimImport()
    {
        if(XimHistoryJob is { IsCompleted: true })
        {
            XimHistoryResult = XimHistoryJob.IsCompletedSuccessfully ? XimHistoryJob.Result : "XIM history import failed.";
            XimHistoryJob = null;
            Reload();
        }
        if(XimHistoryJob != null)
        {
            ImGuiEx.TextWrapped("Importing saved XIM direct messages locally...");
        }
        else
        {
            if(ImGui.Button("Import chat history from XIM")) ConfirmXimHistoryImport = true;
            if(ConfirmXimHistoryImport)
            {
                ImGuiEx.TextWrapped("Copy XIM's saved direct messages into Jam's Messenger? Neither existing history is overwritten. For split logs, this imports only the character you're playing.");
                if(ImGui.Button("Copy XIM chat history"))
                {
                    XimHistoryResult = "";
                    ConfirmXimHistoryImport = false;
                    XimHistoryJob = XimHistoryImport.Start(P.CurrentPlayer);
                }
                ImGui.SameLine();
                if(ImGui.Button("Cancel##XIMHistory")) ConfirmXimHistoryImport = false;
            }
        }
        if(XimHistoryResult.Length != 0)
        {
            ImGuiEx.TextWrapped(XimHistoryResult);
            if(XimHistoryResult.StartsWith("Imported ", StringComparison.Ordinal))
                ImGuiEx.TextWrapped("Reload Jam's Messenger to refresh any conversations that were already loaded.");
        }
        ImGui.Separator();
    }

    private void DisplayChats(string id, Predicate<Sender> shouldDisplay)
    {
        List<HistoryData> first = [];
        List<HistoryData> second = [];

        foreach(var x in S.MessageProcessor.Chats)
        {
            if(!shouldDisplay(x.Key)) continue;
            if(Search.Length > 0 && !x.Key.GetChannelName().Contains(Search, StringComparison.OrdinalIgnoreCase)) continue;
            first.Add((x.Key, $"{x.Value.Messages.Count(x => !x.IsSystem) + x.Value.LoadedMessages.Count(x => !x.IsSystem)} messages", x.Key.GetLastMessageTime(), false));

        }
        foreach(var x in fileChatList)
        {
            if(!shouldDisplay(x)) continue;
            if(Search.Length > 0 && !x.GetChannelName().Contains(Search, StringComparison.OrdinalIgnoreCase)) continue;
            if(S.MessageProcessor.Chats.ContainsKey(x)) continue;
            second.Add((x, $"Not Loaded", x.GetLastMessageTime(), true));

        }

        if(first.Count > 0 || second.Count > 0)
        {
            ImGuiEx.TreeNodeCollapsingHeader(id + "##header", () =>
            {
                if(ImGuiEx.BeginDefaultTable(id, ["~Name", "State", "Last Message"], extraFlags: ImGuiTableFlags.Sortable | ImGuiTableFlags.SortTristate))
                {
                    ImGuiCheckSorting(id);
                    List<HistoryData> combine = [.. first, .. second];
                    if(SortDatas.TryGetValue(id, out var sortData))
                    {
                        if(sortData != null && sortData.RequestedSortDirection != ImGuiSortDirection.None)
                        {
                            if(sortData.SortColumn == 0) combine = [.. (sortData.RequestedSortDirection == ImGuiSortDirection.Ascending ? combine.OrderBy(x => x.Name.ToString()) : combine.OrderByDescending(x => x.Name.ToString()))];
                            if(sortData.SortColumn == 1) combine = [.. (sortData.RequestedSortDirection == ImGuiSortDirection.Ascending ? combine.OrderBy(x => x.State) : combine.OrderByDescending(x => x.State))];
                            if(sortData.SortColumn == 2) combine = [.. (sortData.RequestedSortDirection == ImGuiSortDirection.Ascending ? combine.OrderBy(x => x.LastMessage) : combine.OrderByDescending(x => x.LastMessage))];
                        }
                    }
                    foreach(var x in combine)
                    {
                        if(x.Grey) ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.DalamudGrey2);
                        DrawRow(x);
                        if(x.Grey) ImGui.PopStyleColor();
                    }
                    ImGui.EndTable();
                }
            });
        }
    }

    private void DrawRow(HistoryData data)
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        if(ImGui.Selectable($"{data.Name.GetChannelName()}"))
        {
            P.OpenMessenger(data.Name, true);
            S.MessageProcessor.Chats[data.Name].SetFocusAtNextFrame();
        }
        ImGui.TableNextColumn();
        ImGuiEx.Text(data.State);
        ImGui.TableNextColumn();
        ImGuiEx.Text(data.LastMessage == 0 ? "No data" : DateTimeOffset.FromUnixTimeMilliseconds(data.LastMessage).ToLocalTime().ToString());
    }

    private Dictionary<string, SortData> SortDatas = [];
    private void ImGuiCheckSorting(string id)
    {
        if(ImGui.TableGetSortSpecs().SpecsDirty)
        {
            var d = SortDatas.GetOrCreate(id);
            if(ImGui.TableGetSortSpecs().Specs.Handle == null || ImGui.TableGetSortSpecs().Specs.SortDirection == ImGuiSortDirection.None)
            {
                d.SortColumn = 0;
                d.RequestedSortDirection = ImGuiSortDirection.None;
                return;
            }
            d.SortColumn = ImGui.TableGetSortSpecs().Specs.ColumnIndex;
            d.RequestedSortDirection = ImGui.TableGetSortSpecs().Specs.SortDirection;
        }
    }

    public class SortData
    {
        public ImGuiSortDirection RequestedSortDirection;
        public int SortColumn;
    }
}