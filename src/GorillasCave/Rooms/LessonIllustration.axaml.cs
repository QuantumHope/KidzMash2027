using Avalonia;
using Avalonia.Controls;

namespace GorillasCave.Rooms;

public partial class LessonIllustration : UserControl
{
    public static readonly StyledProperty<LessonIdea> IdeaProperty =
        AvaloniaProperty.Register<LessonIllustration, LessonIdea>(nameof(Idea));

    public LessonIdea Idea
    {
        get => GetValue(IdeaProperty);
        set => SetValue(IdeaProperty, value);
    }

    public LessonIllustration() => InitializeComponent();
}
