using System.Collections.Immutable;
using System.Linq;
using Content.Shared._Moffstation.Extensions;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Serialization.Markdown;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Sequence;
using Robust.Shared.Serialization.Markdown.Validation;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Serialization.TypeSerializers.Interfaces;
using Robust.Shared.Utility;

namespace Content.Shared._CentRadio;

/// Serializable representation of connections in a <see cref="MicrodeviceContainerComponent"/>.
[Serializable, NetSerializable]
public readonly record struct MicrodeviceConnections(
    ImmutableDictionary<string, ImmutableDictionary<string, (string container, string output)>> Connections
)
{
    public static readonly MicrodeviceConnections Empty = new(
        ImmutableDictionary<string, ImmutableDictionary<string, (string container, string output)>>.Empty
    );
}

/// Reads/writes connections keyed by the receiving side, since an output can feed many inputs but an input has one
/// source:
/// <code>
/// receiver-container:
///   receiver-input: [ transmitter-container, transmitter-output ]
/// </code>
[TypeSerializer]
public sealed class MicrodeviceConnectionsSerializer :
    ITypeSerializer<MicrodeviceConnections, MappingDataNode>,
    ITypeCopyCreator<MicrodeviceConnections>
{
    public ValidationNode Validate(
        ISerializationManager serializationManager,
        MappingDataNode node,
        IDependencyCollection dependencies,
        ISerializationContext? context = null
    )
    {
        var containers = new Dictionary<ValidationNode, ValidationNode>();
        foreach (var (containerKey, containerNode) in node)
        {
            var containerKeyNode = new ValidatedValueNode(new ValueDataNode(containerKey));
            if (containerNode is not MappingDataNode inputs)
            {
                containers.Add(
                    containerKeyNode,
                    new ErrorNode(containerNode, "Expected a mapping of input names to sources.")
                );
                continue;
            }

            var validatedInputs = new Dictionary<ValidationNode, ValidationNode>();
            foreach (var (inputKey, sourceNode) in inputs)
            {
                validatedInputs.Add(new ValidatedValueNode(new ValueDataNode(inputKey)), ValidateSource(sourceNode));
            }

            containers.Add(containerKeyNode, new ValidatedMappingNode(validatedInputs));
        }

        return new ValidatedMappingNode(containers);
    }

    private static ValidationNode ValidateSource(DataNode node) =>
        node is SequenceDataNode { Sequence: { Count: 2 } items } && items.All(it => it is ValueDataNode)
            ? new ValidatedSequenceNode([.. items.Select(ValidationNode (it) => new ValidatedValueNode(it))])
            : new ErrorNode(node, "Expected [transmitter container, transmitter output].");

    public MicrodeviceConnections Read(
        ISerializationManager serializationManager,
        MappingDataNode node,
        IDependencyCollection dependencies,
        SerializationHookContext hookCtx,
        ISerializationContext? context = null,
        ISerializationManager.InstantiationDelegate<MicrodeviceConnections>? instanceProvider = null
    )
    {
        var connections = new Dictionary<string, Dictionary<string, (string, string)>>();
        foreach (var (inputContainer, containerNode) in node)
        {
            if (containerNode is not MappingDataNode cn)
                continue;

            foreach (var (inputName, sourceNode) in cn)
            {
                if (sourceNode is not SequenceDataNode source ||
                    !source.TryGetValue(0, out var sourceContainer) ||
                    sourceContainer is not ValueDataNode sc ||
                    !source.TryGetValue(1, out var sourceOutput) ||
                    sourceOutput is not ValueDataNode so)
                    continue;

                if (!connections.TryGetValue(inputContainer, out var outputs))
                    // You have read this line, now you are cursed with the knowledge of this eldritch technique.
                    outputs = connections[inputContainer] = new();

                outputs[inputName] = (sc.Value, so.Value);
            }
        }

        return new MicrodeviceConnections(
            connections.ToImmutableDictionary(
                it => it.Key,
                kv => kv.Value.ToImmutableDictionary()
            )
        );
    }

    public DataNode Write(
        ISerializationManager serializationManager,
        MicrodeviceConnections value,
        IDependencyCollection dependencies,
        bool alwaysWrite = false,
        ISerializationContext? context = null
    )
    {
        var node = new MappingDataNode();
        foreach (var (inputContainer, values) in value.Connections)
        {
            var n = new MappingDataNode();
            foreach (var (input, (outputContainer, output)) in values)
            {
                n[input] = new SequenceDataNode(outputContainer, output);
            }

            node[inputContainer] = n;
        }

        return node;
    }

    // It's immutable, so we just return it.
    public MicrodeviceConnections CreateCopy(
        ISerializationManager serializationManager,
        MicrodeviceConnections source,
        IDependencyCollection dependencies,
        SerializationHookContext hookCtx,
        ISerializationContext? context = null
    ) => source;
}
