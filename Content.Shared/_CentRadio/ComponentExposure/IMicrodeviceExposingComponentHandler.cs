using System.Collections.Immutable;
using Content.Shared._Moffstation.Extensions;
using Robust.Shared.Prototypes;

namespace Content.Shared._CentRadio.ComponentExposure;

[ByRefEvent]
public record struct MicrodeviceExposingComponentInsertedEvent(
    Entity<MicrodeviceContainerComponent> Container,
    Entity<MicrodeviceExposingComponentsOnContainerComponent> Microdevice,
    CompName CompName,
    EntityPrototype.ComponentRegistryEntry ComponentRegistryEntry,
    ImmutableHashSet<CompName> CompsAddedByOtherMicrodevices,
    object? Data = null,
    bool Handled = false
);

[ByRefEvent]
public record struct MicrodeviceExposingComponentRemovedEvent(
    Entity<MicrodeviceContainerComponent> Container,
    Entity<MicrodeviceExposingComponentsOnContainerComponent> Microdevice,
    CompName CompName,
    EntityPrototype.ComponentRegistryEntry ComponentRegistryEntry,
    ImmutableHashSet<CompName> CompsAddedByOtherMicrodevices,
    object Data,
    bool Handled = false
);

public abstract partial class MicrodeviceExposingComponentHandlerSystem : EntitySystem
{
    public readonly record struct NoData;
}

public abstract partial class MicrodeviceExposingComponentHandlerSystem<T> : MicrodeviceExposingComponentHandlerSystem
    where T : Component
{
    [Dependency] protected EntityQuery<T> CompQuery;

    [SubscribeLocalEvent(before: [typeof(MicrodeviceContainerSystem)])]
    private void OnInserted(
        Entity<MicrodeviceContainerComponent> container,
        ref MicrodeviceExposingComponentInsertedEvent args
    )
    {
        if (args.ComponentRegistryEntry.Component is not T)
            return;

        if (args.Handled)
        {
            Log.AssertOrLogError("Already handled");
            return;
        }

        if (OnInserted(
                args.Container,
                args.Microdevice,
                args.CompName,
                args.ComponentRegistryEntry,
                args.CompsAddedByOtherMicrodevices
            ) is not { } data)
        {
            Log.AssertOrLogError("Didn't handle");
            return;
        }

        args.Data = data;
        args.Handled = true;
    }

    protected abstract object? OnInserted(
        Entity<MicrodeviceContainerComponent> container,
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        CompName compName,
        EntityPrototype.ComponentRegistryEntry componentRegistryEntry,
        ImmutableHashSet<CompName> compsAddedByOtherMicrodevices
    );

    [SubscribeLocalEvent(before: [typeof(MicrodeviceContainerSystem)])]
    private void OnRemoved(
        Entity<MicrodeviceContainerComponent> container,
        ref MicrodeviceExposingComponentRemovedEvent args
    )
    {
        if (args.ComponentRegistryEntry.Component is not T)
            return;

        if (args.Handled)
        {
            Log.AssertOrLogError("Already handled");
            return;
        }

        if (!CompQuery.TryComp(container, out var comp))
        {
            Log.AssertOrLogError("Missing component");
            return;
        }

        if (!OnRemoved(
                (args.Container, args.Container, comp),
                args.Microdevice,
                args.CompName,
                args.ComponentRegistryEntry,
                args.CompsAddedByOtherMicrodevices,
                args.Data
            ))
        {
            Log.AssertOrLogError("Didn't handle");
            return;
        }

        args.Handled = true;
    }

    protected abstract bool OnRemoved(
        Entity<MicrodeviceContainerComponent, T> container,
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        CompName compName,
        EntityPrototype.ComponentRegistryEntry componentRegistryEntry,
        ImmutableHashSet<CompName> compsAddedByOtherMicrodevices,
        object additionalData
    );
}

public abstract partial class TypedMicrodeviceExposingComponentHandlerSystem<T, TData> :
    MicrodeviceExposingComponentHandlerSystem<T> where T : Component where TData : notnull
{
    protected sealed override object? OnInserted(
        Entity<MicrodeviceContainerComponent> container,
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        CompName compName,
        EntityPrototype.ComponentRegistryEntry componentRegistryEntry,
        ImmutableHashSet<CompName> compsAddedByOtherMicrodevices
    ) => OnInsertTyped(container, microdevice, compName, componentRegistryEntry, compsAddedByOtherMicrodevices);

    protected abstract TData? OnInsertTyped(
        Entity<MicrodeviceContainerComponent> container,
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        CompName compName,
        EntityPrototype.ComponentRegistryEntry componentRegistryEntry,
        ImmutableHashSet<CompName> compsAddedByOtherMicrodevices
    );

    protected sealed override bool OnRemoved(
        Entity<MicrodeviceContainerComponent, T> container,
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        CompName compName,
        EntityPrototype.ComponentRegistryEntry componentRegistryEntry,
        ImmutableHashSet<CompName> compsAddedByOtherMicrodevices,
        object additionalData
    )
    {
        if (additionalData is not TData data)
        {
            Log.AssertOrLogError($"data is of type {additionalData.GetType().Name}, expected {typeof(TData).Name}");
            return false;
        }

        return OnRemoveTyped(container,
            microdevice,
            compName,
            componentRegistryEntry,
            compsAddedByOtherMicrodevices,
            data);
    }

    protected abstract bool OnRemoveTyped(
        Entity<MicrodeviceContainerComponent, T> container,
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        CompName compName,
        EntityPrototype.ComponentRegistryEntry componentRegistryEntry,
        ImmutableHashSet<CompName> compsAddedByOtherMicrodevices,
        TData additionalData
    );
}

public abstract partial class DupesOkayMicrodeviceExposingComponentHandlerSystem<T> :
    TypedMicrodeviceExposingComponentHandlerSystem<T, MicrodeviceExposingComponentHandlerSystem.NoData>
    where T : Component
{
    protected override NoData OnInsertTyped(
        Entity<MicrodeviceContainerComponent> container,
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        CompName compName,
        EntityPrototype.ComponentRegistryEntry componentRegistryEntry,
        ImmutableHashSet<CompName> compsAddedByOtherMicrodevices
    )
    {
        EntityManager.AddComponent(container, componentRegistryEntry);
        return new();
    }

    protected override bool OnRemoveTyped(
        Entity<MicrodeviceContainerComponent, T> container,
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        CompName compName,
        EntityPrototype.ComponentRegistryEntry componentRegistryEntry,
        ImmutableHashSet<CompName> compsAddedByOtherMicrodevices,
        NoData additionalData
    )
    {
        if (!compsAddedByOtherMicrodevices.Contains(compName))
        {
            RemCompDeferred<T>(container);
        }

        return true;
    }
}
