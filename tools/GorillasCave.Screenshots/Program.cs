using Avalonia;
using Avalonia.Headless;
using Avalonia.Threading;
using GorillasCave;
using GorillasCave.Rooms;
using GorillasCave.Show;

// Usage: dotnet run --project tools/GorillasCave.Screenshots -- [output folder]
// Plays through the show the way a presenter would and saves a picture of each main screen.
var output = Path.GetFullPath(args.Length > 0 ? args[0] : "screenshots");
Directory.CreateDirectory(output);

AppBuilder.Configure<App>()
    .UseSkia()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .SetupWithoutStarting();

// Every room switched on, including the spare, so each one gets a picture.
var rooms = RoomCatalog.DefaultRooms.Select(r => r with { Enabled = true }).ToList();
var show = new ShowViewModel(rooms) { AnimateWalks = false };
var window = new MainWindow { DataContext = show, Width = 1280, Height = 720 };
window.Show();

int count = 0;
void Shot(string name)
{
    for (int i = 0; i < 3; i++)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }
    var frame = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("Nothing was rendered.");
    var path = Path.Combine(output, $"{++count:00}-{name}.png");
#pragma warning disable CS0618 // The newer overload's options type isn't needed for a plain PNG.
    frame.Save(path);
#pragma warning restore CS0618
    Console.WriteLine(path);
}

T Room<T>(int index) where T : RoomViewModel
{
    show.JumpToRoom(index);
    return (T)show.Rooms[index];
}

Shot("title");
show.Next();
Shot("map");

show.WalkTo(1);
((WalkViewModel)show.Current).Progress = 0.4;
Shot("walk");
((WalkViewModel)show.Current).Finish();
Shot("walk-arrived");

var potions = Room<PotionsViewModel>(0);
Shot("potions");
potions.DrinkCommand.Execute(potions.Bottles[0]);
Shot("potions-picked");
potions.Advance();
potions.Advance();
Shot("potions-tested");

var liars = Room<LiarsViewModel>(1);
Shot("guardians");
liars.Advance();
liars.Advance();
Shot("guardians-question");
liars.Advance();
Shot("guardians-treasure");

var machines = Room<MachinesViewModel>(2);
machines.Advance();
machines.Advance();
Shot("machine-bug");
machines.Advance();
machines.Advance();
machines.Advance();
machines.Advance();
Shot("machine-fixed");

var doors = Room<DoorsViewModel>(3);
Shot("doors");
doors.Advance();
Shot("doors-choice");
doors.Advance();
doors.Advance();
doors.Advance();
Shot("doors-100-rounds");

var golem = Room<GolemViewModel>(4);
golem.Advance();
Shot("golem-refuses");
golem.Advance();
golem.Advance();
golem.Advance();
Shot("golem-tricked");
golem.Advance();
Shot("golem-open");

var morality = Room<MoralityViewModel>(5);
Shot("morality");
morality.Advance();
Shot("morality-rule-1");
morality.Advance();
morality.Advance();
Shot("morality-rule-2");
morality.Advance();
morality.Advance();
Shot("morality-rule-3");

var bigAsk = Room<BigAskViewModel>(6);
bigAsk.Advance();
Shot("big-ask-spiders");

for (int i = 0; i < 3; i++)
{
    show.JumpToRoom(i);
    show.LeaveRoom();
}
show.OpenMap();
Shot("map-halfway");

show.GoTo(int.MaxValue);
Shot("finale");

show.GoToTitle();
show.IsHelpOpen = true;
Shot("presenter-keys");

window.Close();
