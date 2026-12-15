namespace NotificationMaster;

internal partial class ConfigGui
{
    private string mobToDelete = null;
    private bool mobAllowDeleting = false;
    private string mobsToAdd = "";
    private (string filter, bool onlyWorld, bool onlySelected) terrSearchOptions = ("", true, false);
    private int tCounter = 0;
    internal void DrawMobPulledConfig()
    {
        if(ImGui.Checkbox("Enable".Loc(), ref p.cfg.mobPulled_Enable))
        {
            MobPulled.Setup(p.cfg.mobPulled_Enable, p);
        }
        FoldHelp((p.cfg.mobPulled_AlwaysExecute
            ? "When mob from list in specified zones is pulled, do the following:"
            : "When mob from list in specified zones is pulled, do the following if FFXIV is running in background:").Loc());
        if(p.cfg.mobPulled_Enable)
        {
            tCounter = 0;
            if(mobToDelete != null)
            {
                p.cfg.mobPulled_Names.Remove(mobToDelete);
                mobToDelete = null;
                p.mobPulled.RebuildMobNames();
                p.mobPulled.ClearIgnoredMobs();
            }
            ImGui.TextColored(ImGuiColors.DalamudOrange, "Please note that is required that you CAN SEE the mob for plugin to detect it's pull.".Loc());
            TcUi.InfoMarker(("Please note that is required that you CAN SEE the mob for plugin to detect it's pull.\n" +
                "If your area is extremely congested, A ranks may disappear.\n" +
                "S/SS should always be visible, however. Solution to this problem will come at a later date.").Loc());
            ImGui.Checkbox("Show tray notification".Loc(), ref p.cfg.mobPulled_ShowToastNotification);
            ImGui.Checkbox("Flash taskbar icon".Loc(), ref p.cfg.mobPulled_FlashTrayIcon);
            ImGui.Checkbox("Bring FFXIV to foreground".Loc(), ref p.cfg.mobPulled_AutoActivateWindow);
            ForegroundWarning(p.cfg.mobPulled_AutoActivateWindow);
            ImGui.Checkbox("Print warning in chat".Loc(), ref p.cfg.mobPulled_ChatMessage);
            ImGui.Checkbox("Display an in-game toast".Loc(), ref p.cfg.mobPulled_Toast);
            DrawSoundSettings(ref p.cfg.mobPulled_SoundSettings);
            ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.DalamudOrange);
            ImGui.Checkbox("Execute actions even if game is active".Loc(), ref p.cfg.mobPulled_AlwaysExecute);
            ImGui.PopStyleColor();
            DrawHttpMaster(p.cfg.mobPulled_HttpRequests, ref p.cfg.mobPulled_HttpRequestsEnable,
                "$M - mob name".Loc());
            if(ImGui.CollapsingHeader("List of watched mobs (currently contains ??)".Loc(p.cfg.mobPulled_Names.Count) + "###MPListmobs"))
            {
                ImGui.Checkbox("Allow deleting entries".Loc(), ref mobAllowDeleting);
                if(p.cfg.mobPulled_Names.Count > 0)
                {
                    ImGui.SameLine();
                    if(ImGui.Button("Export mob names to clipboard".Loc()))
                    {
                        ImGui.SetClipboardText(string.Join("\n", p.cfg.mobPulled_Names));
                    }
                }
                foreach(var s in p.cfg.mobPulled_Names)
                {
                    if(mobAllowDeleting)
                    {
                        if(ImGui.SmallButton("Delete".Loc() + $"##{s.GetHashCode()}"))
                        {
                            mobToDelete = s;
                        }
                        ImGui.SameLine();
                    }
                    ImGui.Text(s);
                }
                ImGui.TextColored(ImGuiColors.DalamudOrange, "Add mobs (one per line; case sensitive; extra spaces will be trimmed; duplicates will be removed)".Loc());
                ImGui.InputTextMultiline("##addMobs", ref mobsToAdd, 100000,
                    new Vector2(ImGui.GetContentRegionAvail().X, Math.Min((mobsToAdd.Split('\n').Length + 1) * ImGui.CalcTextSize("AAAAAAAA").Y, TcUi.Px(300f))));
                if(ImGui.Button("Add mobs".Loc()))
                {
                    foreach(var mob in mobsToAdd.Split("\n"))
                    {
                        var trimmed = mob.Trim();
                        if(trimmed.Length > 0)
                        {
                            p.cfg.mobPulled_Names.Add(trimmed);
                        }
                    }
                    mobsToAdd = "";
                    p.mobPulled.RebuildMobNames();
                    p.mobPulled.ClearIgnoredMobs();
                }
            }

            if(ImGui.CollapsingHeader("List of territories where module will be enabled, currently has ?? entries".Loc(p.cfg.mobPulled_Territories.Count) + "###MPListOfTerr"))
            {
                ImGui.SetNextItemWidth(TcUi.Px(200f));
                ImGui.InputTextWithHint("##terrSearch", "Filter...".Loc(), ref terrSearchOptions.filter, 100);
                ImGui.SameLine();
                ImGui.Checkbox("Only world zones".Loc(), ref terrSearchOptions.onlyWorld);
                ImGui.SameLine();
                ImGui.Checkbox("Only selected".Loc(), ref terrSearchOptions.onlySelected);
                if(p.mobPulled.territories.TryGetValue(Svc.ClientState.TerritoryType, out var v))
                {
                    MPPrintZone(Svc.ClientState.TerritoryType, v);
                }
                foreach(var k in p.mobPulled.territories)
                {
                    MPPrintZone(k.Key, k.Value);
                }
            }
        }
    }

    private void MPPrintZone(uint territoryType, (string name, bool isWorld) v)
    {
        tCounter++;
        var cname = $"{territoryType} | {v.name}{(v.isWorld ? " (world zone)".Loc() : "")}";
        if(terrSearchOptions.filter.Length > 0 && !cname.Contains(terrSearchOptions.filter, StringComparison.OrdinalIgnoreCase)) return;
        if(terrSearchOptions.onlyWorld && !v.isWorld) return;
        if(terrSearchOptions.onlySelected && !p.cfg.mobPulled_Territories.Contains(territoryType)) return;
        if(v.isWorld) ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.HealerGreen);
        var chk = p.cfg.mobPulled_Territories.Contains(territoryType);
        if(ImGui.Checkbox(cname + "##" + tCounter, ref chk))
        {
            if(chk)
            {
                p.cfg.mobPulled_Territories.Add(territoryType);
            }
            else
            {
                p.cfg.mobPulled_Territories.Remove(territoryType);
            }
            if(Svc.ClientState.IsLoggedIn) p.mobPulled.TerritoryChanged(Svc.ClientState.TerritoryType);
        }
        if(v.isWorld) ImGui.PopStyleColor();
    }
}
