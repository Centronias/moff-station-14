using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Linq;
using Content.Shared._CentRadio.ComponentExposure;
using Content.Shared._CentRadio.Ui;
using Content.Shared._Moffstation.Extensions;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Containers;
using Robust.Shared.Timing;

namespace Content.Shared._CentRadio;

public sealed partial class MicrodeviceContainerSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;

    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private MicrodeviceSystem _microdevice = default!;

    [Dependency] private EntityQuery<MicrodeviceComponent> _microdeviceQuery;

    [Dependency] private EntityQuery<MicrodeviceExposingComponentsOnContainerComponent> _exposingQuery;

    [Dependency] private EntityQuery<HandsComponent> _handsQuery;
    [Dependency] private EntityQuery<MicrodeviceContainerComponent> _mdContainerQuery;

    public override void Initialize()
    {
        Subs.BuiEvents<MicrodeviceContainerComponent>(
            MicrodeviceContainerUiKey.Key,
            subs =>
            {
                subs.Event<MicrodeviceInsertPressedMessage>(OnInsertMessage);
                subs.Event<MicrodeviceEjectPressedMessage>(OnEjectMessage);
                subs.Event<MicrodeviceSetConnectionMessage>(OnSetConnectionMessage);
                subs.Event<BoundUIOpenedEvent>(OnUiOpened);
            }
        );
    }

    [SubscribeLocalEvent]
    private void OnComponentStartup(Entity<MicrodeviceContainerComponent> entity, ref ComponentStartup args) =>
        EnsureContainers(entity);

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<MicrodeviceContainerComponent> entity, ref MapInitEvent args) =>
        EnsureEmptySlot(entity);

    [SubscribeLocalEvent]
    private void OnAfterAutoHandleState(
        Entity<MicrodeviceContainerComponent> entity,
        ref AfterAutoHandleStateEvent args
    )
    {
        EnsureContainers(entity);
        UpdateUi(entity);
    }

    [SubscribeLocalEvent]
    private void OnGetVerbs(Entity<MicrodeviceContainerComponent> entity, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || args.Hands == null)
            return;

        var user = args.User;
        args.Verbs.Add(
            MicrodeviceContainerComponent.ConfigureVerb,
            () => _ui.OpenUi(entity.Owner, MicrodeviceContainerUiKey.Key, user)
        );
    }

    private void OnUiOpened(Entity<MicrodeviceContainerComponent> entity, ref BoundUIOpenedEvent args) =>
        UpdateUi(entity);

    private void OnInsertMessage(Entity<MicrodeviceContainerComponent> entity,
        ref MicrodeviceInsertPressedMessage args)
    {
        if (entity.Comp.Containers.GetValueOrDefault(args.SlotId) is not { ContainedEntity: null } slot ||
            _handsQuery.ResolveOrNull(args.Actor, logMissing: false)?.AsNullable() is not { } hands ||
            !_hands.TryGetActiveItem(hands, out var heldNullable) ||
            heldNullable is not { } held)
            return;

        if (!_microdeviceQuery.HasComp(held))
        {
            _popup.PopupEntity(Loc.GetString("cent_loc-microdevice-container-insert-invalid"), entity, args.Actor);
            return;
        }

        if (_container.CanInsert(held, slot) &&
            _hands.CanDrop(hands, held))
        {
            _container.Insert(held, slot);
        }
    }

    private void OnEjectMessage(
        Entity<MicrodeviceContainerComponent> entity,
        ref MicrodeviceEjectPressedMessage args
    )
    {
        if (entity.Comp.Containers.GetValueOrDefault(args.SlotId) is { ContainedEntity: { } item } slot &&
            _container.Remove(item, slot))
        {
            _hands.PickupOrDrop(args.Actor, item);
        }
    }

    private void OnSetConnectionMessage(
        Entity<MicrodeviceContainerComponent> entity,
        ref MicrodeviceSetConnectionMessage args
    )
    {
        if (GetContainedMicrodevice(entity, args.InputSlotId) is not { } receiver ||
            !_microdevice.GetInputs(receiver).Contains(args.Input))
            return;

        var all = entity.Comp.Connections.Connections;
        var forReceiver = all.GetValueOrDefault(args.InputSlotId) ??
                          ImmutableDictionary<string, (string container, string output)>.Empty;

        if (args.Output is var (outputSlotId, output))
        {
            if (outputSlotId == args.InputSlotId ||
                GetContainedMicrodevice(entity, outputSlotId) is not { } transmitter ||
                !_microdevice.GetOutputs(transmitter).Contains(output))
                return;

            forReceiver = forReceiver.SetItem(args.Input.Name, (outputSlotId, output.Name));
        }
        else
        {
            forReceiver = forReceiver.Remove(args.Input.Name);
        }

        entity.Comp.Connections = new MicrodeviceConnections(
            forReceiver.IsEmpty ? all.Remove(args.InputSlotId) : all.SetItem(args.InputSlotId, forReceiver)
        );
        Dirty(entity);
        UpdateUi(entity);
    }

    /// Adds a slot if there are no empty ones.
    private void EnsureEmptySlot(Entity<MicrodeviceContainerComponent> entity)
    {
        // If there's already an empty slot, we don't need to do anything.
        if (entity.Comp.Containers.Values.Any(it => it.ContainedEntity == null))
            return;

        // Look for an ID that's not already in use. The way these IDs are generated (and iterating in reverse order)
        // _should_ mean we don't need to try a bunch of different IDs before finding one that's not in use.
        // Additionally, because we try count+1 IDs, we're guaranteed to find one that's not in use.
        for (var i = entity.Comp.Containers.Count; i >= 0; i--)
        {
            var id = $"{nameof(MicrodeviceContainerComponent)}-slot-{i}";
            if (!entity.Comp.Containers.ContainsKey(id))
            {
                entity.Comp.ContainerIds = [.. entity.Comp.ContainerIds, id];
                break;
            }
        }

        Dirty(entity);
        EnsureContainers(entity);
    }

    /// Ensures <see cref="MicrodeviceContainerComponent.Containers"/> is synched with <see cref="MicrodeviceContainerComponent.ContainerIds"/>.
    private void EnsureContainers(Entity<MicrodeviceContainerComponent> entity)
    {
        var containerComp = EnsureComp<ContainerManagerComponent>(entity);
        entity.Comp.Containers = entity.Comp.ContainerIds.ToFrozenDictionary(
            it => it,
            it => _container.EnsureContainer<ContainerSlot>(entity, it, containerComp)
        );
    }

    [SubscribeLocalEvent]
    private void OnGotInserted(
        Entity<MicrodeviceContainerComponent> entity,
        ref EntInsertedIntoContainerMessage args
    )
    {
        // Ignore changes to slots that aren't ours.
        if (!entity.Comp.Containers.ContainsKey(args.Container.ID))
            return;

        // Deal with `MicrodeviceExposingComponentsOnContainerComponent`
        if (!_timing.ApplyingState &&
            _exposingQuery.ResolveOrNull(args.Entity, logMissing: false) is { } exposing)
            ExposingGotInserted(exposing, entity, args.Container.ID);

        EnsureEmptySlot(entity);
        UpdateUi(entity);
    }

    [SubscribeLocalEvent]
    private void OnGotRemoved(
        Entity<MicrodeviceContainerComponent> entity,
        ref EntRemovedFromContainerMessage args
    )
    {
        // Ignore changes to slots that aren't ours.
        if (!entity.Comp.Containers.ContainsKey(args.Container.ID))
            return;

        // Deal with `MicrodeviceExposingComponentsOnContainerComponent`
        if (!_timing.ApplyingState &&
            !TerminatingOrDeleted(entity) &&
            _exposingQuery.ResolveOrNull(args.Entity, logMissing: false) is { } exposing)
            ExposingGotRemoved(exposing, entity, args.Container.ID);

        // TODO CENT dirty from here...
        // Drop every connection which involved the emptied slot, as either the receiver or the transmitter.
        var removedId = args.Container.ID;
        entity.Comp.Connections = new MicrodeviceConnections(
            entity.Comp.Connections.Connections
                .Where(it => it.Key != removedId)
                .ToImmutableDictionary(
                    it => it.Key,
                    it => it.Value.Where(input => input.Value.container != removedId).ToImmutableDictionary()
                )
                .Where(it => !it.Value.IsEmpty)
                .ToImmutableDictionary()
        );

        var lastEmptyId = entity.Comp.ContainerIds.LastOrDefault(id =>
            entity.Comp.Containers.GetValueOrDefault(id) is { ContainedEntity: null }
        );
        if (lastEmptyId != null &&
            entity.Comp.ContainerIds.Count(id => entity.Comp.Containers[id].ContainedEntity == null) > 1)
        {
            var removed = entity.Comp.Containers[lastEmptyId];
            entity.Comp.ContainerIds = entity.Comp.ContainerIds.Where(it => it != lastEmptyId).ToArray();
            _container.ShutdownContainer(removed);
            Dirty(entity, Comp<ContainerManagerComponent>(entity));
        }
        // TODO CENT ... to here

        Dirty(entity);
        EnsureContainers(entity);
        UpdateUi(entity);
    }

    /// Rebuilds the state of the open <see cref="MicrodeviceContainerUiKey.Key"/> UI and pushes it to the UI system.
    private void UpdateUi(Entity<MicrodeviceContainerComponent> entity)
    {
        var ids = entity.Comp.ContainerIds
            .Select(it => entity.Comp.Containers.GetValueOrDefault(it))
            .OfType<ContainerSlot>()
            // Empty slots last, otherwise in ID order, so the display doesn't depend on `Containers`' iteration order.
            .OrderBy(it => it.ContainedEntity == null)
            .ThenBy(it => it.ID, StringComparer.Ordinal)
            .ToList();

        var names = ids
            .Select(slot => slot.ContainedEntity is { } device ? MetaData(device).EntityName : null)
            .ToList();

        var slots = ImmutableArray.CreateBuilder<MicrodeviceSlotData>(ids.Count);
        for (var i = 0; i < ids.Count; i++)
        {
            var slot = ids[i];
            var inputs = ImmutableArray.CreateBuilder<MicrodeviceInputData>();
            if (GetContainedMicrodevice(entity, slot.ID) is { } receiver)
            {
                foreach (var input in _microdevice.GetInputs(receiver))
                {
                    var options = new List<MicrodeviceOutputOption>();
                    for (var j = 0; j < ids.Count; j++)
                    {
                        if (j == i ||
                            GetContainedMicrodevice(entity, ids[j].ID) is not { } transmitter ||
                            DisplayName(names, j) is not { } transmitterName)
                            continue;

                        foreach (var output in _microdevice.GetOutputs(transmitter))
                        {
                            options.Add(new MicrodeviceOutputOption(ids[j].ID, output, transmitterName));
                        }
                    }

                    int? selected = null;
                    if (GetConnectedOutput(entity, slot.ID, input) is var (_, outputSlotId, connectedOutput))
                    {
                        var found = options.FindIndex(it => it.SlotId == outputSlotId && it.Output == connectedOutput);
                        selected = found == -1 ? null : found;
                    }

                    inputs.Add(new MicrodeviceInputData(input, options.ToImmutableArray(), selected));
                }
            }

            slots.Add(new MicrodeviceSlotData(
                slot.ID,
                slot.ContainedEntity is { } contained ? GetNetEntity(contained) : null,
                DisplayName(names, i),
                inputs.ToImmutable()
            ));
        }

        _ui.SetUiState(
            entity.Owner,
            MicrodeviceContainerUiKey.Key,
            new MicrodeviceContainerBuiState(slots.ToImmutable())
        );
    }

    /// The name of the device at <paramref name="index"/>, numbered if another device has the same name.
    private string? DisplayName(List<string?> names, int index)
    {
        var name = names[index];
        if (name == null || names.Count(it => it == name) == 1)
            return name;

        return Loc.GetString(
            "cent_loc-microdevice-container-ui-device-numbered",
            ("name", name),
            ("number", names.Take(index + 1).Count(it => it == name))
        );
    }

    /// Yields all connections in <paramref name="entity"/> as a flat iteration of input-output tuples.
    private static IEnumerable<(
        string outputSlotId,
        MicrodeviceOutput,
        string inputSlotId,
        MicrodeviceInput
        )> AllConnections(Entity<MicrodeviceContainerComponent> entity)
    {
        foreach (var (inputSlotId, connections) in entity.Comp.Connections.Connections)
        {
            foreach (var (input, (outputSlotId, output)) in connections)
            {
                yield return (outputSlotId, new(output), inputSlotId, new(input));
            }
        }
    }

    /// <inheritdoc/>
    public override void Update(float frameTime)
    {
        // Processes enqueued data, raising events on contained microdevices which should receive the data.
        foreach (var entity in EntityQueryEnumerator<MicrodeviceContainerComponent>())
        {
            // Avoid allocating an iterator if there's nothing to iterate over.
            if (entity.Comp.Queue.TotalCount == 0)
                continue;

            foreach (var (data, source, output) in entity.Comp.Queue.DrainAndSwap())
            {
                foreach (var (receiver, _, input) in GetConnectedInputs(entity, source, output))
                {
                    data.RaiseSelf(EntityManager.EventBus, entity, input, receiver);
                }
            }
        }
    }
}
