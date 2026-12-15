namespace NotificationMaster;

internal partial class ConfigGui
{
    internal void DrawLoginErrorConfig()
    {
        if(ImGui.Checkbox("Enable".Loc(), ref p.cfg.loginError_Enable))
        {
            LoginError.Setup(p.cfg.loginError_Enable, p);
        }
        FoldHelp((p.cfg.loginError_AlwaysExecute
            ? "When server connection error occurs, do the following:"
            : "When server connection error occurs, do the following if FFXIV is running in background:").Loc());
        if(p.cfg.loginError_Enable)
        {
            //ImGui.TextColored(ImGuiColors.DalamudOrange, "Please note that this function is in testing. ");
            ImGui.Checkbox("Show tray notification".Loc(), ref p.cfg.loginError_ShowToastNotification);
            ImGui.Checkbox("Flash taskbar icon".Loc(), ref p.cfg.loginError_FlashTrayIcon);
            ImGui.Checkbox("Bring FFXIV to foreground".Loc(), ref p.cfg.loginError_AutoActivateWindow);
            ForegroundWarning(p.cfg.loginError_AutoActivateWindow);
            DrawSoundSettings(ref p.cfg.loginError_SoundSettings);
            ImGui.Checkbox("Execute actions even if game is active".Loc(), ref p.cfg.loginError_AlwaysExecute);
            DrawHttpMaster(p.cfg.loginError_HttpRequests, ref p.cfg.loginError_HttpRequestsEnable,
                "None".Loc());
        }
    }
}
