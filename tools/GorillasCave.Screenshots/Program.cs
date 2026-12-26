using Avalonia;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GorillasCave;
using GorillasCave.Controls;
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

// Use the live map, with bonus puzzles enabled for the walkthrough.
var rooms = RoomCatalog.DefaultRooms.Where(r => r.Enabled).ToList();
var show = new ShowViewModel(rooms) { AnimateWalks = false };
show.SetPace(Pace.Extended);
StageEffects.FreezeAward = 20;
// Catch every gorilla a quarter second into its reaction: mid-hop on a cheer, mid-shake on an oops.
ReactingGorilla.FreezeAt = 0.22;
TreasureBurst.FreezeFrame = 5;
var window = new MainWindow { DataContext = show, Width = 1280, Height = 720 };
window.Show();

int count = 0;
void Shot(string name, int? number = null)
{
    for (int i = 0; i < 3; i++)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }
    var frame = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("Nothing was rendered.");
    var path = Path.Combine(output, $"{number ?? ++count:00}-{name}.png");
#pragma warning disable CS0618 // The newer overload's options type isn't needed for a plain PNG.
    frame.Save(path);
#pragma warning restore CS0618
    Console.WriteLine(path);
}

T Room<T>(string id) where T : RoomViewModel
{
    int index = show.Rooms.ToList().FindIndex(r => r.Id == id);
    show.JumpToRoom(index);
    Dispatcher.UIThread.RunJobs();
    // Capture the settled position even when several actions happen in the same frame.
    foreach (var control in window.GetVisualDescendants().OfType<Avalonia.Controls.Control>())
        if (control is PixelImage or Avalonia.Controls.Canvas or Avalonia.Controls.Viewbox) control.Transitions = null;
    return (T)show.Rooms[index];
}

Shot("title");
show.CrowdMoment();
Shot("wake", 41);
show.CloseCrowd();
show.OpenMap();
Shot("map");

show.WalkTo(2);
((WalkViewModel)show.Current).Progress = 0.4;
Shot("walk");
((WalkViewModel)show.Current).Finish();
Shot("walk-arrived");
foreach (var id in new[] { "liars", "golem", "treasure" })
{
    show.WalkTo(rooms.FindIndex(r => r.Id == id));
    Shot($"walk-{id}", 41);
    if (id == "liars" && show.Current is WalkViewModel walk)
    {
        walk.ChooseRoute();
        walk.Stops[0].Toggle();
        Shot("area-route", 43);
        walk.CancelRoute();
    }
}

var entrance = Room<EntranceViewModel>("entrance");
Shot("entrance");
entrance.Advance();
entrance.Advance();
Shot("entrance-dangers");
show.Next();
Shot("walk-to-level-one");

var potions = Room<PotionsViewModel>("potions");
Shot("potions");
for (int i = 0; i < 8; i++) potions.Advance();
Shot("potions-picked");
ClickRoomButton(potions.Poll!.ChooseCommand, potions.Poll.First);
if (potions.Poll.Choice != "Bag 1") throw new InvalidOperationException("Vote failed.");
potions.RevealCommand.Execute(null);
Shot("potions-tested");
for (int round = 2; round <= 3; round++)
{
    potions.Advance();
    Shot($"potions-round-{round}", 10);
    for (int i = 0; i < 9; i++) potions.Advance();
    Shot($"potions-answer-{round}", 10);
}
show.Next();

var liars = Room<LiarsViewModel>("liars");
Shot("guardians");
liars.Advance();
Shot("guardians-first-clue", 36);
liars.Advance();
Shot("guardians-riddle", 36);
ClickRoomButton(liars.Doors[1].ToggleCommand);
if (!liars.Doors[1].Crossed || !liars.CanChoose) throw new InvalidOperationException("Marking a door failed.");
ClickRoomButton(liars.Doors[3].ToggleCommand);
Shot("guardians-question");
ClickRoomButton(liars.OpenCommand, liars.Doors[2]);
if (!liars.Doors[2].IsOpen) throw new InvalidOperationException("Door did not open.");
Shot("guardians-treasure");
for (int i = 0; i < 4; i++) liars.Advance();
liars.Doors[0].ToggleCommand.Execute(null);
Shot("guardians-six", 36);
liars.Advance();
liars.Advance();
void PlayMystery(string name, string solution)
{
    window.MouseMove(new Point(20, 20));
    Shot($"guardians-{name}", 36);
    foreach (var cell in liars.Case.Cells.Where(c => c.Match && c.Editable))
    {
        ClickRoomButton(cell.CycleCommand);
        if (cell.Mark != "X") throw new InvalidOperationException("Grid did not mark an exclusion.");
        ClickRoomButton(cell.CycleCommand);
    }
    ClickRoomButton(liars.CheckCaseCommand);
    if (!liars.Solved) throw new InvalidOperationException("Correct picture matches did not solve the mystery.");
    window.MouseMove(new Point(20, 20));
    Shot($"guardians-{solution}", 36);
}
PlayMystery("case", "solved");
liars.Advance();
PlayMystery("key", "key-solved");
liars.Advance();
PlayMystery("pets", "pets-solved");

