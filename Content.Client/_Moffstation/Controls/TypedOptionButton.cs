using System.Runtime.CompilerServices;
using Content.Shared._Moffstation.Extensions;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Moffstation.Controls;

/// <summary>
/// Not actually a control, but rather an adapter around <see cref="OptionButton"/>, this type is used to enforce
/// type-safety on <see cref="OptionButton"/>'s metadata. It includes helpers for setting and interacting with the
/// metadata via a sane API.
/// </summary>
/// <typeparam name="T">The metadata's type</typeparam>
public sealed class TypedOptionButton<T>
{
    /// <see cref="OptionButton.OnItemSelected"/>, with the selected item's metadata.
    public event Action<OptionButton.ItemSelectedEventArgs, T>? OnItemSelected;

    private readonly OptionButton _inner;

    /// Constructs this adapter type around <paramref name="inner"/>. This does not affect the underlying control.
    public TypedOptionButton(OptionButton inner)
    {
        _inner = inner;
        _inner.OnItemSelected += OnInnerOnItemSelected;
    }

    /// A convenience for adding many items to <see cref="_inner"/> at once.
    /// <seealso cref="AddItem"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AddItems(IEnumerable<(string label, T metadata, int id)> items)
    {
        foreach (var (label, metadata, id) in items)
        {
            AddItem(label, metadata, id);
        }
    }

    /// Adds an item to the underlying control with the given parts.
    /// <seealso cref="OptionButton.AddItem(string, int?)"/>
    /// <seealso cref="OptionButton.SetItemMetadata"/>
    public void AddItem(string label, T metadata, int id)
    {
        _inner.AddItem(label, id);
        if (metadata != null)
        {
            _inner.SetItemMetadata(_inner.GetIdx(id), metadata);
        }
    }

    private void OnInnerOnItemSelected(OptionButton.ItemSelectedEventArgs args)
    {
        var raw = _inner.GetItemMetadata(_inner.GetIdx(args.Id));

        switch (raw)
        {
            case T metadata:
                OnItemSelected?.Invoke(args, metadata);
                break;
            case null when default(T) == null:
#pragma warning disable CS8604 // `T` is nullable here
                OnItemSelected?.Invoke(args, default);
#pragma warning restore CS8604
                break;
            default:
                IoCManager.Resolve<ILogManager>()
                    .GetSawmill(nameof(TypedOptionButton<>))
                    .AssertOrLogError(
                        $"Expected metadata to be of type {typeof(T).Name}, was actually {raw?.GetType().Name}"
                    );
                break;
        }
    }
}
