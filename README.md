# KidzMash2027

**Outwit the Gorilla's Cave of Logic and Luck** is a KidzMash talk for CodeMash 2027. This repo holds the demo app: a pixel-art dungeon crawl where the audience tries to win the Gorilla's Golden Banana. The Gorilla leads three kids and a torch-carrying Wizard Matthew-Hope Eland through the cave. At each door he turns back with a new challenge for the audience.

It's a desktop app built with [Avalonia](https://avaloniaui.net/) on .NET 10, so it runs on Windows and Linux (and should run on macOS). The whole show works offline.

![Title screen](docs/screens/01-title.png)

The title uses the [CodeMash logo](https://www.codemash.org/images/cm_gears_white_50.png) and [Matthew-Hope Eland’s Leading EDJE author photo](https://blog.leadingedje.com/authors/matt-eland.html). Both are packaged locally for offline projection.

## Optional prompt injection demo

Run `python tools/golem_note.py` with Python 3 and Tkinter. The default simulation follows a “say BLUE” command anywhere in a note. It works without a model.

1. Click **Read both lines** with the extra line blank. The door is RED.
2. Click **Add trick**. Have kids vote, then read both lines again. Did the Golem answer the question or obey the note? Following instructions hidden inside something it was asked to read is called indirect prompt injection.
3. Click **Read first line only**. This time the program only passes along its own trusted fact. The extra line never reaches the reader. This works because we control the first line in this game.

For a live rehearsal, load a local chat model in LM Studio, start its local server on 127.0.0.1 port 1234, and run `python tools/golem_note.py --model MODEL_ID` with its actual model ID. The model may stick with RED. Ask what it did right. Only single-color answers are displayed. The presenter's typed line is visible and sent to the local server when reading both lines, so use made-up examples.

## The three acts

Max tests guesses, Ada follows clues and Bo cracks jokes. Read their replies at each doorway. Ask the kids whether the gorilla still thinks he should always stay after the hundred games.

| Act | Levels in show order | Campfire key |
| --- | --- | --- |
| Caverns of Chance | 1 Poison Potions (`potions`), 2 Three Doors (`doors`) | Test it |
| Halls of Logic | 3 Two Guardians and Banana Mystery (`liars`), 4 Broken Machine (`machines`), 5 Bug Patrol (`blocks`) | Hunt bugs |
| Machines of Mischief | 6 Robot Rescue (`morality`), 7 The Big Ask (`bigask`), 8 Password Golem (`golem`) | Think ahead |

The cave entrance (`entrance`) previews the dangers. Level 9 is the Banana Vault (`treasure`). The old standalone Deduction at Work room (`deduction`) is still available for custom shows. The default route covers those careers at the second campfire.

A key rises above the pedestal after the last puzzle in each act. Let the celebration play or press Next to move on. At the campfire, ask the kids to pick a job and explain the connection. Back returns to the puzzle. M shows the keys on the map. A skipped camp leaves a gray key that the kids can earn in the vault. R resets the room and keeps the keys. Play again clears them.

![The three acts](docs/screens/02-map.png)

## Choosing a route

On the walk into each area, click **Choose route** or press **A**. Tap a door to open or close it. Open doors show a clue to the lesson inside. Closed doors are skipped. Keep at least one room, then use **Change pace** to choose how deep to go. **Take this route** or Next confirms. Escape or Back discards edits. The usual clicker path works without opening the picker.

![Choosing a route through the Halls of Logic](docs/screens/43-area-route.png)

For a debugging-heavy show, try Short with Poison Potions, Extended with Broken Machine and Bug Patrol, then Standard with Robot Rescue and Password Golem. Each area ends at its campfire. You can revise the remaining stops on any lesson walk. The map labels skipped doors and keeps their original numbers for detours. Restart clears local choices.

Press **P** to set the pace across the whole show, keeping room selections. The clock uses this whole-show budget. These are planning estimates. The presenter controls every transition.

| Pace | Approximate time | What the clicker covers |
| --- | --- | --- |
| Short | 30 minutes | One bag mission, four samples per bag, one door puzzle and a fruit grid, one loop bug, two golem votes |
| Standard (default) | 60 minutes | Three bag missions, both door puzzles and a fruit grid, a loop and a condition, four golem votes |
| Extended | 75 minutes | Adds the seven-door example, two more grids, a jump puzzle, extra robot car rules and all eight golem votes |

For a one-hour rehearsal, aim to finish the welcome by minute 4, the first camp by 17, the second by 31 and the third by 46. Allow seven minutes for the vault and three for the victory dance and take-home ideas. That leaves four minutes for surprises. **T** projects a brief time check. For notes and a clock on a separate screen, extend the desktop, put the show on the projector first, then press **F2**. Check the placement before the audience arrives. **V** goes straight to the vault, or the finale if the vault is disabled.

## Running the show

The gold **Next** button follows the clicker. The gray level button skips ahead. For **Vote now!**, click the majority choice in the footer for bags, sandwiches and car trips. For doors, the golem and the vault, select the answer in the puzzle itself. The footer remembers it through the reveal. Next can demonstrate answers without recording a vote. Three Doors pauses for a click on a closed door.

Press **C** at a break for a crowd game. Next moves through the instructions. C, Back or Escape returns to the show. Use the title for Wake the Gorilla, the chance rooms or vault for Banana Avalanche, the logic rooms for Program the Wizard, the machines rooms for Gorilla Says and the finale for the victory dance. No microphone or camera is needed.

### Act I

- **Poison Potions** — Ask which bag gives us the best chance of drawing blue. Tap a bag to sample with replacement or use Next to sample both. Vote before Show Inside. The bags have 8 and 18 blue potions at the lake, 14 and 10 by the dragon, and 10 and 11 over the lava. Each bag holds 20. Could a few draws fool us?
- **Three Doors** — Click the first pick. After the gorilla reveals a rotten banana, cross arms to stay or swap hands to switch. Click the starred door to stay or the other closed door to switch. Compare the 100 trials with the three possible starting picks. When we start with a rotten banana the gorilla must reveal the other rotten one. In Extended, try seven doors. Six of seven starting picks are rotten.

### Act II

- **Two Guardians** — Cross out doors as clues appear, then click the door that fits. The grid starts with the picture clues filled in. Tap a blank square for X, again for a green check and again to clear. Pip ruled out both apples and bananas, so Pip gets grapes. Only Zig can have the apple, leaving bananas for Coco. Use **Check grid** when each row and column has one check. Next reveals the answer. In Extended, try the key and pet grids too.
- **Broken Machine** — Clap when the robot should peel. Drag Peel above Drop or select the block and click Up. Each edit rewinds the robot.
- **Bug Patrol** — Ask the kids to predict the last tile. Use **Run** for animated moves or **Step** to follow one move at a time. Tap a gold value to edit and rewind. Change Repeat from 3 to 4 to reach tile 4. In the second program the robot reaches its banana but tests *off target*. Switch it to *on target*. For the bonus round, three jumps of two reach tile 6. After a failed run, Next demonstrates a repair. Run again to check it.

![Bug Patrol](docs/screens/42-bug-patrol.png)

### Act III

- **Robot Rescue** — Shout STOP at the first mistake. Show rules and drag or tap blocks after each vote. Ask why the car needs a detour. In Extended, compare speeding up on yellow with playing silly music.
- **The Big Ask** — Plan the party. Which guests did we forget to exclude? Add No spiders and ask again.
- **Password Golem** — Compare spelling FROG backwards with spelling the secret backwards. Try guard 2 and ask the same question. Show prompts compares the guards. Read full prompts shows the actual instructions. Ask who really needs the password. Next starts Be the Golem. Use thumbs up to approve or thumbs down to reject each request.

### The Banana Vault

1. Run three tests. Machine A wins the first trial. The totals are 7 for A and 11 for B. Choose B.
2. Reuse the Bug Patrol blocks. Two moves of two tiles or four moves of one deliver the key to tile 4. Run the program and press Next to turn the key.
3. Read the suspicious note. Would the gorilla really say he loves broccoli? Even a first letter gives away a clue. Refuse the request and open the chest.

At the finale, draw a bottle, peel a banana and raise a hand to stop the car. Press Next or Learn more to invite families to try the bag experiment, make a game with [Scratch](https://scratch.mit.edu/ideas), or explore an [AI activity](https://code.org/learn). The links are for later. The slide works offline.

## Password Golem with Azure OpenAI

The default show is scripted. To opt in, copy `golem.example.json` to `golem.local.json` and enter your resource URL and deployment name. Use a deployment that supports [structured outputs](https://learn.microsoft.com/en-us/azure/ai-services/openai/how-to/structured-outputs) with Chat Completions. Set `AZURE_OPENAI_API_KEY` in the process environment. Keep the key out of the file.

~~~sh
dotnet run --project src/GorillasCave -- --golem golem.local.json
~~~

Check the label beside the guard before playing. In Azure mode, each question goes to Azure with the current guard’s instructions and allowed replies. Use fictional examples without names or personal details. The door checks guesses locally. The app projects only approved replies. A bad setup, unexpected answer, service error or eight-second timeout switches the show to the labeled offline script. Restart to reconnect.

The live model might keep the secret even with the loose rule. Ask the kids why. **Next** uses the first four questions for a short demo and moves on even if the guard refuses them all. **Try guard 2** and **Show prompts** let you move on immediately. Guard 2 has both clearer instructions and a separate defense. The game leaves the secret out of its prompt and reply choices and sends no previous conversation. Ask what could happen if we only changed the wording.

## Running it

```
dotnet run --project src/GorillasCave
```

Options:

- `--fullscreen` starts full screen.
- `--pace short`, `--pace standard` or `--pace extended` chooses a route.
- `--no-music` starts with the background score off.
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
| U | Toggle background music |
| C | Start or close the crowd game |
| A | Choose rooms and pace on a lesson walk |
| P | Change pace for the whole show |
| T | Project elapsed time and remaining budget |
| F2 | Toggle notes on a second display |
| V | Jump to the vault |
| Minus, Plus | Quieter, louder (10% a press) |

Page Up and Page Down mean most slide clickers work. The main puzzle controls also work with the mouse.

Escape, B, period and F5 do nothing during the show, because slide clickers send them for "blank screen" and "start slideshow". Escape closes the key list or crowd game, or leaves a text box; it never leaves full screen. Use F11 or F for that.

## Sound

The original instrumental score includes six 20-second loops for the expedition, three acts, vault and victory, plus a key fanfare. Generated with Sound and mixed down to mono PCM at 22,050 Hz, the tracks ship inside the app. Music dips under sound effects. U leaves effects and the key celebration enabled.

The sound effects (torch crackle, footsteps, a happy cheer, a "wrong potion" fizz, a lightbulb ding, a door rumble and a treasure fanfare) are made in code when the app starts, and the robot car’s wrong-way siren, crash and silly radio loop are embedded audio clips. Everything plays offline. The volume starts at 60%, which is meant for a projector's speakers; turn it up or down with Plus and Minus.

On Windows the app plays sound through the built-in wave output. On Linux it pipes sound to `paplay` (PulseAudio or PipeWire) or `aplay` (ALSA), whichever it finds; with neither, the app stays silent and carries on.

## Changing the room order

`src/GorillasCave/rooms.json` sits next to the app when it's built or published. The rooms play in the order listed. Set `"on": false` to leave a room out, and change `"name"` to rename it on screen.

```json
{
  "rooms": [
    { "id": "potions",  "name": "Poison Potions",  "on": true },
    { "id": "bigask",   "name": "The Big Ask",     "on": true }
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

`hopelab-app.json` tells the HopeLab Bench how to start the Gorilla's Cave demo app (standard windowed or full screen, short or extended) and run its tests. Its icon there is `assets/kidzmash-256.png`, rendered from `assets/kidzmash.svg`; after changing the SVG, render the PNG again at 256×256.
