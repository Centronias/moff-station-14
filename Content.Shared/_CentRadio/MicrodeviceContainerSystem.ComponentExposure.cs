using Content.Shared._CentRadio.ComponentExposure;
using Content.Shared._Moffstation.Extensions;
using Robust.Shared.Utility;

namespace Content.Shared._CentRadio;

public sealed partial class MicrodeviceContainerSystem
{
    private void ExposingGotInserted(
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        Entity<MicrodeviceContainerComponent> container,
        string containerId
    )
    {
        DebugTools.Assert(
            !container.Comp.MicrodeviceExposedComponentAdditionData.ContainsKey(containerId),
            $"Microdevice {ToPrettyString(microdevice)} was inserted into {ToPrettyString(container)} (containerId=\"{containerId}\", but the container already had {nameof(MicrodeviceContainerComponent.MicrodeviceExposedComponentAdditionData)} for that container!"
        );

        var data = new Dictionary<string, object>();
        foreach (var (cn, entry) in microdevice.Comp.Components)
        {
            var compName = new CompName(cn, EntityManager.ComponentFactory);
            var ev = new MicrodeviceExposingComponentInsertedEvent(
                container,
                microdevice,
                compName,
                entry
            );
            RaiseLocalEvent(container, ref ev);

            DebugTools.Assert(ev.Handled);
            DebugTools.AssertNotNull(ev.Data);

            if (ev.Data is not { } handlerData)
                continue;

            data.Add(compName, handlerData);
        }

        container.Comp.MicrodeviceExposedComponentAdditionData.Add(containerId, data);
    }

    private void ExposingGotRemoved(
        Entity<MicrodeviceExposingComponentsOnContainerComponent> microdevice,
        Entity<MicrodeviceContainerComponent> container,
        string containerId
    )
    {
        if (!container.Comp.MicrodeviceExposedComponentAdditionData.TryGetValue(containerId, out var compAdditionData))
        {
            DebugTools.Assert(microdevice.Comp.Components.Count == 0,
                $"Microdevice {ToPrettyString(microdevice)} was removed from {ToPrettyString(container)} (containerId=\"{containerId}\", but the container did not have any {nameof(MicrodeviceContainerComponent.MicrodeviceExposedComponentAdditionData)} for that container!"
            );
            return;
        }

        foreach (var (cn, entry) in microdevice.Comp.Components)
        {
            var compName = new CompName(cn, EntityManager.ComponentFactory);
            if (compAdditionData.GetValueOrDefault(compName) is not { } handlerData)
            {
                Log.AssertOrLogError("Missing data for component that was expected to have been added");
                continue;
            }

            var ev = new MicrodeviceExposingComponentRemovedEvent(
                container,
                microdevice,
                compName,
                entry,
                handlerData
            );
            RaiseLocalEvent(container, ref ev);

            DebugTools.Assert(ev.Handled);

            compAdditionData.Remove(compName);
        }

        DebugTools.Assert(compAdditionData.Count == 0, "didn't clear all added components");

        container.Comp.MicrodeviceExposedComponentAdditionData.Remove(containerId);
    }

    private readonly record struct DefaultNoData;

    [SubscribeLocalEvent]
    private void DefaultOnInserted(
        Entity<MicrodeviceContainerComponent> container,
        ref MicrodeviceExposingComponentInsertedEvent args
    )
    {
        var comp = EntityManager.ComponentFactory.GetRegistration(args.CompName);

        if (args.Handled)
        {
            DebugTools.Assert(HasComp(container, comp.Type));
            return;
        }

        if (HasComp(container, comp.Type))
        {
            DebugTools.Assert($"{ToPrettyString(container)} already has {args.CompName}");
            return;
        }

        EntityManager.AddComponent(container, args.ComponentRegistryEntry);
        args.Data = new DefaultNoData();
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void DefaultOnRemoved(
        Entity<MicrodeviceContainerComponent> container,
        ref MicrodeviceExposingComponentRemovedEvent args
    )
    {
        var comp = EntityManager.ComponentFactory.GetRegistration(args.CompName);

        if (args.Handled)
        {
            DebugTools.Assert(args.Data is not DefaultNoData);
            DebugTools.Assert(!HasComp(container, comp.Type));
            return;
        }

        DebugTools.Assert(args.Data is DefaultNoData);
        DebugTools.Assert(RemCompDeferred(container, comp.Type));
        args.Handled = true;
    }
}
