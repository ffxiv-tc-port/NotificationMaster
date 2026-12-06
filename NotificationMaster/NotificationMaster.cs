using Dalamud.Game.Command;
using ECommons.Configuration;
using ECommons.EzIpcManager;
using NotificationMaster.Hub;
using NotificationMaster.Notificators;
using NotificationMasterAPI;

namespace NotificationMaster;

public class NotificationMaster : IDalamudPlugin
{
    internal bool IsDisposed = false;
    internal Configuration cfg;
    internal ConfigGui configGui;

    internal GpNotify gpNotify = null;
    internal CutsceneEnded cutsceneEnded = null;
    internal ChatMessage chatMessage = null;
    internal CfPop cfPop = null;
    internal LoginError loginError = null;
    internal ApproachingMapFlag mapFlag = null;
    internal Arrived arrived = null;
    internal MobPulled mobPulled = null;
    internal PartyFinder partyFinder = null;
    internal FishBite fishBite = null;
    internal DutyStarted dutyStarted = null;
    internal ReadyCheck readyCheck = null;
    internal PartyCutsceneEnded partyCutsceneEnded = null;
    internal BattleCountdown battleCountdown = null;

    internal HttpMaster httpMaster;
    public ThreadUpdateActivatedState ThreadUpdActivated;
    internal AudioSelector fileSelector = new();
    internal AudioPlayer audioPlayer;

    internal long PauseUntil = 0;
    internal static NotificationMaster P;

    internal IPC IPC;
    internal NotificationMasterApi NotificationMasterApi;

    /// <summary>分類感知的通知樞紐（給<b>別的外掛</b>送通知進來用）。</summary>
    /// <remarks>📌 本外掛自己的 notificator 刻意不走這裡，見 <see cref="NotificationHub"/>。</remarks>
    internal NotificationHub Hub;

    [EzIPC("AutoDuty.IsStopped", false)] internal Func<bool> AutoDutyIsStopped;
    // AnyException：HoardFarm 沒載入、舊版沒有這個端點時回 false（照常通知），不擲出去。
    [EzIPC("HoardFarm.IsRunning", false, wrapper: SafeWrapper.AnyException)] internal Func<bool> HoardFarmIsRunning;

    /// <summary>HoardFarm 已載入且自動流程在跑。每次現讀 IsLoaded（不靠卸載事件快取）；框架執行緒呼叫。</summary>
    internal bool HoardFarmRunning()
    {
        var isRunning = HoardFarmIsRunning;
        return isRunning != null
            && Svc.PluginInterface.InstalledPlugins.Any(x => x.InternalName == "HoardFarm" && x.IsLoaded)
            && isRunning();
    }

    public string Name => "NotificationMaster";

    public NotificationMaster(IDalamudPluginInterface pluginInterface)
    {
        P = this;
        ECommonsMain.Init(pluginInterface, this, Module.DalamudReflector);
        ECommons.LanguageHelpers.Localization.Init("ChineseTraditional");
        EzConfig.PluginConfigDirectoryOverride = "NotificationMaster";
        new TickScheduler(() =>
        {
            cfg = LoadConfigurationSafe();
            cfg.Initialize(Svc.PluginInterface);
            httpMaster = new();
            ThreadUpdActivated = new();
            audioPlayer = new(this);

            configGui = new(this);
            Svc.PluginInterface.UiBuilder.OpenConfigUi += delegate { configGui.open = true; };

            if(Svc.PluginInterface.Reason == PluginLoadReason.Installer)
            {
                configGui.open = true;
                Notify.Warning(
                    ("You have installed NotificationMaster plugin. By default, it has no modules enabled. \n" +
                    "A settings window has been opened: please configure the plugin.").Loc());
            }
            Svc.Commands.AddHandler("/pnotify", new CommandInfo(OnCommand)
            {
                HelpMessage = ("open/close configuration\n" +
                "/pnotify shutup|s [time in minutes] - pause plugin for specified amount of minutes or until restart if time is not specified\n" +
                "/pnotify resume|r - resume plugin operation").Loc()
            });
            // 指令與 IPC 先於模組：模組各自隔離，任一個啟動失敗都不能連帶讓指令、IPC 消失。
            // IPC 端點會讀 httpMaster／audioPlayer，所以仍放在它們建好之後。
            IPC = new();
            Hub = new();
            NotificationMasterApi = new(Svc.PluginInterface);
            EzIPC.Init(this);

            StartModule("gp", cfg.gp_Enable, GpNotify.Setup);
            StartModule("cutscene", cfg.cutscene_Enable, CutsceneEnded.Setup);
            StartModule("chatMessage", cfg.chatMessage_Enable, ChatMessage.Setup);
            StartModule("cfPop", cfg.cfPop_Enable, CfPop.Setup);
            StartModule("loginError", cfg.loginError_Enable, LoginError.Setup);
            StartModule("mapFlag", cfg.mapFlag_Enable, ApproachingMapFlag.Setup);
            StartModule("arrived", cfg.arrived_Enable, Arrived.Setup);
            StartModule("mobPulled", cfg.mobPulled_Enable, MobPulled.Setup);
            StartModule("partyFinder", cfg.partyFinder_Enable, PartyFinder.Setup);
            StartModule("fishBite", cfg.fishBite_Enable, FishBite.Setup);
            StartModule("dutyStart", cfg.dutyStart_Enable, DutyStarted.Setup);
            StartModule("readyCheck", cfg.readyCheck_Enable, ReadyCheck.Setup);
            StartModule("partyCutscene", cfg.partyCutscene_Enable, PartyCutsceneEnded.Setup);
            StartModule("countdown", cfg.countdown_Enable, BattleCountdown.Setup);
        });
    }

