namespace NotificationMaster;

/// <summary>「隊友看完過場」要不要通知。純函式、只用 BCL 型別，給離線探針直接呼叫。</summary>
/// <remarks>
/// 自己也在看過場（計時期間超過一半時間，或隊友看完的當下自己還在看）＝大家一起看的開場過場，
/// 不是在等隊友；開關關著時只看最短秒數，與原本行為相同。
/// </remarks>
internal static class PartyCutsceneGate
{
    internal static bool ShouldNotify(TimeSpan waited, TimeSpan selfInCutscene, bool selfInCutsceneAtEnd, bool skipIfSelfWatching, int minSeconds)
    {
        if(waited < TimeSpan.FromSeconds(Math.Max(1, minSeconds))) return false;
        if(!skipIfSelfWatching) return true;
        if(selfInCutsceneAtEnd) return false;
        return selfInCutscene.Ticks * 2 <= waited.Ticks;
    }
}