show.CrowdMoment();
Shot("human-robot", 41);
show.Next();
Shot("human-robot-step", 41);
show.CloseCrowd();

var machines = Room<MachinesViewModel>("machines");
void ClickRoomButton(object command, object? parameter = null)
{
    var button = window.GetVisualDescendants().OfType<Avalonia.Controls.Button>()
        .Single(b => b.Command == command && (parameter == null || b.CommandParameter == parameter));
    var center = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
    window.MouseDown(center, Avalonia.Input.MouseButton.Left);
    window.MouseUp(center, Avalonia.Input.MouseButton.Left);
    Dispatcher.UIThread.RunJobs();
}
SandwichScene.FreezeAt = .8;
ClickRoomButton(show.NextCommand);
Shot("machine-return", 38);
SandwichScene.FreezeAt = 1;
if (!machines.Bench.Holding) throw new InvalidOperationException("Next did not pick up bread.");
ClickRoomButton(machines.StepBackCommand);
if (machines.Position != 0) throw new InvalidOperationException("Back did not rewind.");
while (machines.Position < machines.Lines.Count) machines.Advance();
Shot("machine-bug");
// Drag the fifth block up one slot, just as the presenter would.
var blocks = window.GetVisualDescendants().OfType<Avalonia.Controls.ItemsControl>().Single(c => c.Name == "Blocks");
Point BlockCenter(int index)
{
    var row = blocks.ContainerFromIndex(index)!;
    return row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), window)!.Value;
}
var peel = BlockCenter(4);
var bananaBlock = BlockCenter(3);
window.MouseDown(peel, Avalonia.Input.MouseButton.Left);
window.MouseMove(bananaBlock);
window.MouseUp(bananaBlock, Avalonia.Input.MouseButton.Left);
if (!machines.IsFixed) throw new InvalidOperationException("Dragging the peel block failed.");
while (machines.Position < machines.Lines.Count)
{
    SandwichScene.FreezeAt = machines.Position == 3 ? .5 : 1;
    ClickRoomButton(show.NextCommand);
    if (machines.Position == 4) Shot("machine-peel", 39);
}
Shot("machine-fixed");

var doors = Room<DoorsViewModel>("doors");
Shot("doors");
doors.Advance();
doors.Advance();
Shot("doors-choice");
doors.PickCommand.Execute(doors.Doors.Single(d => !d.IsOpen && !d.IsPicked));
doors.Advance();
doors.Advance();
doors.Advance();
Shot("doors-100-rounds");
void Camp(string name)
{
    var stage = (RoomStageViewModel)show.Current;
    for (int i = 0; i < 60 && stage.ShowingRoom; i++) show.Next();
    if (stage.Award == null) throw new InvalidOperationException($"Missing {name} key");
    Shot($"camp-{name}", 42);
}
Camp("chance");
show.OpenMap();
Shot("map-one-key", 40);
var bugRoom = Room<BlocksViewModel>("blocks");
Shot("bug-patrol", 42);
ClickRoomButton(bugRoom.RunCommand);
while (bugRoom.Running) bugRoom.Tick();
Shot("bug-short", 42);
ClickRoomButton(bugRoom.ChangeCountCommand);
ClickRoomButton(bugRoom.RunCommand);
while (bugRoom.Running) bugRoom.Tick();
if (!bugRoom.Solved) throw new InvalidOperationException("Loop edit failed");
Shot("bug-fixed", 42);
if (bugRoom.Position != 4) throw new InvalidOperationException("The robot did not reach tile 4.");
show.Next();
bugRoom.RunCommand.Execute(null);
while (bugRoom.Running) bugRoom.Tick();
Shot("bug-condition", 42);
StageEffects.FreezeAward = 8;
Camp("key");
StageEffects.FreezeAward = 20;
window.InvalidateVisual();
((RoomStageViewModel)show.Current).Calm();
foreach (var fx in window.GetVisualDescendants().OfType<StageEffects>()) fx.InvalidateVisual();
Shot("camp-logic", 42);

