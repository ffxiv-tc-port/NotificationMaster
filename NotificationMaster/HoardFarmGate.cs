namespace NotificationMaster;

/// <summary>判斷「排到／開始的任務是 HoardFarm 自己的」而該靜音。</summary>
/// <remarks>
/// HoardFarm.IsRunning 只代表流程開著：它會在任務搜尋器排別的副本時照樣開著等，
/// 所以只憑它就靜音會吞掉使用者自己排的副本。只認天之御柱，其餘照常通知。
/// 純函式、只用 BCL 型別，給離線探針直接呼叫。
/// </remarks>
internal static class HoardFarmGate
{
    // 台服 7.30 TerritoryType 中 PlaceName＝天之御柱、TerritoryIntendedUse＝31 的十張（1～100 層）。
    private static readonly HashSet<uint> HeavenOnHighTerritories = [770, 771, 772, 773, 774, 775, 782, 783, 784, 785];

    internal static IReadOnlyCollection<uint> HeavenOnHighTerritoryIds => HeavenOnHighTerritories;

    internal static bool IsHeavenOnHigh(uint territoryId) => HeavenOnHighTerritories.Contains(territoryId);

    internal static bool Suppresses(bool hoardFarmRunning, uint territoryId)
        => hoardFarmRunning && IsHeavenOnHigh(territoryId);
}
