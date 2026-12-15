using System.IO;

namespace NotificationMaster;

/// <summary>讀不懂的設定檔先留一份逐位元組相同的備份。純 BCL，給離線探針直接呼叫。</summary>
/// <remarks>
/// 契約：永不擲例外；既有備份永不覆寫（CreateNew）；同內容已有備份就沿用、不再另存。
/// 回傳 null＝沒有備份（呼叫端此時不得存檔）。
/// </remarks>
internal static class ConfigBackup
{
    internal static string TryBackup(string path, DateTime now, out string error)
    {
        error = null;
        try
        {
            var original = File.ReadAllBytes(path);
            var full = Path.GetFullPath(path);
            var dir = Path.GetDirectoryName(full);
            var name = Path.GetFileName(full);
            foreach(var old in new DirectoryInfo(dir).EnumerateFiles(name + ".bad-*"))
            {
                if(old.Length != original.Length) continue;
                try
                {
                    if(File.ReadAllBytes(old.FullName).AsSpan().SequenceEqual(original)) return old.FullName;
                }
                catch(IOException) { }
            }
            var stamp = Path.Combine(dir, $"{name}.bad-{now:yyyyMMdd-HHmmss-fff}");
            for(var i = 0; i < 10; i++)
            {
                var candidate = i == 0 ? stamp : $"{stamp}-{i}";
                if(File.Exists(candidate)) continue;
                using(var fs = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    fs.Write(original);
                    fs.Flush(true);
                }
                return candidate;
            }
            error = "備份檔名都已存在";
            return null;
        }
        catch(Exception e)
        {
            error = $"{e.GetType().Name}: {e.Message}";
            return null;
        }
    }
}
