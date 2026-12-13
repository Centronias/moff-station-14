using Robust.Shared.GameStates;

namespace Content.Shared._CentRadio.Audio;

/// This component produces outputs from speech it hears.
[RegisterComponent, NetworkedComponent]
public sealed partial class MicrophoneComponent : Component, IMicrodevice
{
    /// The output "port" this microphone sends speech from. Its name is used to build a loc ID, see
    /// <see cref="MicrodeviceOutput"/>.
    [DataField] public MicrodeviceOutput Output = new("audio");

    IEnumerable<MicrodeviceOutput> IMicrodevice.Outputs => [Output];
}

/// This component produces speech from inputs its given.
[RegisterComponent, NetworkedComponent, Access(typeof(SpeakerSystem))]
public sealed partial class SpeakerComponent : Component, IMicrodevice
{
    /// The input "port" this speaker receives speech on. Its name is used to build a loc ID, see
    /// <see cref="MicrodeviceInput"/>.
    [DataField] public MicrodeviceInput Input = new("audio");

    IEnumerable<MicrodeviceInput> IMicrodevice.Inputs => [Input];
}
