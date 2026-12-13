using Content.Shared._CentRadio.Admeme;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._CentRadio.Admeme;

[UsedImplicitly]
public sealed partial class ArbitraryInputBui(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private ArbitraryInputWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<ArbitraryInputWindow>();
        _window.OnInputEntered += WindowOnOnInputEntered;
    }

    private void WindowOnOnInputEntered(string input)
    {
        SendPredictedMessage(new SubmitArbitraryInputMsg(input));
        _window?.Close();
    }
}
