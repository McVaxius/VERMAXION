using System;
using System.Text.Json;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using VERMAXION.Models;

namespace VERMAXION.IPC;

public sealed class AutomationStatusIpcProvider : IDisposable
{
    private static readonly string PluginVersion = typeof(AutomationStatusIpcProvider).Assembly.GetName().Version?.ToString() ?? "0.0.0.0";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly ICallGateProvider<string> provider;
    private readonly ICallGateProvider<string> taskStatusProvider;
    private readonly Func<AutomationStatus> getStatus;

    public AutomationStatusIpcProvider(
        IDalamudPluginInterface pluginInterface,
        Func<AutomationStatus> getStatus)
    {
        this.getStatus = getStatus;
        provider = pluginInterface.GetIpcProvider<string>(AutomationStatusContract.Channel);
        provider.RegisterFunc(GetStatusJson);
        taskStatusProvider = pluginInterface.GetIpcProvider<string>(AutomationStatusContract.TaskStatusChannel);
        taskStatusProvider.RegisterFunc(GetTaskStatusJson);
    }

    private string GetStatusJson()
        => JsonSerializer.Serialize(getStatus(), JsonOptions);

    private string GetTaskStatusJson()
        => JsonSerializer.Serialize(new { version = PluginVersion, tasking = getStatus().IsBusy }, JsonOptions);

    public void Dispose()
    {
        taskStatusProvider.UnregisterFunc();
        provider.UnregisterFunc();
    }
}
