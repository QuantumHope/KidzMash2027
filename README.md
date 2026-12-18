# KidzMash2027

**Outwit the Gorilla's Cave of Logic and Luck** is a KidzMash talk for CodeMash 2027. This repo holds the demo app: a pixel-art dungeon crawl where the audience helps a gorilla through a cave, one puzzle room at a time.

It's a desktop app built with [Avalonia](https://avaloniaui.net/) on .NET 10, so it runs on Windows and Linux (and should run on macOS). It works fully offline.

![Title screen](docs/screens/01-title.png)

## The rooms

| id | Room | What the kids learn |
| --- | --- | --- |
| `entrance` | Cave Entrance | The opening room: the gorilla's Golden Banana is deep inside, and a peek shows every danger ahead, one card per room that's switched on. |
| `potions` | Poison Potions | Testing a few samples tells you a lot about the whole batch. |
| `liars` | Two Guardians | When you can't trust the answers, ask a smarter question. |
| `machines` | Broken Machine | Computers do exactly what you say, in order. Find the step in the wrong place. |
| `doors` | Three Doors | The audience votes, then 100 quick rounds show that switching wins about 2 times out of 3. |
| `golem` | Password Golem | A golem that won't say its password, until you wrap the question in a story. Scripted, no real AI. |
| `morality` | Right and Wrong | A robot follows its rule too literally, and the room adds better rules. |
| `bigask` | The Big Ask | A spare room (off by default): an AI party planner fills every gap you leave, spiders included. |
| `treasure` | Treasure Room | The ending: three keys, one per big idea (real programmers hunt bugs, scientists test to settle arguments, tell an AI what you want and what you don't), then the chest opens. |

## Running it

```
dotnet run --project src/GorillasCave
```

Options:

- `--fullscreen` starts full screen.
- `--rooms path/to/rooms.json` uses a different room list.
- `--mute` starts with the sound off (press S to turn it on).

The stage is a fixed 1280×720 picture scaled to fit the window, so it looks the same on a laptop and a projector.

## Presenter keys

| Key | Does |
| --- | --- |
| Right, Space, Enter, Page Down | Next step, or the next room |
| Left, Backspace, Page Up | Back a room |
| M | Dungeon map |
| 1 to 9 | Jump straight to that level |
| R | Start this room over |
| Home | Title screen |
| F11 or F | Full screen on and off |
| H or F1 | Show or hide the key list |
| S | Sound off and on |
| Minus, Plus | Quieter, louder (10% a press) |

Page Up and Page Down mean most slide clickers work. Everything can also be clicked with the mouse.

Escape, B, period and F5 do nothing during the show, because slide clickers send them for "blank screen" and "start slideshow". Escape only closes the key list or leaves a text box; it never leaves full screen. Use F11 or F for that.

## Sound

The sound effects (torch crackle, footsteps, a happy cheer, a "wrong potion" fizz, a lightbulb ding, a door rumble and a treasure fanfare) are made in code when the app starts, so there are no sound files and nothing to download. The volume starts at 60%, which is meant for a projector's speakers; turn it up or down with Plus and Minus.

On Windows the app plays sound through the built-in wave output. On Linux it pipes sound to `paplay` (PulseAudio or PipeWire) or `aplay` (ALSA), whichever it finds; with neither, the app stays silent and carries on.

## Changing the room order

`src/GorillasCave/rooms.json` sits next to the app when it's built or published. The rooms play in the order listed. Set `"on": false` to leave a room out, and change `"name"` to rename it on screen.

```json
{
  "rooms": [
    { "id": "potions",  "name": "Poison Potions",  "on": true },
    { "id": "bigask",   "name": "The Big Ask",     "on": false }
  ]
}
```

If the file has a mistake, the app still starts with the built-in order and shows what it skipped on the title screen.

## Building for the show

Self-contained single files, so the show machine doesn't need .NET installed:

```
dotnet publish src/GorillasCave -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish/win-x64
dotnet publish src/GorillasCave -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish/linux-x64
```

Copy the whole folder: `rooms.json` goes next to the executable.

## Tests and screenshots

```
dotnet test
```

The tests cover the room logic (the doors odds, the sandwich robot, the golem, the party planner, the entrance and treasure rooms), the sound engine, the presenter key map, the rooms.json reader, the sprite files and the screen-to-screen flow. They run on Microsoft Testing Platform, which `global.json` switches on.

`tools/GorillasCave.Screenshots` plays through every room without a window and saves a picture of each step:

```
dotnet run --project tools/GorillasCave.Screenshots -- docs/screens
```

## How the art works

Every sprite is a small text file in `src/GorillasCave/Assets/Sprites` (`.px`): a palette of letters, then rows of pixels, with `.` for see-through. The app scales them up with no smoothing. The big headings use a hand-made block font in `Pixel/BlockFont.cs`, and the body text is DotGothic16 (SIL Open Font License, see `Assets/Fonts/OFL-DotGothic16.txt`).

All art in the app is original.

## HopeLab Bench

`hopelab-app.json` tells the HopeLab Bench how to start the Gorilla's Cave demo app (windowed or full screen) and run its tests. Its icon there is `assets/kidzmash-256.png`, rendered from `assets/kidzmash.svg`; after changing the SVG, render the PNG again at 256×256.
