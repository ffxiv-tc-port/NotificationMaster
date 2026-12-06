using System.Net.Http;
using System.Net.Http.Headers;
using static NotificationMaster.Static;

namespace NotificationMaster;

internal class HttpMaster : IDisposable
{
    private HttpClient client;
    private volatile bool disposed = false;

    /// <summary>同一網址主機的失敗提示最短間隔。</summary>
    private const long FailureNoticeIntervalMs = 60_000;
    private static readonly object FailureNoticeLock = new();
    private static readonly Dictionary<string, long> LastFailureNoticeAt = [];

    public HttpMaster()
    {
        client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
    }

    public void Dispose()
    {
        disposed = true;
        client.Dispose();
    }

    private void Request(string uri, string content, int type = 0)
    {
        try
        {
            PluginLog.Debug("Preparing http request");
            var RequestUri = new Uri(uri);
            using var request = new HttpRequestMessage()
            {
                Method = type == 0 ? HttpMethod.Get : HttpMethod.Post,
                RequestUri = RequestUri,
                Content = new StringContent(content)
            };
            if(RequestUri.UserInfo.Length != 0)
            {
                var b64string = Convert.ToBase64String(System.Text.ASCIIEncoding.ASCII.GetBytes(RequestUri.UserInfo));
                #if DEBUG
                PluginLog.Debug($"Authorization: Basic {b64string}");
                #endif
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", b64string);
            }
            request.Content.Headers.ContentType = new MediaTypeHeaderValue(type == 2 ? "application/json" : "application/x-www-form-urlencoded");
            #if DEBUG
            PluginLog.Debug("Requesting " + request.RequestUri + "\n" +
                request.Content.ReadAsStringAsync().Result);
            #endif
            PluginLog.Debug("Preparing to send http request");
            using var response = client.SendAsync(request).Result;
            PluginLog.Debug(response.ToString());
        }
        catch(Exception e)
        {
            PluginLog.Error($"Error while sending a request: {e.Message}\n{e.StackTrace ?? ""}");
            ReportFailure(uri, e.Message);
        }
    }

    /// <summary>失敗改用 Dalamud 通知，同一主機 60 秒最多一次。</summary>
    /// <remarks>
    /// 🔴 不可印到聊天欄：那一行會回到本插件自己的聊天規則，命中後再送同一批請求＝自我觸發迴圈。
    /// 本方法跑在執行緒池上；通知排回框架執行緒才建。
    /// </remarks>
    private void ReportFailure(string uri, string message)
    {
        if(disposed) return;
        var host = Uri.TryCreate(uri ?? "", UriKind.Absolute, out var parsed) ? parsed.Host : "(無效網址)";
        var now = Environment.TickCount64;
        lock(FailureNoticeLock)
        {
            if(LastFailureNoticeAt.TryGetValue(host, out var last) && now - last < FailureNoticeIntervalMs) return;
            LastFailureNoticeAt[host] = now;
        }
        var text = $"HTTP 請求送出失敗（{host}）：{message}\n同一主機 60 秒內不再提示，詳見 log。";
        Svc.Framework.Run(() =>
        {
            if(P == null || P.IsDisposed || disposed) return;
            Notify.Error(text);
        });
    }

    internal void DoRequests(List<HttpRequestElement> elements, string[][] replacements)
    {
        if(disposed || elements == null) return;
        // 在呼叫端執行緒複製：設定視窗可能同時增刪這份清單，執行緒池上不能直接列舉它。
        var snapshot = elements.Where(x => x != null).Select(x => (x.URI, x.Content, x.Type)).ToList();
        if(snapshot.Count == 0) return;
        replacements ??= [];
        // Called directly from Dalamud event handlers (CfPop, chat, cutscene, fish bite, GP,
        // login error, map flag, mob pulled) on the framework thread. Request() blocks on
        // network I/O (up to the 10s client timeout), so it must never run inline here.
        Task.Run(() =>
        {
            foreach(var (uri, content, type) in snapshot)
            {
                if(disposed) return;
                string finalUri = uri;
                try
                {
                    finalUri = uri.ReplaceAll(replacements, ReplaceType.URLEncode);
                    var finalContent = content.NotNull().ReplaceAll(replacements, type == 2 ? ReplaceType.JSON : ReplaceType.Normal);
                    Request(finalUri, finalContent, type);
                }
                catch(Exception e)
                {
                    PluginLog.Error($"Error while preparing a request: {e.Message}\n{e.StackTrace ?? ""}");
                    ReportFailure(finalUri, e.Message);
                }
            }
        });
    }
}
