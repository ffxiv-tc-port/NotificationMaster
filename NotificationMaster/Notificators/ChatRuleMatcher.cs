using System.Text.RegularExpressions;

namespace NotificationMaster;

/// <summary>聊天規則比對。純 BCL＋<see cref="ChatMessageElement"/>，給離線探針直接呼叫。</summary>
/// <remarks>
/// 契約：永不擲例外。不合法的正規表示式＝該欄比對不成立（規則不命中）；比對逾時同樣不命中，並由 <c>timedOut</c> 告知呼叫端。
/// </remarks>
internal static class ChatRuleMatcher
{
    internal static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);
    private const int CacheLimit = 256;
    private static readonly object CacheLock = new();
    // 值為 null＝樣式不合法；Error 存解析錯誤訊息。
    private static readonly Dictionary<string, (Regex Regex, string Error)> Cache = new(StringComparer.Ordinal);

    internal static bool TryGetRegex(string pattern, out Regex regex, out string error)
    {
        pattern ??= "";
        lock(CacheLock)
        {
            if(!Cache.TryGetValue(pattern, out var entry))
            {
                try
                {
                    entry = (new Regex(pattern, RegexOptions.None, RegexTimeout), null);
                }
                catch(ArgumentException e)
                {
                    entry = (null, e.Message);
                }
                if(Cache.Count >= CacheLimit) Cache.Clear();
                Cache[pattern] = entry;
            }
            regex = entry.Regex;
            error = entry.Error;
            return regex != null;
        }
    }

    internal static bool Matches(ChatMessageElement e, ushort rawType, string sender, string message, out bool timedOut)
    {
        timedOut = false;
        if(e == null) return false;
        // 遊戲把發話者／對象旗標打包在低 7 位元之上；規則從列舉挑的是低位值，
        // 原值或遮罩後任一相符就算（從聊天紀錄建的原值規則照舊命中）。
        var kindType = (ushort)(rawType & 0x7F);
        var types = e.ChatTypes;
        if(types != null && types.Count != 0 && !types.Contains(rawType) && !types.Contains(kindType)) return false;
        return FieldMatches(e.CompareType, e.MessageStr, message ?? "", ref timedOut)
            && FieldMatches(e.CompareType, e.SenderStr, sender ?? "", ref timedOut);
    }

    private static bool FieldMatches(int compareType, string pattern, string input, ref bool timedOut)
    {
        if(string.IsNullOrEmpty(pattern)) return true;
        switch(compareType)
        {
            case 0: return input.Contains(pattern, StringComparison.Ordinal);
            case 1: return input.Contains(pattern, StringComparison.OrdinalIgnoreCase);
            case 2:
                if(!TryGetRegex(pattern, out var regex, out _)) return false;
                try
                {
                    return regex.IsMatch(input);
                }
                catch(RegexMatchTimeoutException)
                {
                    timedOut = true;
                    return false;
                }
            default: return false;
        }
    }
}