var golem = Room<GolemViewModel>("golem");
golem.Advance();
Shot("golem-refuses");
golem.Advance();
golem.Advance();
Shot("golem-tricked");
golem.Advance();
Shot("golem-open");
golem.Advance();
golem.Advance();
Shot("golem-second", 36);
golem.NextGuardCommand.Execute(null);
Shot("golem-summary", 37);
ClickRoomButton(golem.TogglePromptsCommand);
Shot("golem-prompts", 37);
golem.Advance();
golem.SafeCommand.Execute(null);
Shot("golem-vote", 38);
Camp("mischief");

var morality = Room<MoralityViewModel>("morality");
Shot("morality");
morality.Advance();
morality.Advance();
Shot("morality-rule-1");
morality.ToggleRulesCommand.Execute(null);
Shot("morality-tray", 23);
for (int i = 0; i < 6; i++)
{
    morality.Advance(); // add a block
    morality.Advance(); // start
    morality.Advance(); // finish
    if (i == 1) Shot("morality-rule-2");
}
Shot("morality-rule-3");
morality.Advance();
morality.Advance();
morality.Advance();
Shot("morality-yellow", 25);
morality.Advance();
morality.Advance();
for (int i = 0; i < 30; i++) morality.Tick();
Shot("morality-music", 25);
var bigAsk = Room<BigAskViewModel>("bigask");
bigAsk.Advance();
Shot("big-ask-spiders");
show.CrowdMoment();
Shot("gorilla-says", 41);
show.CloseCrowd();

if (show.Keys.Any(k => !k.Collected)) throw new InvalidOperationException("Missing adventure key.");
var treasure = Room<TreasureViewModel>("treasure");
Shot("treasure");
for (int i = 0; i < 3; i++) ClickRoomButton(treasure.SampleCommand);
Shot("vault-totals", 40);
ClickRoomButton(treasure.FirstCommand);
if (treasure.KeysFound != 0) throw new InvalidOperationException("Wrong machine unlocked the vault.");
Shot("vault-retry", 40);
ClickRoomButton(treasure.SecondCommand);
if (treasure.KeysFound != 1) throw new InvalidOperationException("Correct machine did not power the vault.");
Shot("treasure-key-1");
treasure.Advance();
Shot("vault-robot", 40);
for (int i = 0; i < 15 && treasure.Debugging; i++) treasure.Advance();
if (treasure.KeysFound != 2) throw new InvalidOperationException("Key robot stuck");
Shot("treasure-key-2", 37);
treasure.Advance();
Shot("vault-note", 40);
treasure.Advance();
Shot("treasure-key-3");
treasure.Advance();
Shot("treasure-open");
show.CrowdMoment();
Shot("avalanche", 41);
show.CloseCrowd();

for (int i = 0; i < 3; i++)
{
    show.JumpToRoom(i);
    show.LeaveRoom();
}
show.OpenMap();
Shot("map-halfway");

show.GoTo(int.MaxValue);
Shot("finale");
show.CrowdMoment();
Shot("dance", 41);
show.CloseCrowd();
show.Next();
Shot("learn-more", 38);

show.GoToTitle();
show.IsHelpOpen = true;
Shot("presenter-keys");
show.IsHelpOpen = false;
doors = Room<DoorsViewModel>("doors");
doors.Reset();
while (doors.Advance())
{
    if (doors.ShowMoral && !doors.ShowSwitchOdds) Shot("doors-stay", 35);
    if (doors.ShowThreeOdds && doors.ShowSwitchOdds) Shot("doors-explained", 35);
    if (doors.ShowSeven && !doors.ShowSevenOdds)
        Shot(doors.ExampleDoors.Any(d => d.IsOpen) ? "doors-seven-choice" : "doors-seven", 35);
    if (doors.IsChoosing) doors.PickCommand.Execute(doors.Doors[0]);
}
Shot("doors-seven-odds", 35);
show.GoToTitle();
show.ToggleSound();
Shot("sound-off-note");
window.Close();
