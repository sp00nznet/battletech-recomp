# BATTLETECH — Static Recompilation

Static recompilation of **BATTLETECH** (Harebrained Schemes, 2018; Unity
2018.4, x64 Mono). All of its managed code is compiled ahead of time to C and
built as a drop-in `mono-2.0-bdwgc.dll`, which Unity's player loads in place of
mono's JIT: the game's own code, recompiled, with nothing JIT-compiled at run
time.

Built on [netrecomp](https://github.com/sp00nznet/netrecomp), branch
`battletech`, the .NET sibling of the [pcrecomp](https://github.com/sp00nznet/pcrecomp)
toolchain, and following the house style the two share. pcrecomp's x86 lifter
isn't used: a Unity game's own code is IL, and the IL is what gets compiled.
The other Unity games on netrecomp are
[Despotism 3k](https://github.com/sp00nznet/despotism3k-recomp),
[Wasteland 2](https://github.com/sp00nznet/wasteland2-recomp),
[Shadowrun Returns](https://github.com/sp00nznet/shadowrun-returns-recomp),
[Dragonfall](https://github.com/sp00nznet/shadowrun-dragonfall-recomp),
[Hong Kong](https://github.com/sp00nznet/shadowrun-hongkong-recomp) and
[Chronicles](https://github.com/sp00nznet/shadowrun-chronicles-recomp).

![Round 1, player's turn](docs/img/combat-round1.png)

## Getting Started

You need **your own copy**: the Steam build of *BATTLETECH*. Nothing from the
game is in this repository or downloaded for you; everything is built on your
machine from your copy, and everything derived from it goes into the
gitignored `game/` and `work/`.

**Test runs never touch your profile.** Run tests only through
`tools/run.sh`: a hidden desktop, muted, offline, without Steam, and a fresh,
isolated profile each run. Your cloud-synced profile and the PlayerPrefs
registry key are left alone.

### The installer (easiest)

1. Download `BattleTech-Recomp-Installer-windows-x64.exe` from the
   **[latest release](https://github.com/sp00nznet/battletech-recomp/releases)**.
2. Open it. It finds BATTLETECH in your Steam library, or you point it at the
   folder.
3. Press **Build my recomp**, and when it's done, **Play** (with the Steam
   client running).

It runs the setup script below for you: the same tools, the same copy into
`game\steam\` (about 45 GB free needed), and the first build takes an hour or
more. Windows only.

### The setup script

1. Download this repository somewhere with about 45 GB free: your copy (about
   35 GB) is copied into `game\steam\` first.
2. Double-click **`Setup.cmd`**.
3. Run **`Play BATTLETECH.cmd`** with the Steam client running. Test runs go
   through `tools/run.sh` instead (below).

It checks for Python, the .NET 8 SDK, the Visual Studio 2022 C++ build tools,
LLVM and Git for Windows (its bash runs the build scripts), and asks before
installing any of them. It then finds the game in your Steam library
(`--game <folder>` names it; `--yes` installs what is missing without asking),
copies it to `game\steam\`, clones netrecomp's `battletech` branch into
`tools\netrecomp` unless `..\netrecomp-bt` or `NETRECOMP` has it, and runs
`tools/rebuild.sh`. A rerun skips finished steps (`--force` lifts and builds
again); a failure stops with one sentence on what to do, and the details are in
`setup.log`.

### Step by step

The tools are shell scripts (Git Bash on Windows). They find this checkout
from their own path, and netrecomp's `battletech` branch, built, at
`..\netrecomp-bt` unless `NETRECOMP` points elsewhere.

1. Copy your Steam install to `game/steam/`; the tools work on that copy only.
2. Get and build netrecomp:
   `git clone -b battletech https://github.com/sp00nznet/netrecomp ../netrecomp-bt`, then
   `dotnet build -c Release ../netrecomp-bt/tools/netrecomp`.
3. `tools/rebuild.sh` compiles the mod, lifts the game, builds
   `mono-2.0-bdwgc.dll` and installs it into `game/steam/`.
4. `tools/run.sh NAME SECS [SHOT,SECS...]` runs it. Logs and in-engine
   screenshots land in `work/NAME.*` and `work/NAME/`. `BT_AUTO=skirmish`
   turns on the test autopilot, which plays the player lance in a skirmish.

The tools, the autopilot and the netrecomp fixes are in
**[docs/building.md](docs/building.md)**.

## Status

**v0.1.0, pre-alpha.** It boots, loads settings, the main menu,
skirmish setup and the map, and plays skirmish combat under the test autopilot:
the enemy AI moves and acts, and rounds advance.

| | Steam |
|---|---|
| Methods lifted to C | 721,051 of 721,140 (15,780 icalls, 2,495 of 2,548 P/Invokes) |
| How far it plays | skirmish combat, 38 rounds in a 20-minute run |
| Input | the autopilot presses the game's own named menu buttons: Unity 2018 reads mouse buttons through raw input, which scripted input can't drive |

[ROADMAP.md](ROADMAP.md) is what comes next.

## Screenshots

In-game captures (`NR_SHOT`).

| | |
|---|---|
| ![Skirmish setup](docs/img/skirmish.png) | ![Briefing](docs/img/begin-mission.png) |
| ![Round 7, enemy turn](docs/img/combat-round7.png) | ![Enemy Panther](docs/img/combat-panther.png) |

## Documentation

- [docs/building.md](docs/building.md): tools, the autopilot, profile safety, the netrecomp fixes
- [ROADMAP.md](ROADMAP.md), [CHANGELOG.md](CHANGELOG.md)

## License

MIT for this repository's own code ([LICENSE](LICENSE)). BATTLETECH is ©
Paradox Interactive and Harebrained Schemes; none of its files, and nothing
generated from them, is in this repository.
