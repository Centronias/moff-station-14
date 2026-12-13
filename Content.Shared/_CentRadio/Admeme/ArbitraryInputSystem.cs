namespace Content.Shared._CentRadio.Admeme;

/// This system implements the behavior of <see cref="ArbitraryInputComponent"/>.
public sealed partial class ArbitraryInputSystem : OutputtingMicrodeviceSystem<ArbitraryInputComponent>
{
    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<ArbitraryInputComponent>(
            ArbitraryInputUiKey.Key,
            subs => subs.Event<SubmitArbitraryInputMsg>(OnSubmitArbitraryInput)
        );
    }

    private void OnSubmitArbitraryInput(Entity<ArbitraryInputComponent> entity, ref SubmitArbitraryInputMsg args) =>
        Output(entity, new IMicrodeviceData.Text(args.Input), entity.Comp.Output);
}
