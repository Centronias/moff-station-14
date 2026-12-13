using System.Collections.Frozen;
using Content.Shared._CentRadio.ComponentExposure;
using Content.Shared._Moffstation.Extensions;
using Robust.Shared.Containers;
using Robust.Shared.GameStates;

namespace Content.Shared._CentRadio;

/// Creates a microcomponent "network" in the owner entity.
// TODO CENT Field deltas
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true), Access(typeof(MicrodeviceContainerSystem))]
public sealed partial class MicrodeviceContainerComponent : Component
{
    /// The IDs of containers which comprise this "network". Slots are added and removed as microdevices are
    /// inserted and ejected, so this only seeds the initial slots.
    [DataField("containers"), AutoNetworkedField]
    public string[] ContainerIds = [];

    /// <see cref="ContainerIds"/>, instantiated.
    [ViewVariables]
    public FrozenDictionary<string, ContainerSlot> Containers = FrozenDictionary<string, ContainerSlot>.Empty;

    /// The description of connections between <see cref="Containers"/>.
    [DataField, AutoNetworkedField]
    public MicrodeviceConnections Connections = MicrodeviceConnections.Empty;

    /// THe maximum number of events that can be put into <see cref="Queue"/> before they start getting dropped.
    /// <remarks>This is used to avoid overloading the game engine and also try to prevent infinite loops.</remarks>
    [DataField, AutoNetworkedField]
    public int MaxQueuedEvents = 10;

    /// The data current queued to be sent to other microdevices in this network.
    [ViewVariables]
    public readonly SwapQueue<QueueOutput> Queue = new();

    /// The type of elements in <see cref="Queue"/>.
    public readonly record struct QueueOutput(
        IMicrodeviceData Data,
        string SourceSlot,
        MicrodeviceOutput Output
    );

    public static readonly VerbInfo ConfigureVerb =
        VerbInfo.Build("cent_loc-microdevice-container-configure", icon: "insert");

    /// <see cref="MicrodeviceComponent">Microdevices</see> which <see cref="MicrodeviceExposingComponentsOnContainerComponent">
    /// add components to this container</see> keep track of which components have been added by which entity using this
    /// dictionary.
    /// <br/>
    /// We map <c>string</c> <see cref="BaseContainer.ID">container ID</see>s to another mapping of <see cref="ComponentRegistration.Name">
    /// component names</see> to arbitrary data. The arbitrary data is whatever that particular component type needs to
    /// properly clean up the component (or part of a component!) that was added when the microdevice in the indicated
    /// container was added.
    [DataField, AutoNetworkedField]
    public Dictionary<string, Dictionary<string, object>> MicrodeviceExposedComponentAdditionData = new();
}
