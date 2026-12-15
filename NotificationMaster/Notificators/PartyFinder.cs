using Dalamud.Hooking;
using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;

namespace NotificationMaster.Notificators;

internal unsafe class PartyFinder : IDisposable
{
    private NotificationMaster p;
    private int memberCount = -1;

    private delegate void ShowLogMessageDelegate(RaptureLogModule* module, uint id);
    [Signature("48 89 5C 24 ?? 48 89 74 24 ?? 48 89 7C 24 ?? 55 48 8D AC 24 ?? ?? ?? ?? 48 81 EC ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 85 ?? ?? ?? ?? 33 F6 48 8D B9", DetourName = nameof(ShowLogMessageDetour), Fallibility = Fallibility.Fallible)]
    private Hook<ShowLogMessageDelegate> ShowLogMessageHook { get; init; }


    public void Dispose()
    {
        Svc.Framework.Update -= Tick;

        ShowLogMessageHook?.Disable();
        ShowLogMessageHook?.Dispose();
    }

    public PartyFinder(NotificationMaster plugin)
    {
        p = plugin;
        Svc.Hook.InitializeFromAttributes(this);
        if(ShowLogMessageHook == null)
        {
            // 特徵碼解不到（改版）：整個模組停用，不留半套的人數通知。
            PluginLog.Information("[NotificationMaster] 招募模組特徵碼解不到，這個模組停用（其他模組不受影響）。");
            return;
        }
        ShowLogMessageHook.Enable();
        Svc.Framework.Update += Tick;
    }

    private void Tick(object _)
    {
        var addon = (AddonPartyList*)Svc.GameGui.GetAddonByName("_PartyList", 1).Address;
        if(addon == null)
        {
            return;
        }

        var oldCount = memberCount;
        memberCount = addon->MemberCount;

        if(oldCount > 1 && memberCount == 1)
        {
            Notify("Party disbanded.".Loc());
            return;
        }

        if(!Svc.Condition[ConditionFlag.UsingPartyFinder] ||
            p.cfg.partyFinder_OnlyWhenFilled)
        {
            return;
        }

        if(oldCount != -1 && memberCount > 0 && oldCount != memberCount)
        {
            if(oldCount > memberCount)
            {
                Notify("A player has left the party.".Loc());
            }
            else
            {
                Notify("A player has joined the party.".Loc());
            }
        }
    }

    private void ShowLogMessageDetour(RaptureLogModule* module, uint id)
    {
        ShowLogMessageHook.OriginalDisposeSafe(module, id);

        // 🔴 原函式之後的通知扇出全在 try 內：例外穿回原生碼＝遊戲結束。
        try
        {
            if(p.cfg.partyFinder_Delisted && Array.IndexOf(DelistedMessageIds, id) >= 0)
            {
                Notify("Party recruitment ended.".Loc());
            }
            else if(Array.IndexOf(FilledMessageIds, id) >= 0)
            {
                Notify("Party recruitment ended. All places have been filled.".Loc());
            }
        }
        catch(Exception e)
        {
            LogNotifyFailureOnce(e);
        }
    }

    /// <summary>LogMessage 列：招募結束（含跨界小隊解散）。</summary>
    internal static readonly uint[] DelistedMessageIds = [981, 982, 985, 986, 7448];
    /// <summary>LogMessage 列：招募結束、隊員已經集齊。</summary>
    internal static readonly uint[] FilledMessageIds = [983, 984, 7451, 7452];

    private static bool notifyFailureLogged = false;

    private static void LogNotifyFailureOnce(Exception e)
    {
        if(notifyFailureLogged) return;
        notifyFailureLogged = true;
        PluginLog.Error($"[NotificationMaster] 招募通知失敗（之後同樣的失敗不再記）：{e}");
    }

    private void Notify(string message)
    {
        try
        {
            if(p.PauseUntil > Environment.TickCount64) return;
            if(!p.cfg.partyFinder_AlwaysExecute && Utils.IsApplicationActivated) return;

            if(p.cfg.partyFinder_FlashTrayIcon)
            {
                Native.Impl.FlashWindow();
            }

            if(p.cfg.partyFinder_AutoActivateWindow)
            {
                Native.Impl.Activate();
            }

            if(p.cfg.partyFinder_ShowToastNotification)
            {
                TrayIconManager.ShowToast(message);
            }

            if(p.cfg.partyFinder_SoundSettings.PlaySound)
            {
                p.audioPlayer.Play(p.cfg.partyFinder_SoundSettings);
            }
        }
        catch(Exception e)
        {
            LogNotifyFailureOnce(e);
        }
    }

    internal static void Setup(bool enable, NotificationMaster p)
    {
        if(enable)
        {
            if(p.partyFinder == null)
            {
                p.partyFinder = new PartyFinder(p);
                PluginLog.Information("Enabling partyFinder module");
            }
            else
            {
                PluginLog.Information("partyFinder module already enabled");
            }
        }
        else
        {
            if(p.partyFinder != null)
            {
                p.partyFinder.Dispose();
                p.partyFinder = null;
                PluginLog.Information("Disabling partyFinder module");
            }
            else
            {
                PluginLog.Information("partyFinder module already disabled");
            }
        }
    }
}