    /// <summary>設定檔讀不懂且沒能備份時為 true：這一場不存檔，原檔保持不動。</summary>
    internal bool ConfigSaveDisabled = false;

    private Configuration LoadConfigurationSafe()
    {
        try
        {
            EzConfig.Migrate<Configuration>();
        }
        catch(Exception e)
        {
            PluginLog.Error($"[NotificationMaster] 舊版設定檔轉換失敗，舊檔保留不動：{e}");
        }
        try
        {
            return EzConfig.Init<Configuration>();
        }
        catch(Exception e)
        {
            var path = EzConfig.DefaultConfigurationFileName;
            var backup = ConfigBackup.TryBackup(path, DateTime.Now, out var backupError);
            if(backup != null)
            {
                var name = System.IO.Path.GetFileName(backup);
                PluginLog.Warning($"[NotificationMaster] 設定檔讀不到（{e.GetType().Name}: {e.Message}），原檔已備份為 {name}，這次改用預設值；之後存檔會用目前的設定覆寫原檔。");
                Notify.Warning($"NotificationMaster 設定檔讀不到，原檔已備份為 {name}，這次改用預設設定。");
                return EzConfig.Set(new Configuration());
            }
            // 🔴 沒有備份就不能存檔：EzConfig.Config 維持 null＝EzConfig.Save 不寫，原檔不會被預設值蓋掉。
            ConfigSaveDisabled = true;
            PluginLog.Warning($"[NotificationMaster] 設定檔讀不到（{e.GetType().Name}: {e.Message}），備份也失敗（{backupError}）；這次用預設值且不存檔，原檔保持不動。");
            Notify.Error("NotificationMaster 設定檔讀不到也無法備份：這次用預設設定，變更不會存檔，原檔保持不動。");
            return new Configuration();
        }
    }

    private void StartModule(string name, bool enabled, Action<bool, NotificationMaster> setup)
    {
        if(!enabled) return;
        try
        {
            setup(true, this);
        }
        catch(Exception e)
        {
            PluginLog.Error($"[NotificationMaster] 模組 {name} 啟動失敗，這個模組這次不會通知：{e}");
            Notify.Warning($"NotificationMaster：模組 {name} 啟動失敗，這次不會通知（詳見 log）。");
        }
    }

    private void OnCommand(string command, string arguments)
    {
        if(arguments == "")
        {
            configGui.open = !configGui.open;
        }
        else
        {
            var args = arguments.Split(' ');
            if(args[0].Equals("shutup", StringComparison.OrdinalIgnoreCase) || args[0].Equals("s", StringComparison.OrdinalIgnoreCase))
            {
                if(args.Length == 1)
                {
                    PauseUntil = long.MaxValue;
                    Notify.Success("Plugin paused until restart".Loc());
                }
                else
                {
                    if(uint.TryParse(args[1], out var minutes))
                    {
                        PauseUntil = Environment.TickCount64 + minutes * 60 * 1000;
                        Notify.Success("Plugin paused for ?? minutes".Loc(minutes));
                    }
                    else
                    {
                        Notify.Error("Please enter amount of time in minutes".Loc());
                    }
                }
            }
            else if(args[0].Equals("resume", StringComparison.OrdinalIgnoreCase) || args[0].Equals("r", StringComparison.OrdinalIgnoreCase))
            {
                PauseUntil = 0;
                Notify.Success("Plugin operation resumed".Loc());
            }
            else
            {
                Notify.Error("Invanid command".Loc());
            }
        }
    }

    public void Dispose()
    {
        // 每一步各自隔離且容忍 null（初始化可能沒跑完）：任一步擲例外都不能讓 ECommonsMain.Dispose 跳過。
        Safe(TrayIconManager.DestroyIcon);
        Safe(() => GpNotify.Setup(false, this));
        Safe(() => CutsceneEnded.Setup(false, this));
        Safe(() => ChatMessage.Setup(false, this));
        Safe(() => CfPop.Setup(false, this));
        Safe(() => LoginError.Setup(false, this));
        Safe(() => ApproachingMapFlag.Setup(false, this));
        Safe(() => Arrived.Setup(false, this));
        Safe(() => MobPulled.Setup(false, this));
        Safe(() => PartyFinder.Setup(false, this));
        Safe(() => FishBite.Setup(false, this));
        Safe(() => DutyStarted.Setup(false, this));
        Safe(() => ReadyCheck.Setup(false, this));
        Safe(() => PartyCutsceneEnded.Setup(false, this));
        Safe(() => BattleCountdown.Setup(false, this));
        // 🔴 樞紐先註銷：它註冊的是對外的 IPC 端點，晚一步註銷等於留一扇門通往正在拆的東西。
        Safe(() => Hub?.Dispose());
        Safe(() => ThreadUpdActivated?.Dispose());
        Safe(() => audioPlayer?.Dispose());
        Safe(() => httpMaster?.Dispose());
        Safe(() => cfg?.Save());
        Safe(() => configGui?.Dispose());
        Safe(() => Svc.Commands.RemoveHandler("/pnotify"));
        IsDisposed = true;
        ECommonsMain.Dispose();
        P = null;
    }
}
