using NotificationMaster.Notificators;

namespace NotificationMaster;

internal partial class ConfigGui
{
    internal void DrawPartyFinderConfig()
    {
        if(ImGui.Checkbox("Enable".Loc(), ref p.cfg.partyFinder_Enable))
        {
            PartyFinder.Setup(p.cfg.partyFinder_Enable, p);
        }
        FoldHelp((p.cfg.partyFinder_OnlyWhenFilled
                ? (p.cfg.partyFinder_Delisted ? "When the party fills or is delisted" : "When the party fills")
                : (p.cfg.partyFinder_Delisted ? "When someone joins or leaves the party, or the party is delisted" : "When someone joins or leaves the party")).Loc(),
            "do the following if FFXIV is running in background: ".Loc());
        if(p.cfg.partyFinder_Enable)
        {
            ImGui.Checkbox("Only when the party fills up".Loc(), ref p.cfg.partyFinder_OnlyWhenFilled);
            ImGui.Checkbox("Notify if the party is delisted".Loc(), ref p.cfg.partyFinder_Delisted);
            ImGui.Separator(); // 觸發條件與通知方式分成兩組
            ImGui.Checkbox("Show tray notification".Loc(), ref p.cfg.partyFinder_ShowToastNotification);
            ImGui.Checkbox("Flash taskbar icon".Loc(), ref p.cfg.partyFinder_FlashTrayIcon);
            ImGui.Checkbox("Bring FFXIV to foreground".Loc(), ref p.cfg.partyFinder_AutoActivateWindow);
            ImGui.Checkbox("Execute actions even if game is active".Loc(), ref p.cfg.partyFinder_AlwaysExecute);
            ForegroundWarning(p.cfg.partyFinder_AutoActivateWindow);
            DrawSoundSettings(ref p.cfg.partyFinder_SoundSettings);
        }
    }
}
