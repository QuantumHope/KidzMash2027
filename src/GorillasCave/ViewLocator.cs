using Avalonia.Controls;
using Avalonia.Controls.Templates;
using GorillasCave.Rooms;
using GorillasCave.Screens;
using GorillasCave.Show;

namespace GorillasCave;

/// <summary>Matches each view model to its view. Listed by hand so nothing depends on reflection.</summary>
public sealed class ViewLocator : IDataTemplate
{
    private static readonly Dictionary<Type, Func<Control>> Views = new()
    {
        [typeof(CrowdCard)] = () => new CrowdView(),
        [typeof(TitleViewModel)] = () => new TitleView(),
        [typeof(MapViewModel)] = () => new MapView(),
        [typeof(WalkViewModel)] = () => new WalkView(),
        [typeof(RoomStageViewModel)] = () => new RoomStageView(),
        [typeof(CareerPage)] = () => new CareerView(),
        [typeof(FinaleViewModel)] = () => new FinaleView(),
        [typeof(EntranceViewModel)] = () => new EntranceView(),
        [typeof(PotionsViewModel)] = () => new PotionsView(),
        [typeof(LiarsViewModel)] = () => new LiarsView(),
        [typeof(DeductionViewModel)] = () => new DeductionView(),
        [typeof(BlocksViewModel)] = () => new BlocksView(),
        [typeof(MachinesViewModel)] = () => new MachinesView(),
        [typeof(DoorsViewModel)] = () => new DoorsView(),
        [typeof(GolemViewModel)] = () => new GolemView(),
        [typeof(MoralityViewModel)] = () => new MoralityView(),
        [typeof(BigAskViewModel)] = () => new BigAskView(),
        [typeof(TreasureViewModel)] = () => new TreasureView(),
    };

    public Control? Build(object? param) =>
        param is not null && Views.TryGetValue(param.GetType(), out var create)
            ? create()
            : new TextBlock { Text = $"No screen for {param?.GetType().Name}" };

    public bool Match(object? data) => data is not null && Views.ContainsKey(data.GetType());
}
