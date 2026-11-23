# battletech-recomp

BATTLETECH (Harebrained Schemes, Unity 2018.4, x64 Mono) with its managed code
statically recompiled to C by [netrecomp](https://github.com/sp00nznet/netrecomp)
(branch `battletech`), built as a drop-in `mono-2.0-bdwgc.dll`.

**This repository contains no game code or data.** Bring your own Steam copy;
everything derived from it goes into the gitignored `game/` and `work/`.

## Status

Work in progress, playable through skirmish combat.

- Lift: 721,051 / 721,140 methods (15,780 icalls, 2,495 / 2,548 pinvokes).
- Boots, loads settings, main menu, skirmish setup, loads the map, and plays
  combat: the test autopilot (`mod/BattleTechAutopilot.cs`, `BT_AUTO=skirmish`)
  ends each player 'Mech's activation the way the HUD's "Done" button does, the
  enemy AI moves and acts, and rounds advance (8+ rounds in a 20-minute run).
- netrecomp fixes on branch `battletech` that got it here (each with a
  conformance test): reflection's `MakeGenericMethod` on a shared instance now
  returns the requested `List<T>` (the "List`1 cannot be converted to List`1"
  settings error); large struct returns no longer smash `nr_invoke`'s frame;
  one exception object per hardware fault (a stale, collected one was being
  reused); array types have reflection constructors; named cultures get time
  patterns; `Type.MakeByRefType`.
- Runs only through `tools/run.sh`: hidden desktop, muted, offline, no Steam,
  `-force-d3d11`, a fresh isolated profile each run; the real cloud-synced
  profile and the PlayerPrefs registry key are never touched.

Screens are in-game captures (`NR_SHOT`):

![Skirmish setup](docs/img/skirmish.png)
![Briefing](docs/img/begin-mission.png)
![Round 1, player's turn](docs/img/combat-round1.png)
![Round 7, enemy turn](docs/img/combat-round7.png)
![Enemy Panther](docs/img/combat-panther.png)

## Tools

- `tools/rebuild.sh` lifts and builds; `tools/run.sh` runs a test on a hidden desktop.
- `mod/` holds the autopilot and AOT-hint helpers used by test runs.

## License

MIT. BATTLETECH is Harebrained Schemes' / Paradox's; bring your own copy.
