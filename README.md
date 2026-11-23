# battletech-recomp

BATTLETECH (Harebrained Schemes, Unity 2018.4, x64 Mono) with its managed code
statically recompiled to C by [netrecomp](https://github.com/sp00nznet/netrecomp)
(branch `battletech`), built as a drop-in `mono-2.0-bdwgc.dll`.

**This repository contains no game code or data.** Bring your own Steam copy;
everything derived from it goes into the gitignored `game/` and `work/`.

## Status

Work in progress.

- Lift: 721,034 / 721,123 methods (15,780 icalls, 2,495 / 2,548 pinvokes).
- Boots through settings load and the main menu to the skirmish screen, and
  Play loads the map to the combat loading screen ("Prepping for combat"), where
  it currently waits (netrecomp f48c7e9). Fixed on the way: reflection's
  `Enumerable.ToList<T>` returned `List<object>` ("List`1 cannot be converted to
  List`1" in UserSettings), and large struct returns smashed `nr_invoke`'s frame.

![Skirmish](docs/img/skirmish.png)
![Prepping for combat](docs/img/prepping-for-combat.png)

- Runs only through `tools/run.sh` (hidden desktop, muted, isolated data folder;
  the real cloud-synced profile is never touched).

## Tools

- `tools/rebuild.sh` lifts and builds; `tools/run.sh` runs a test on a hidden desktop.
- `mod/` holds the autopilot and AOT-hint helpers used by test runs.

## License

MIT. BATTLETECH is Harebrained Schemes' / Paradox's; bring your own copy.
