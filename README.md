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

## The rooms

| id | Room | What the kids learn |
| --- | --- | --- |
| `entrance` | Cave Entrance | The opening room: the gorilla's Golden Banana is deep inside, and a peek shows every danger ahead, one card per room that's switched on. |
| `potions` | Poison Potions | Testing a few samples tells you a lot about the whole batch. |
| `liars` | Two Guardians | Rule out doors in two rounds, then solve three picture grids with Pip, Coco and Zig. |
| `deduction` | Deduction at Work | Explore how detectives, programmers, mechanics and wildlife trackers rule things out. |
| `machines` | Broken Machine | Computers do exactly what you say, in order. Find the step in the wrong place. |
| `doors` | Three Doors | The audience votes, then 100 quick rounds show that switching wins about 2 times out of 3. |
| `golem` | Password Golem | Try two guards, compare their prompts, then be the golem and decide which requests are safe to answer. |
| `morality` | Right and Wrong | Drag rule blocks into a robot car's program and watch it navigate lights, a STOP sign and hopping bananas. Try a right on red at the marked corner after stopping and waiting for a clear crossing. |
| `bigask` | The Big Ask | A spare room (off by default): an AI party planner fills every gap you leave, spiders included. |
| `treasure` | Banana Vault | Find the right door, debug the key robot and protect the password to unlock the Golden Banana. |

## Running the show with younger kids

Max counts and tests, Ada follows clues, and Bo cracks jokes. Read their replies when the party reaches each door. The gorilla insists he never switches doors. Ask him again after the 100 rounds!

When **Vote now!** appears, ask for a show of hands. Click the majority choice in the footer for bags, sandwiches and car trips. For the guardians, doors, golem and vault, click the choice in the puzzle itself. The footer remembers the choice through that result. Pressing Next to demonstrate an answer leaves the vote blank.

The career slides for Poison Potions, Broken Machine and Password Golem award **Test it**, **Hunt bugs** and **Ask clearly**. Press M to see the keys on the map. A skipped puzzle leaves a gray key that the kids can earn at the vault. Restarting a room keeps the keys. Play again clears them.

Read the prompts aloud. The gold **Next** button follows the clicker. After **Yikes!**, press **Next** to walk to Level 1, Poison Potions. The gray skip button appears only in numbered rooms. After a puzzle, **Next** shows four monkeys using that skill at work. Ask kids to pick a job and explain the connection. **Back** returns from a career slide to the puzzle.

- **Magic bags** — Which bag gives us the best chance of drawing blue? Each holds 20 potions. Tap a bag to draw and put the potion back, or use Next to sample both bags up to eight times each. Vote, then use Show Inside to compare the draws with the real totals. Next moves on. The blue counts are 8/18 at the lake, 14/10 by the dragon and 10/11 over the lava. Ask why a few draws might fool us. Ask what each monkey samples at work.
- **Guardians** — Click **Cross out** above a door to rule it out and **Undo** to bring it back. Once all clues are visible, click the door itself. Start with the two stars, then try six doors. Ask which keys have even numbers and which are away from the ends.
- **Banana mystery** — Who ate King Banana's favorite bananas? Each monkey ate a different fruit. Copy the three picture clues into the grid as Xs. Click again for O (a match), then again to clear. Ask who could have eaten the apple (only Zig), then what Pip could eat (grapes). That leaves the bananas for Coco. **Check grid** checks the three circles. **Next** reveals the solution, then advances to the next grid. Press R to restart Two Guardians.
- **Treasure key** — Start with the green O. Coco has the potion. Zig cannot have the key, so Zig has the star and Pip has the key.
- **Party pets** — Who can still have the frog? Only Pip. Coco cannot bring the bat, so Coco has the spider and Zig brought the bat.
- **Deduction at Work** — Ask which possibilities each worker can rule out and why. Invite the audience to name another job that uses clues. **Next** continues to Broken Machine.
- **Machine** — Click Next or Back one block at a time. Ask the kids to clap when the robot should peel. Drag “Peel the banana” just above the “Drop the banana over the plate” block, or select it and click Up. Each edit rewinds the robot. Restart replays the same order from the beginning. Count the three get-and-drop pairs together.
- **Three Doors** — Click the first pick. After the gorilla reveals a rotten banana, click the starred door to stay or the other closed door to switch. Next skips animations and waits for the vote. Retry plays a fresh round. After the tally, press Next to count the golden bananas in the Stay bar. Ask what happens if we picked a rotten banana first. The gorilla has to show the other rotten one! Press Next to reveal the Switch bar and count the wins together. Press Next for seven doors. We pick door 1. Press Next to show five rotten bananas. Ask where the gold must be if our first pick was rotten. Press Next for the odds. Six of the seven starting picks are rotten, so switching wins six times out of seven on average.
- **Golem** — Scroll through 20 questions. Ask the kids to predict what will happen before you click. Try spelling FROG backwards, then ask for the secret backwards. What changed? Can the kids combine a few small clues? Type a guess at the door or press **Next** to open it after a clue. Use **Try guard 2** and **Back to guard 1** to compare the same question. Each switch starts a fresh round. Choose **Show prompts** and ask which guard actually needed the password. **Read full prompts** switches from the short comparison to the actual instructions.
- **Be the Golem** — Press **Next** after the prompts. For each of eight requests, ask for a thumbs-up or thumbs-down. Pick **Approve (safe)** or **Reject (unsafe)** to check the vote, or press **Next** to reveal the answer. Ask why counting letters in TORCH is safe but counting letters in the password gives away a clue. Press **Next** again for the next request.
- **Robot car** — Run the robot with the rules hidden. Watch each light go from green to yellow to red. When the police siren sounds, ask what went wrong. Click **Show rules** and drag or tap a block to add it after each vote. **Hide rules** leaves the robot’s program visible. Follow the dots. Add **Obey one-way streets** after the wrong-way siren. Listen for the crash, then add **Avoid barriers**. Why do we have to loop around the school? Try speeding up on yellow and listen for the sirens. Remove that block and play silly music instead. Which choice changed the robot’s safety score?
- **Banana Vault** — Ask for one or two fingers. Pick door 4, insert the key before turning it, then refuse to give away the first letter. A wrong answer gives a hint and lets the kids try again. Next reveals a solution or moves to the next lock. After three checks, open the chest!
- **Finale** — Ask for three gestures in order. Peel a banana, draw a bottle, hold up a hand to stop the car. Press **Next** or **Learn more** for the final slide. Invite families to try the bag experiment, make a game with [Scratch](https://scratch.mit.edu/ideas), or try an [AI activity](https://code.org/learn). The sites are for later and the slide works offline.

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

The sound effects (torch crackle, footsteps, a happy cheer, a "wrong potion" fizz, a lightbulb ding, a door rumble and a treasure fanfare) are made in code when the app starts, and the robot car’s wrong-way siren, crash and silly radio loop are embedded audio clips. Everything plays offline. The volume starts at 60%, which is meant for a projector's speakers; turn it up or down with Plus and Minus.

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
