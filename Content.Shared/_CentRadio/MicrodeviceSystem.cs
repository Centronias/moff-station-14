using Content.Shared.Interaction;

namespace Content.Shared._CentRadio;

/// This system implements various glue things related to <see cref="MicrodeviceComponent"/>, as that component doesn't
/// imply any behavior on its own.
public sealed partial class MicrodeviceSystem : EntitySystem
{
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private MicrodeviceContainerSystem _mdContainer = default!;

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
