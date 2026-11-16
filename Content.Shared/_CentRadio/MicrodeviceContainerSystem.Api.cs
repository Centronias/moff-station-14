using System.Linq;
using Content.Shared._Moffstation.Extensions;
using JetBrains.Annotations;

namespace Content.Shared._CentRadio;

public sealed partial class MicrodeviceContainerSystem
{
    /// <summary>
    /// Enqueues a <see cref="IMicrodevice"/>'s output, causing it to be received by connected microdevices.
    /// </summary>
    /// <param name="source">The outputting microdevice</param>
    /// <param name="data">The output data</param>
    /// <param name="output">Which output the data is coming off of</param>
    /// <typeparam name="TMicrodevice">The type of microdevice</typeparam>
    /// <typeparam name="TData">The type of <paramref name="data"/></typeparam>
    /// <returns>True if the data was enqueued, false otherwise</returns>
    [PublicAPI]
    public bool Enqueue<TMicrodevice, TData>(
        Entity<TMicrodevice> source,
        TData data,
        MicrodeviceOutput output
    ) where TMicrodevice : Component, IMicrodevice where TData : IMicrodeviceData
    {
        if (_microdeviceQuery.ResolveOrNull(source) is not { } sourceMd ||
            GetContainingMdContainerOrNull(sourceMd) is not var (mdContainer, slot))
            return false;

        // TODO CENT Do something more when the connection is "overloaded"
        if (mdContainer.Comp.Queue.TotalCount >= mdContainer.Comp.MaxQueuedEvents)
            return false;

        mdContainer.Comp.Queue.Enqueue(new MicrodeviceContainerComponent.QueueOutput(data, slot, output));
        return true;
    }

    /// Gets the entity with <see cref="MicrodeviceContainerComponent"/> which contains the given microdevice
    /// <paramref name="entity"/>. Also returns the slot it's in, for other calls.
    [PublicAPI]
    public (Entity<MicrodeviceContainerComponent> containingEnt, string slotId)? GetContainingMdContainerOrNull(
        Entity<MicrodeviceComponent> entity
    )
    {
        foreach (var container in _container.GetContainingContainers(entity.Owner))
        {
            if (_mdContainerQuery.ResolveOrNull(container.Owner, logMissing: false) is { } mdContainer &&
                mdContainer.Comp.Containers.GetValueOrDefault(container.ID) is { } slot)
                return (mdContainer, slot.ID);
        }

        return null;
    }

    [PublicAPI]
    public IEnumerable<Entity<MicrodeviceComponent>> GetAllContainedMicrodevices(
        Entity<MicrodeviceContainerComponent> container
    ) => _microdeviceQuery.ResolveAll(container.Comp.Containers.Values.SelectMany(it => it.ContainedEntities));

    /// Gets the microdevice in the slot with the given ID, if any.
    [PublicAPI]
    public Entity<MicrodeviceComponent>? GetContainedMicrodevice(
        Entity<MicrodeviceContainerComponent> entity,
        string slotId
    ) => _microdeviceQuery.ResolveOrNull(entity.Comp.Containers.GetValueOrDefault(slotId)?.ContainedEntity);

    /// Gets the output connected to the given input, if any.
    [PublicAPI]
    public (Entity<MicrodeviceComponent>, string containerId, MicrodeviceOutput)? GetConnectedOutput(
        Entity<MicrodeviceContainerComponent> entity,
        string inputSlotId,
        MicrodeviceInput input
    )
    {
        foreach (var (outputSlotId, output, connInputSlotId, connInput) in AllConnections(entity))
        {
            if (inputSlotId == connInputSlotId &&
                input == connInput &&
                _microdeviceQuery.ResolveOrNull(entity.Comp.Containers.GetValueOrDefault(outputSlotId)?.ContainedEntity) is { } connected)
            {
                return (connected, outputSlotId, output);
            }
        }

        return null;
    }

    /// Gets the inputs connected to the given output, if any.
    [PublicAPI]
    public IEnumerable<(Entity<MicrodeviceComponent> entity, string inputSlotId, MicrodeviceInput input)>
        GetConnectedInputs(
            Entity<MicrodeviceContainerComponent> entity,
            string outputSlotId,
            MicrodeviceOutput output
        )
    {
        foreach (var (connOutputSlotId, connOutput, inputSlotId, input) in AllConnections(entity))
        {
            if (outputSlotId == connOutputSlotId &&
                output == connOutput &&
                _microdeviceQuery.ResolveOrNull(entity.Comp.Containers.GetValueOrDefault(inputSlotId)?.ContainedEntity) is { } connected)
            {
                yield return (connected, inputSlotId, input);
            }
        }
    }
}
