using System.Collections.Immutable;
using Robust.Shared.Serialization;

namespace Content.Shared._CentRadio.Ui;

/// Key for the UI which inserts, ejects, and connects the microdevices in a <see cref="MicrodeviceContainerComponent"/>.
[Serializable, NetSerializable]
public enum MicrodeviceContainerUiKey : byte { Key }

/// The slots of a <see cref="MicrodeviceContainerComponent"/>, in the order they should be displayed.
[Serializable, NetSerializable]
public sealed class MicrodeviceContainerBuiState(ImmutableArray<MicrodeviceSlotData> slots) : BoundUserInterfaceState
{
    public readonly ImmutableArray<MicrodeviceSlotData> Slots = slots;
}

/// A slot in a microdevice container and the microdevice in it, as shown in the UI.
[Serializable, NetSerializable]
public readonly record struct MicrodeviceSlotData(
    string SlotId,
    NetEntity? Device,
    string? DeviceName,
    ImmutableArray<MicrodeviceInputData> Inputs
);

/// An input of a microdevice, the outputs it could be connected to, and the index of the one it's connected to.
[Serializable, NetSerializable]
public readonly record struct MicrodeviceInputData(
    MicrodeviceInput Input,
    ImmutableArray<MicrodeviceOutputOption> Options,
    int? SelectedOption
);

/// An output that an input can be connected to, as shown in the UI.
[Serializable, NetSerializable]
public readonly record struct MicrodeviceOutputOption(string SlotId, MicrodeviceOutput Output, string DeviceName);

/// Sent by the UI when the the UI's insert button is pressed.
[Serializable, NetSerializable]
public sealed class MicrodeviceInsertPressedMessage(string slotId) : BoundUserInterfaceMessage
{
    public readonly string SlotId = slotId;
}

/// Sent by the UI when the UI's eject button is pressed.
[Serializable, NetSerializable]
public sealed class MicrodeviceEjectPressedMessage(string slotId) : BoundUserInterfaceMessage
{
    public readonly string SlotId = slotId;
}

/// Sent by the UI to modify a connection. A null <paramref name="output"/> disconnects the input.
[Serializable, NetSerializable]
public sealed class MicrodeviceSetConnectionMessage(
    string inputSlotId,
    MicrodeviceInput input,
    (string slotId, MicrodeviceOutput output)? output
) : BoundUserInterfaceMessage
{
    public readonly string InputSlotId = inputSlotId;
    public readonly MicrodeviceInput Input = input;
    public readonly (string slotId, MicrodeviceOutput output)? Output = output;
}
