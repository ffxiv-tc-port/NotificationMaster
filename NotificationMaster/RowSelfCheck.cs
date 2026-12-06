using Lumina.Excel.Sheets;
using NotificationMaster.Notificators;

namespace NotificationMaster;

/// <summary>載入時對寫死的資料表列號做一次自我檢查，結果寫一行 Information。</summary>
/// <remarks>
/// 這些列號（招募結束訊息、過場線上狀態、主線副本、天之御柱）在程式裡沒有別的自我檢查，
/// 改版後對不上時功能會靜默失效；這行讓改版日能從 log 直接看出哪一條要重查。
/// 永不擲例外；只檢查、不改任何行為。
/// </remarks>
internal static class RowSelfCheck
{
    private const uint HeavenOnHighPlaceName = 2775;
    private const uint DeepDungeonIntendedUse = 31;

    internal static void Run()
    {
        try
        {
            var problems = new List<string>();
            CheckLogMessages(PartyFinder.DelistedMessageIds, problems, "招募隊員結束", "跨界小隊解散");
            CheckLogMessages(PartyFinder.FilledMessageIds, problems, "招募隊員結束");

            var status = Svc.Data.GetExcelSheet<OnlineStatus>().GetRowOrDefault(PartyCutsceneEnded.OnlineStatusViewingCutscene);
            var statusName = status?.Name.ExtractText() ?? "";
            if(statusName != "過場動畫中") problems.Add($"OnlineStatus#{PartyCutsceneEnded.OnlineStatusViewingCutscene}=「{statusName}」（預期「過場動畫中」）");

            string[] msqNames = ["w1d4_re", "w1d5_re", "w1d5_battle"];
            var territories = Svc.Data.GetExcelSheet<TerritoryType>();
            for(var i = 0; i < CutsceneEnded.MsqTerritories.Length; i++)
            {
                var id = CutsceneEnded.MsqTerritories[i];
                var name = territories.GetRowOrDefault(id)?.Name.ExtractText() ?? "";
                var expected = i < msqNames.Length ? msqNames[i] : "?";
                if(name != expected) problems.Add($"TerritoryType#{id}=「{name}」（預期「{expected}」）");
            }
            foreach(var id in HoardFarmGate.HeavenOnHighTerritoryIds)
            {
                var row = territories.GetRowOrDefault(id);
                if(row == null || row.Value.PlaceName.RowId != HeavenOnHighPlaceName || row.Value.TerritoryIntendedUse.RowId != DeepDungeonIntendedUse)
                {
                    problems.Add($"TerritoryType#{id} 不是天之御柱（PlaceName={row?.PlaceName.RowId}, IntendedUse={row?.TerritoryIntendedUse.RowId}）");
                }
            }

            PluginLog.Information(problems.Count == 0
                ? "[列號自檢] 招募結束訊息、過場線上狀態、主線副本、天之御柱的寫死列號全部相符。"
                : $"[列號自檢] {problems.Count} 項對不上，相關通知可能失效：{string.Join("；", problems)}");
        }
        catch(Exception e)
        {
            PluginLog.Information($"[列號自檢] 檢查本身失敗：{e.GetType().Name}: {e.Message}");
        }
    }

    private static void CheckLogMessages(uint[] ids, List<string> problems, params string[] expectedPrefixes)
    {
        var sheet = Svc.Data.GetExcelSheet<LogMessage>();
        foreach(var id in ids)
        {
            var text = sheet.GetRowOrDefault(id)?.Text.ExtractText() ?? "";
            if(!expectedPrefixes.Any(x => text.StartsWith(x, StringComparison.Ordinal))) problems.Add($"LogMessage#{id}=「{text}」");
        }
    }
}
