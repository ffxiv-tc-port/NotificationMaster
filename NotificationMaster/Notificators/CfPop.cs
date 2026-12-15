using Lumina.Excel.Sheets;

namespace NotificationMaster;

internal class CfPop : IDisposable
{
    private NotificationMaster p;
    private TickScheduler extraNotify = null;
    public void Dispose()
    {
        Svc.ClientState.CfPop -= Pop;
        if(extraNotify != null)
        {
            extraNotify.Dispose();
            extraNotify = null;
        }
    }

    public CfPop(NotificationMaster plugin)
    {
        p = plugin;
        Svc.ClientState.CfPop += Pop;
    }

    private void Pop(ContentFinderCondition e)
    {
        PluginLog.Debug("Cf pop " + e.Name.ToString());
        var autoDutyLoaded = Svc.PluginInterface.InstalledPlugins.Any(x => x.InternalName == "AutoDuty" && x.IsLoaded);
        if(AutoDutyGate.IsRunning(autoDutyLoaded, p.AutoDutyIsStopped, out var autoDutyError))
        {
            PluginLog.Debug($"Notification is being suppressed");
            return;
        }
        if(autoDutyError != null)
        {
            PluginLog.Information($"[NotificationMaster] 問不到 AutoDuty 是否在跑（{autoDutyError.GetType().Name}: {autoDutyError.Message}），當成已停止、照常通知。");
        }
        var hoardFarmRunning = p.HoardFarmRunning();
        var territory = e.TerritoryType.RowId;
        if(HoardFarmGate.Suppresses(hoardFarmRunning, territory))
        {
            PluginLog.Information($"[NotificationMaster] HoardFarm 正在自動刷寶且排到天之御柱（territory={territory}），不通知副本排到");
            return;
        }
        if(hoardFarmRunning)
        {
            PluginLog.Information($"[NotificationMaster] HoardFarm 開著但排到的不是天之御柱（cfc={e.RowId}, territory={territory}），照常通知");
        }
        if(p.PauseUntil > Environment.TickCount64) return;
        // 見 TataruPraiseBridge：語音提醒不跟「只在背景時通知」的規則走。
        // 🔴 刻意放在 Pop() 而不是 DoNotify()：DoNotify 會被 30 秒後的「還剩 15 秒」重複提醒
        // 再叫一次，只有這裡是「真的排到」那一次。
        if(p.cfg.cfPop_TataruPraise) TataruPraiseBridge.Praise(TataruPraiseBridge.CategoryCfPop);
        if((!Utils.IsApplicationActivated || p.cfg.cfPop_AlwaysExecute) && !(p.cfg.cfPop_NotifyOnlyIn30 && p.cfg.cfPop_NotifyIn30))
        {
            DoNotify(e.Name.ToString());
        }
        if(p.cfg.cfPop_NotifyIn30)
        {
            if(extraNotify != null)
            {
                extraNotify.Dispose();
            }
            extraNotify = new TickScheduler(delegate
            {
                if(!Utils.IsApplicationActivated && Svc.Condition[ConditionFlag.WaitingForDutyFinder]
                 && !Svc.Condition[ConditionFlag.WaitingForDuty])
                {
                    DoNotify(e.Name.ToString(), true);
                }
            }, 30 * 1000);
        }
    }

    private void DoNotify(string str, bool soonEnd = false)
    {
        if(str == "") str = "Duty roulette".Loc();
        if(p.cfg.cfPop_FlashTrayIcon)
        {
            Native.Impl.FlashWindow();
        }
        if(p.cfg.cfPop_AutoActivateWindow) Native.Impl.Activate();
        if(p.cfg.cfPop_ShowToastNotification)
        {
            TrayIconManager.ShowToast(str, soonEnd ? "Duty invitation expires in 15 seconds!".Loc() : "Duty pop".Loc());
        }
        if(p.cfg.cfPop_HttpRequestsEnable)
        {
            p.httpMaster.DoRequests(p.cfg.cfPop_HttpRequests,
                new string[][]
                {
                    new string[] {"$N", str},
                    new string[] {"$T", soonEnd ? "15":"45"}
                }
            );
        }
        if(p.cfg.cfPop_SoundSettings.PlaySound)
        {
            p.audioPlayer.Play(p.cfg.cfPop_SoundSettings);
        }
    }

    internal static void Setup(bool enable, NotificationMaster p)
    {
        if(enable)
        {
            if(p.cfPop == null)
            {
                p.cfPop = new CfPop(p);
                PluginLog.Information("Enabling cfPop module");
            }
            else
            {
                PluginLog.Information("cfPop module already enabled");
            }
        }
        else
        {
            if(p.cfPop != null)
            {
                p.cfPop.Dispose();
                p.cfPop = null;
                PluginLog.Information("Disabling cfPop module");
            }
            else
            {
                PluginLog.Information("cfPop module already disabled");
            }
        }
    }
}
