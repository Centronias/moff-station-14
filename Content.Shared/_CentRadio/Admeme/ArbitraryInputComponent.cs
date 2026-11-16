using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._CentRadio.Admeme;

/// A component which transforms received <see cref="SubmitArbitraryInputMsg"/> into output <see cref="IMicrodeviceData.Text"/>.
[RegisterComponent, NetworkedComponent, Access(typeof(ArbitraryInputSystem))]
public sealed partial class ArbitraryInputComponent : Component, IMicrodevice
{
    [DataField] public MicrodeviceOutput Output = new("data");

    IEnumerable<MicrodeviceOutput> IMicrodevice.Outputs => [Output];
}

/// Message sent by the UI associated with <see cref="ArbitraryInputComponent"/> when submitting input from the UI to be
/// handled as microdevice data.
[Serializable, NetSerializable]
public sealed partial class SubmitArbitraryInputMsg(string input) : BoundUserInterfaceMessage
{
    public readonly string Input = input;
}

/// Key for the UI associated with <see cref="ArbitraryInputComponent"/>
[Serializable, NetSerializable]
public enum ArbitraryInputUiKey : byte { Key }
