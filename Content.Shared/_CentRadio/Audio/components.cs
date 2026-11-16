using Robust.Shared.GameStates;

namespace Content.Shared._CentRadio.Audio;

/// This component produces outputs from speech it hears.
[RegisterComponent, NetworkedComponent]
public sealed partial class MicrophoneComponent : Component, IMicrodevice
{
    [DataField] public MicrodeviceOutput Output = new("audio");

    IEnumerable<MicrodeviceOutput> IMicrodevice.Outputs => [Output];
}

/// This component produces speech from inputs its given.
[RegisterComponent, NetworkedComponent, Access(typeof(SpeakerSystem))]
public sealed partial class SpeakerComponent : Component, IMicrodevice
{
    [DataField] public MicrodeviceInput Input = new("audio");

    IEnumerable<MicrodeviceInput> IMicrodevice.Inputs => [Input];
}
