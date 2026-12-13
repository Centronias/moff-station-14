using Content.Shared._CentRadio.Cassette;
using Robust.Shared.Prototypes;

namespace Content.Shared._CentRadio.ComponentExposure;

public sealed partial class MicrodeviceExposingCassetteContainerHandler :
    NoDataMicrodeviceExposingComponentHandler<CassetteContainerComponent>
{
    protected override void InsertNoData(
        Entity<MicrodeviceContainerComponent> container,
        EntityPrototype.ComponentRegistryEntry entry
    )
    {
    }

    protected override void RemoveNoData(Entity<MicrodeviceContainerComponent, CassetteContainerComponent> container)
    {
    }
}
