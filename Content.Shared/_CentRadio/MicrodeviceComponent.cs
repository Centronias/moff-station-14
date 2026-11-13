using Robust.Shared.GameStates;

namespace Content.Shared._CentRadio;

/// This marker component just indicates its owner is a Microdevice.
[RegisterComponent, NetworkedComponent, Access(typeof(MicrodeviceSystem))]
public sealed partial class MicrodeviceComponent : Component;
