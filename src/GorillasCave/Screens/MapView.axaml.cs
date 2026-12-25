using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using GorillasCave.Controls;
using GorillasCave.Pixel;
using GorillasCave.Show;

namespace GorillasCave.Screens;

/// <summary>
/// The map is drawn in code because its stops are placed by number of rooms:
/// a dotted trail, a door per level (open with a check once done, glowing when it's next), and the gorilla.
/// </summary>
public partial class MapView : UserControl
{
    public MapView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Build();
    }

    private void Build()
    {
        MapCanvas.Children.Clear();
        if (DataContext is not MapViewModel map) return;
        var nodes = map.Nodes;
        var ink = new SolidColorBrush(Palette.Ink);

        // Dotted trail between stops.
        for (int i = 0; i + 1 < nodes.Count; i++)
        {
            var a = nodes[i];
            var b = nodes[i + 1];
            double length = Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Y - a.Y, 2));
            int dots = (int)(length / 26);
            for (int d = 1; d < dots; d++)
            {
                double t = (double)d / dots;
                var dot = new Border { Width = 10, Height = 10, Background = ink, Opacity = a.IsDone ? 0.9 : 0.35 };
                Canvas.SetLeft(dot, Math.Round((a.X + (b.X - a.X) * t - 5) / 2) * 2);
                Canvas.SetTop(dot, Math.Round((a.Y + (b.Y - a.Y) * t - 5) / 2) * 2);
                MapCanvas.Children.Add(dot);
            }
        }

        foreach (var node in nodes)
        {
            var act = map.Show.Rooms[node.Index].Chapter;
            if (act != Act.Party)
            {
                var stripe = new Border
                {
                    Width = 94, Height = 8, Background = Brush.Parse(act switch
                    {
                        Act.Chance => "#08859F", Act.Logic => "#B95420", Act.Mischief => "#7241AE", _ => "#EFA615"
                    })
                };
                Canvas.SetLeft(stripe, node.X - 47);
                Canvas.SetTop(stripe, node.Y - 66);
                MapCanvas.Children.Add(stripe);
            }
            if (node.IsNext)
            {
                var glow = new Border { Width = 116, Height = 136, Background = new SolidColorBrush(Palette.TorchGlow, 0.45) };
                Canvas.SetLeft(glow, node.X - 58);
                Canvas.SetTop(glow, node.Y - 60);
                MapCanvas.Children.Add(glow);
            }

            var door = new Button
            {
                Classes = { "bare" },
                Content = new PixelImage { Sprite = node.IsDone ? "door_open" : "door", Scale = 4 },
                Command = map.OpenCommand,
                CommandParameter = node,
                Opacity = map.Show.IsSkipped(node.Index) ? 0.25 : node.IsLocked ? 0.6 : 1,
            };
            ToolTip.SetTip(door, node.Name);
            Canvas.SetLeft(door, node.X - 40);
            Canvas.SetTop(door, node.Y - 54);
            MapCanvas.Children.Add(door);

            if (node.IsDone)
            {
                var check = new PixelImage { Sprite = "check", Scale = 5, IsHitTestVisible = false };
                Canvas.SetLeft(check, node.X + 18);
                Canvas.SetTop(check, node.Y - 66);
                MapCanvas.Children.Add(check);
            }

            var label = new StackPanel
            {
                Width = 190,
                Spacing = 4,
                IsHitTestVisible = false,
                Children =
                {
                    new BlockText { Text = map.Show.IsSkipped(node.Index) ? "SKIP" : node.NumberText, PixelSize = 4, HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock { Text = node.Name, Background = new SolidColorBrush(Palette.Parchment), FontSize = 20, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center },
                },
            };
            Canvas.SetLeft(label, node.X - 95);
            Canvas.SetTop(label, node.Y + 62);
            MapCanvas.Children.Add(label);
        }

        var gorilla = new PixelImage { Sprite = "gorilla_a", Scale = 2, IsHitTestVisible = false };
        Canvas.SetLeft(gorilla, map.GorillaX);
        Canvas.SetTop(gorilla, map.GorillaY);
        MapCanvas.Children.Add(gorilla);
    }
}
