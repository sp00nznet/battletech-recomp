# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses
[SemVer](https://semver.org/).

## [Unreleased]

## [0.1.0] - 2026-12-04

### Added
- `Setup.cmd` and `tools/setup.py`: checks the prerequisites and asks before
  installing any, finds the game in the Steam library, copies it to
  `game\steam\`, gets and builds netrecomp's `battletech` branch, runs
  `tools/rebuild.sh` and writes `Play BATTLETECH.cmd`.
- `launcher/launcher.json` and the installer workflow for recomp-launcher:
  an installer artifact on every push to `master`, a release file on a `v*`
  tag.
- BATTLETECH (Steam; Unity 2018.4, x64) on netrecomp's `battletech` branch:
  `tools/rebuild.sh` compiles the mod, lifts the game, builds
  `mono-2.0-bdwgc.dll` and installs it into `game/steam/`; 721,051 of 721,140
  methods lift.
- `mod/BattleTechAot.cs`: AOT workarounds (no `Reflection.Emit` at run time),
  hooked in at lift time with netrecomp's `--mod`.
- `tools/run.sh` and `tools/hiddenrun.py`: test runs on a hidden desktop,
  muted, offline and without Steam, with the real profile and PlayerPrefs key
  left alone; `tools/sample.py`, a read-only sampler of the hottest functions.
- The test autopilot (`mod/BattleTechAutopilot.cs`, `BT_AUTO=skirmish`): main
  menu to a skirmish with the default lances; it plays the player lance,
  presses Begin Mission and logs the rounds.
- Plays skirmish combat: the enemy AI moves and acts, and rounds advance.
  In-game screenshots of the setup, the briefing and rounds 1 and 7.
- `docs/building.md`: the tools, the autopilot, profile safety and the
  netrecomp fixes.

### Changed
- `tools/rebuild.sh` and `tools/run.sh` find the checkout from their own path,
  and netrecomp at `../netrecomp-bt` or `NETRECOMP`; they named folders on one
  machine.
- Each test run gets its own hidden desktop, runs with `-force-d3d11` and
  starts from a fresh profile (`NR_KEEP_DATA=1` keeps it).
- README in the house order; CHANGELOG and ROADMAP added.

### Fixed
- `tools/hiddenrun.py` needs Pillow only for its own window captures
  (`--shot`), so `tools/run.sh` runs on a machine without it.
- Settings load: past the ``List`1 cannot be converted to List`1`` error to the
  combat loading screen, with netrecomp f48c7e9 (generic instance identity
  through `MakeGenericMethod`, large struct returns).
- LICENSE names the same copyright holder as the other repos.
