# BATTLETECH — Static Recompilation

Static recompilation of **BATTLETECH** (Harebrained Schemes, 2018; Unity
2018.4, x64 Mono). All of its managed code is compiled ahead of time to C and
built as a drop-in `mono-2.0-bdwgc.dll`, which Unity's player loads in place of
mono's JIT. It builds on [netrecomp](https://github.com/sp00nznet/netrecomp),
branch `battletech`, not pcrecomp: it runs the game's own code, recompiled.

![Round 1, player's turn](docs/img/combat-round1.png)

## What it adds

- **A recompiled `mono-2.0-bdwgc.dll`**: the game's managed code runs as native code, with no JIT.
- **A test autopilot** (`BT_AUTO=skirmish`) that plays the player lance in skirmish ([docs/building.md](docs/building.md)).
- **Safe test runs**: `tools/run.sh` uses a fresh, isolated profile each run and never touches your real one.

## Getting Started

You need **your own copy**: the Steam build of *BATTLETECH*. Nothing from the
game is in this repository; everything derived from it goes into the
gitignored `game/` and `work/`.

1. Build with `tools/rebuild.sh` (lift and compile).
2. Run with `tools/run.sh` only: hidden desktop, muted, offline, isolated profile.

The tools, the autopilot and the netrecomp fixes are in
**[docs/building.md](docs/building.md)**.

## Status

**Work in progress, plays skirmish combat.** It boots, loads settings, the main
menu, skirmish setup and the map, and plays combat under the autopilot: the
enemy AI moves and acts, and rounds advance.

| | Steam |
|---|---|
| Methods lifted to C | 721,051 of 721,140 (15,780 icalls, 2,495 of 2,548 P/Invokes) |
| How far it plays | skirmish combat, 38 rounds in a 20-minute run |

## Screenshots

In-game captures (`NR_SHOT`).

| | |
|---|---|
| ![Skirmish setup](docs/img/skirmish.png) | ![Briefing](docs/img/begin-mission.png) |
| ![Round 7, enemy turn](docs/img/combat-round7.png) | ![Enemy Panther](docs/img/combat-panther.png) |

## Documentation

- [docs/building.md](docs/building.md): tools, the autopilot, profile safety, the netrecomp fixes

## Related

Other Unity games on netrecomp:
[Despotism 3k](https://github.com/sp00nznet/despotism3k-recomp),
[Wasteland 2](https://github.com/sp00nznet/wasteland2-recomp),
[Shadowrun Returns](https://github.com/sp00nznet/shadowrun-returns-recomp),
[Dragonfall](https://github.com/sp00nznet/shadowrun-dragonfall-recomp),
[Hong Kong](https://github.com/sp00nznet/shadowrun-hongkong-recomp),
[Chronicles](https://github.com/sp00nznet/shadowrun-chronicles-recomp).

## License

MIT for this repository's own code ([LICENSE](LICENSE)). BATTLETECH is ©
Paradox Interactive and Harebrained Schemes; none of its files, and nothing
generated from them, is in this repository.
