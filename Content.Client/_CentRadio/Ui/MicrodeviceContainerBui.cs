using Content.Client.Examine;
using Content.Shared._CentRadio.Ui;
using Content.Shared.Input;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._CentRadio.Ui;

[UsedImplicitly]
public sealed partial class MicrodeviceContainerBui(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [Dependency] private ExamineSystem _examine = default!;

    [ViewVariables]
    private MicrodeviceContainerWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<MicrodeviceContainerWindow>();
        _window.OnInsertPressed += slotId => SendPredictedMessage(new MicrodeviceInsertPressedMessage(slotId));
        _window.OnEjectPressed += slotId => SendPredictedMessage(new MicrodeviceEjectPressedMessage(slotId));
        _window.OnEntityKeyBindDown += OnEntityKeyBindDown;
        _window.OnConnectionSelected += (slotId, input, option) =>
            SendPredictedMessage(
                new MicrodeviceSetConnectionMessage(
                    slotId,
                    input,
                    option is { } o ? (o.SlotId, o.Output) : null
                )
            );
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is MicrodeviceContainerBuiState cast)
            _window?.SetSlots(cast.Slots);
    }

    private void OnEntityKeyBindDown(EntityUid device, GUIBoundKeyEventArgs args)
    {
        if (args.Function != ContentKeyFunctions.ExamineEntity)
            return;

        _examine.DoExamine(device);
        args.Handle();
    }
}
