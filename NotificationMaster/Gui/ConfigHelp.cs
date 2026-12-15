namespace NotificationMaster;

/// <summary>設定頁共用的說明呈現：固定說明收進說明圖示，相依插件沒載入時在列上留短字。</summary>
internal partial class ConfigGui
{
    // 單項展開只存記憶體；鍵是第一段說明文字。
    private readonly HashSet<string> expandedHelp = new(StringComparer.Ordinal);

    private long pluginPresenceCheckedAt;
    private bool pluginPresenceFailedLogged;
    private bool tataruPraiseLoaded = true;
    private bool vnavmeshLoaded = true;

    /// <summary>
    /// 接在上一個控制項同一行的說明圖示：指著看全文、點一下就地展開；「顯示全部說明」開著時直接展開。
    /// 參數只能是常數或不帶參數的 .Loc()（每幀都會求值）。
    /// </summary>
    private void FoldHelp(string first, string second = null, string third = null)
    {
        if(p.cfg.ui_ShowAllDescriptions)
        {
            DrawHelpExpanded(first, second, third);
            return;
        }
        var open = expandedHelp.Contains(first);
        if(TcUi.InfoMarker(clickable: true) && !open)
        {
            using var tip = TcUi.BeginTooltip();
            DrawHelpLines(first, second, third);
        }
        if(ImGui.IsItemClicked())
        {
            if(!expandedHelp.Remove(first)) expandedHelp.Add(first);
            open = !open;
        }
        if(open) DrawHelpExpanded(first, second, third);
    }

    private static void DrawHelpLines(string first, string second, string third)
    {
        ImGui.TextUnformatted(first);
        if(second != null) ImGui.TextUnformatted(second);
        if(third != null) ImGui.TextUnformatted(third);
    }

    private static void DrawHelpExpanded(string first, string second, string third)
    {
        TcUi.Wrapped(first);
        if(second != null) TcUi.Wrapped(second);
        if(third != null) TcUi.Wrapped(third);
    }

    /// <summary>「觸發時請塔塔露提醒」勾選：短標籤＋說明圖示；TataruPraise 沒載入時列上留「需安裝」灰字。</summary>
    private void DrawTataruPraiseOption(ref bool value, bool alsoInForeground)
    {
        ImGui.Checkbox("Tataru reminder###Ask Tataru to remind you when this triggers (requires TataruPraise)".Loc(), ref value);
        var checkboxHovered = TcUi.Hovered();
        if(TcUi.InfoMarker() || checkboxHovered)
        {
            using var tip = TcUi.BeginTooltip();
            ImGui.TextUnformatted("Ask Tataru to remind you when this triggers (requires TataruPraise)".Loc());
            ImGui.Spacing();
            ImGui.TextUnformatted(alsoInForeground
                ? "Plays a TataruPraise voice line through IPC. Unlike the actions above, this also happens while the game is in the foreground. Silently skipped if TataruPraise is not installed or is turned off.".Loc()
                : "Plays a TataruPraise voice line through IPC, under the same conditions as the actions above. Silently skipped if TataruPraise is not installed or is turned off.".Loc());
        }
        if(!tataruPraiseLoaded)
        {
            ImGui.SameLine();
            ImGui.TextDisabled("(requires TataruPraise)".Loc());
        }
    }

    /// <summary>每秒最多重查一次相依插件是否已載入；設定視窗開著才會呼叫。</summary>
    private void RefreshPluginPresence()
    {
        var now = Environment.TickCount64;
        if(pluginPresenceCheckedAt != 0 && now - pluginPresenceCheckedAt < 1000) return;
        pluginPresenceCheckedAt = now;
        try
        {
            var tataru = false;
            var vnav = false;
            foreach(var plugin in Svc.PluginInterface.InstalledPlugins)
            {
                if(!plugin.IsLoaded) continue;
                if(plugin.InternalName == "TataruPraise") tataru = true;
                else if(plugin.InternalName == "vnavmesh") vnav = true;
            }
            tataruPraiseLoaded = tataru;
            vnavmeshLoaded = vnav;
        }
        catch(Exception e)
        {
            // 查不到＝不知道：寧可顯示相依提示，只記一次。
            tataruPraiseLoaded = false;
            vnavmeshLoaded = false;
            if(!pluginPresenceFailedLogged)
            {
                pluginPresenceFailedLogged = true;
                PluginLog.Warning($"[ConfigGui] 讀不到已安裝插件清單，相依插件提示暫不顯示：{e.Message}");
            }
        }
    }
}
