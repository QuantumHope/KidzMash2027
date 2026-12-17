using Avalonia.Controls;
using Avalonia.Input;

namespace GorillasCave.Rooms;

public partial class GolemView : UserControl
{
    public GolemView()
    {
        InitializeComponent();
        // Enter in a box sends it, like a chat app.
        QuestionBox.KeyDown += (_, e) => OnEnter(e, vm => vm.AskTypedCommand.Execute(null));
        GuessBox.KeyDown += (_, e) => OnEnter(e, vm => vm.UnlockCommand.Execute(null));
    }

    private void OnEnter(KeyEventArgs e, Action<GolemViewModel> action)
    {
        if (e.Key != Key.Enter || DataContext is not GolemViewModel vm) return;
        action(vm);
        e.Handled = true;
    }
}
