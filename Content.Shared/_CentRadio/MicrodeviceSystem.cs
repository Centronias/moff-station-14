using Content.Shared.Interaction;
using JetBrains.Annotations;

namespace Content.Shared._CentRadio;

/// This system implements various glue things related to <see cref="MicrodeviceComponent"/>, as that component doesn't
/// imply any behavior on its own.
/// <seealso cref="OutputtingMicrodeviceSystem{T}"/>
/// <seealso cref="ReceivingMicrodeviceSystem{T}"/>
public sealed partial class MicrodeviceSystem : EntitySystem
{
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private MicrodeviceContainerSystem _mdContainer = default!;

    /// Gets all of the <see cref="MicrodeviceInput"/>s declared on this component.
    [PublicAPI]
    public IEnumerable<MicrodeviceInput> GetInputs(Entity<MicrodeviceComponent> device)
    {
        var ev = new GetMicrodeviceInputsEvent(new());
        RaiseLocalEvent(device, ref ev);
        return ev.Inputs;
    }

    /// Gets all of the <see cref="MicrodeviceOutput"/>s declared on this component.
    [PublicAPI]
    public IEnumerable<MicrodeviceOutput> GetOutputs(EntityUid device)
    {
        var ev = new GetMicrodeviceOutputsEvent(new());
        RaiseLocalEvent(device, ref ev);
        return ev.Outputs;
    }

    /// Makes a microdevice that's in a <see cref="MicrodeviceContainerComponent"/> as accessible as that container.
    [SubscribeLocalEvent]
    private void OnAccessibleOverride(Entity<MicrodeviceComponent> entity, ref AccessibleOverrideEvent args)
    {
        if (args.Handled ||
            _mdContainer.GetContainingMdContainerOrNull(entity)?.containingEnt is not { } container)
            return;

        args.Accessible = _interaction.CanAccess(args.User, container);
        args.Handled = true;
    }
}
