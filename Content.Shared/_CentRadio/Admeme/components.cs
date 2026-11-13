using Robust.Shared.Serialization;

namespace Content.Shared._CentRadio.Admeme;

/// This system implements the behavior of <see cref="ArbitraryInputComponent"/>.
public sealed partial class ArbitraryInputSystem : OutputtingMicrodeviceSystem<ArbitraryInputComponent>
{
    public override void Initialize()
    {
        Subs.BuiEvents<ArbitraryInputComponent>(
            ArbitraryInputUiKey.Key,
            subs =>
            {
                subs.Event<SubmitArbitraryInputMsg>(OnSubmitArbitraryInput);
            }
        );
    }

    private void OnSubmitArbitraryInput(Entity<ArbitraryInputComponent> entity, ref SubmitArbitraryInputMsg args) =>
        Output(entity, new IMicrodeviceData.Text(args.Input), ArbitraryInputComponent.Output);
}
