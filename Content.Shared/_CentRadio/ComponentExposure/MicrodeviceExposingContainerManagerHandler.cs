using System.Collections.Immutable;
using Content.Shared._Moffstation.Extensions;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Shared._CentRadio.ComponentExposure;

public sealed partial class MicrodeviceExposingContainerManagerHandler : TypedMicrodeviceExposingComponentHandlerSystem<
    ContainerManagerComponent,
    MicrodeviceExposingContainerManagerHandler.Data
>
{
    [Dependency] private SharedContainerSystem _container = default!;

    public readonly record struct Data(ImmutableArray<string> AddedContainerIds);

    protected override Data OnInsertTyped(
        Entity<MicrodeviceContainerComponent> container,
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        EntityPrototype.ComponentRegistryEntry componentRegistryEntry
    )
    {
        if (CompQuery.ResolveOrNull(container, logMissing: false) is { } containerMan)
        {
            // The container already has the component (shocking!!), so we need to merge containers on `entry` into it.
            // Instantiate the component using the component factory so that we get copies of the containers on it which
            // we can just steal.
            var containerManagerComponent =
                (ContainerManagerComponent)EntityManager.ComponentFactory.GetComponent(componentRegistryEntry);
            foreach (var (id, toAdd) in containerManagerComponent.Containers)
            {
                if (_container.HasContainer(containerMan, id, containerMan))
                {
                    Log.AssertOrLogError($"{ToPrettyString(container)} already has a container with ID=\"{id}\"");
                    continue;
                }

                containerMan.Comp.Containers[id] = toAdd;
                Dirty(containerMan);
            }
        }
        else
        {
            // There's no container manager already, so we can just naively add it.
            EntityManager.AddComponent(container, componentRegistryEntry);

            if (CompQuery.ResolveOrNull(container) is not { } cm)
                // idk, we just added the comp :shrug:
                throw new();

            containerMan = (container, cm);
        }

        // Note which containers this microdevice added.
        return new Data(containerMan.Comp.Containers.Keys.ToImmutableArray());
    }

    protected override bool OnRemoveTyped(
        Entity<MicrodeviceContainerComponent, ContainerManagerComponent> container,
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        EntityPrototype.ComponentRegistryEntry componentRegistryEntry,
        Data additionalData
    )
    {
        // Remove the containers we added.
        foreach (var id in additionalData.AddedContainerIds)
        {
            container.Comp2.Containers.Remove(id);
            Dirty(container, container.Comp2);
        }

        // And remove the whole component if there are no containers left in it.
        if (container.Comp2.Containers.Count == 0)
        {
            RemCompDeferred<ContainerManagerComponent>(container);
        }
    }
}
