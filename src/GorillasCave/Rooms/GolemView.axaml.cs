using Avalonia.Controls;
using Avalonia.Input;

namespace GorillasCave.Rooms;

public partial class GolemView : UserControl
{
    public GolemView()
    {
        InitializeComponent();
        GuessBox.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || DataContext is not GolemViewModel vm) return;
            vm.UnlockCommand.Execute(null);
            e.Handled = true;
        };
    }
}
