using System;
using System.Linq;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.System.String;

namespace VERMAXION.Services;

public static class CommandHelper
{
    public static void SendCommand(string command) => TrySendCommand(command);

    public static unsafe bool TrySendCommand(string command)
    {
        try
        {
            var name = command.AsSpan().TrimStart();
            var delimiter = name.IndexOfAny(' ', '\t');
            if (delimiter >= 0) name = name[..delimiter];
            if (name.Equals("/rotation", StringComparison.OrdinalIgnoreCase))
                return Plugin.PluginInterface.InstalledPlugins.Any(plugin => plugin.IsLoaded && plugin.InternalName == "RotationSolver")
                    && Plugin.CommandManager.Commands.ContainsKey("/rotation") && Plugin.CommandManager.ProcessCommand(command);

            Plugin.Log.Debug($"[CommandHelper] Sending command: {command}");
            
            if (Plugin.CommandManager.ProcessCommand(command))
            {
                Plugin.Log.Debug($"[CommandHelper] CommandManager processed: {command}");
                return true;
            }

            var uiModule = UIModule.Instance();
            if (uiModule == null)
            {
                Plugin.Log.Error("UIModule is null, cannot send command");
                return false;
            }

            var utf8String = Utf8String.FromString(command);
            try
            {
                uiModule->ProcessChatBoxEntry(utf8String, nint.Zero);
            }
            finally
            {
                utf8String->Dtor(true);
            }
            Plugin.Log.Debug($"[CommandHelper] Sent via UIModule: {command}");
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.Error($"Command failed [{command}]: {ex.Message}");
            return false;
        }
    }
}
