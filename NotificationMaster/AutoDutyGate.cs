namespace NotificationMaster;

/// <summary>判斷「AutoDuty 正在跑」而該靜音排本通知。純函式、只用 BCL 型別，給離線探針直接呼叫。</summary>
/// <remarks>
/// 🔴 問不到（端點沒註冊、型別不符、對方擲例外）一律當成「已停止」＝照常通知。
/// 刻意不用 EzIPC 的 SafeWrapper.AnyException：它失敗回 false，取反後變成「在跑」＝不通知，方向相反。
/// </remarks>
internal static class AutoDutyGate
{
    internal static bool IsRunning(bool autoDutyLoaded, Func<bool> isStopped, out Exception error)
    {
        error = null;
        if(!autoDutyLoaded || isStopped == null) return false;
        try
        {
            return !isStopped();
        }
        catch(Exception e)
        {
            error = e;
            return false;
        }
    }
}
