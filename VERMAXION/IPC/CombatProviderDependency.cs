using System;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;

namespace VERMAXION.IPC;

internal sealed class CombatProviderDependency(IDalamudPluginInterface pluginInterface)
{
    private readonly ICallGateSubscriber<bool> godMod = pluginInterface.GetIpcSubscriber<bool>("BossMod.Presets.GetForceDisabled");
    private readonly ICallGateSubscriber<bool> companion = pluginInterface.GetIpcSubscriber<bool>("BMRVariantLoader.Suite.IsReady.v1");
    private readonly ICallGateSubscriber<object?> bundled = pluginInterface.GetIpcSubscriber<object?>("BMRVariantLoader.Suite.GetBundledBackend.v1");

    public string? GetBlocker(string? taskId)
    {
        var task = AutomationCatalog.ResolveDebugTaskId(taskId);
        var isCrewcible = task is AutomationCatalog.Beastmaster or AutomationCatalog.BeastmasterWeekly;
        if (!isCrewcible && task != AutomationCatalog.AlliedSociety) return null;

        var godModLoaded = false;
        var rebornLoaded = false;
        var pinnedLoaded = false;
        var bossModLoaded = false;
        var companionLoaded = false;
        foreach (var plugin in pluginInterface.InstalledPlugins)
        {
            if (!plugin.IsLoaded) continue;
            switch (plugin.InternalName)
            {
                case "GodMod": godModLoaded = true; break;
                case "BossModReborn": rebornLoaded = true; break;
                case "GmcBossMod": pinnedLoaded = true; break;
                case "BossMod": bossModLoaded = true; break;
                case "BMRVariantLoader": companionLoaded = true; break;
            }
        }

        var bundledReady = bundled.HasFunction && bundled.InvokeFunc() != null;
        if ((godModLoaded ? 1 : 0) + (rebornLoaded ? 1 : 0) + (pinnedLoaded ? 1 : 0) + (bossModLoaded ? 1 : 0) + (bundledReady ? 1 : 0) > 1)
            return "Multiple BossMod hosts are loaded. Enable only GodMod or only BossModReborn.";
        if (!companionLoaded)
            return "Enable God Mod Companion for Allied Society and Crewcible.";
        if (godModLoaded)
            return Read(godMod).HasValue ? null : "GodMod is loaded but its preset IPC is unavailable. Update or reload GodMod.";
        if (rebornLoaded || pinnedLoaded || bundledReady)
            return Read(companion) == true ? null : "God Mod Companion is not ready on BossModReborn. Check that both plugins are compatible and enabled.";

        return "Enable GodMod or BossModReborn alongside God Mod Companion.";
    }

    private static bool? Read(ICallGateSubscriber<bool> subscriber)
    {
        try { return subscriber.HasFunction ? subscriber.InvokeFunc() : null; }
        catch (Exception) { return null; }
    }
}
