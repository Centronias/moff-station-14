namespace Content.Shared._CentRadio;

/// An even raised to collect <see cref="MicrodeviceInput"/>s on an entity.
[ByRefEvent] public readonly record struct GetMicrodeviceInputsEvent(HashSet<MicrodeviceInput> Inputs);

/// An even raised to collect <see cref="MicrodeviceOutput"/>s on an entity.
[ByRefEvent] public readonly record struct GetMicrodeviceOutputsEvent(HashSet<MicrodeviceOutput> Outputs);
