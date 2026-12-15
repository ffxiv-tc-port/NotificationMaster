namespace NotificationMaster;

internal partial class ConfigGui
{
    internal void DrawReadyCheckConfig()
    {
        if(ImGui.Checkbox("Enable".Loc(), ref p.cfg.readyCheck_Enable))
        {
            ReadyCheck.Setup(p.cfg.readyCheck_Enable, p);
        }
        FoldHelp("When a ready check is initiated, do the following if FFXIV is running in background:".Loc());
        if(p.cfg.readyCheck_Enable)
        {
            ImGui.Checkbox("Show tray notification".Loc(), ref p.cfg.readyCheck_ShowToastNotification);
            ImGui.Checkbox("Flash taskbar icon".Loc(), ref p.cfg.readyCheck_FlashTrayIcon);
            ImGui.Checkbox("Bring FFXIV to foreground".Loc(), ref p.cfg.readyCheck_AutoActivateWindow);
            ImGui.Checkbox("Execute actions even if game is active".Loc(), ref p.cfg.readyCheck_AlwaysExecute);
            DrawTataruPraiseOption(ref p.cfg.readyCheck_TataruPraise, alsoInForeground: true);
            ForegroundWarning(p.cfg.readyCheck_AutoActivateWindow);
            DrawSoundSettings(ref p.cfg.readyCheck_SoundSettings);
            DrawHttpMaster(p.cfg.readyCheck_HttpRequests, ref p.cfg.readyCheck_HttpRequestsEnable,
                "None available".Loc());
        }
    }
}
