using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using VERMAXION.Services;

namespace VERMAXION.Windows;

internal sealed class ItemRequestHandinWindow : Window
{
    private readonly ItemRequestHandin handin;

    internal ItemRequestHandinWindow(ItemRequestHandin handin)
        : base("Filling item request###VermaxionItemRequest",
            ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing)
    {
        this.handin = handin;
        IsOpen = true;
        ShowCloseButton = false;
        RespectCloseHotkey = false;
    }

    public override bool DrawConditions() => handin.IsFilling;

    public override void Draw()
    {
        if (UIConstants.Button("Cancel"))
            _ = Plugin.Framework.RunOnFrameworkThread(handin.CancelFill);
    }
}
