using System;
using System.Linq;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using VERMAXION.Beastmaster;

namespace VERMAXION.IPC;

internal sealed class CombatProviderDependency(IDalamudPluginInterface pluginInterface)
{
    private readonly ICallGateSubscriber<bool> godMod = pluginInterface.GetIpcSubscriber<bool>("BossMod.Presets.GetForceDisabled");
    private readonly ICallGateSubscriber<bool> companion = pluginInterface.GetIpcSubscriber<bool>("BMRVariantLoader.Suite.IsReady.v1");
    private readonly ICallGateSubscriber<object?> bundled = pluginInterface.GetIpcSubscriber<object?>(BeastmasterCombat.BundledBackendIpc);

    public string? GetBlocker(string? taskId)
    {
        var task = AutomationCatalog.ResolveDebugTaskId(taskId);
        var isCrewcible = task is AutomationCatalog.Beastmaster or AutomationCatalog.BeastmasterWeekly;
        if (!isCrewcible && task != AutomationCatalog.AlliedSociety) return null;

        var selection = BeastmasterCombat.ResolveCombatProvider(pluginInterface.InstalledPlugins.Where(plugin => plugin.IsLoaded)
            .Select(plugin => (plugin.InternalName, plugin.Name)), () => bundled.HasFunction ? bundled.InvokeFunc() : null);
        if (selection.Blocker != null)
            return selection.Blocker;
        if (selection.Name == "GodMod")
            return Read(godMod).HasValue ? null : "GodMod is loaded but its preset IPC is unavailable. Update or reload GodMod.";

        return Read(companion) == true ? null : "God Mod Companion is not ready on BossModReborn. Check that both plugins are compatible and enabled.";
    }

    private static bool? Read(ICallGateSubscriber<bool> subscriber)
    {
        try { return subscriber.HasFunction ? subscriber.InvokeFunc() : null; }
        catch (Exception) { return null; }
    }
}
