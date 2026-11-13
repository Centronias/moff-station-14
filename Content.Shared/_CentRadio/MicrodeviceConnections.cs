using System.Linq;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Serialization.Markdown;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Sequence;
using Robust.Shared.Serialization.Markdown.Validation;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Serialization.TypeSerializers.Interfaces;

namespace Content.Shared._CentRadio;

/// A connection from one container's output to another container's input, by container id.
[Serializable, NetSerializable]
public readonly record struct MicrodeviceConnection(
    string OutputContainer,
    MicrodeviceOutput Output,
    string InputContainer,
    MicrodeviceInput Input
);

/// The connections of a microdevice container as written in YAML. Treated as immutable.
[Serializable, NetSerializable]
public sealed class MicrodeviceConnections(MicrodeviceConnection[] connections)
{
    public readonly MicrodeviceConnection[] Connections = connections;

    public MicrodeviceConnections() : this([])
    {
    }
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
        var connections = new List<MicrodeviceConnection>();
        foreach (var (inputContainer, containerNode) in node)
        {
            foreach (var (inputName, sourceNode) in (MappingDataNode)containerNode)
            {
                var source = (SequenceDataNode)sourceNode;
                connections.Add(new MicrodeviceConnection(
                    ((ValueDataNode)source[0]).Value,
                    new MicrodeviceOutput(((ValueDataNode)source[1]).Value),
                    inputContainer,
                    new MicrodeviceInput(inputName)
                ));
            }
        }

        return new MicrodeviceConnections(connections.ToArray());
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
        foreach (var connection in value.Connections)
        {
            if (!node.TryGet<MappingDataNode>(connection.InputContainer, out var inputs))
            {
                inputs = new MappingDataNode();
                node.Add(connection.InputContainer, inputs);
            }

            inputs[connection.Input.Name] = new SequenceDataNode(
                connection.OutputContainer,
                connection.Output.Name
            );
        }

        return node;
    }

    // Shallow copy of immutable record structs.
    public MicrodeviceConnections CreateCopy(
        ISerializationManager serializationManager,
        MicrodeviceConnections source,
        IDependencyCollection dependencies,
        SerializationHookContext hookCtx,
        ISerializationContext? context = null
    ) => new([.. source.Connections]);
}
