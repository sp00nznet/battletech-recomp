# Roadmap

## Next
- **Scripted mouse input**: Unity 2018 reads mouse buttons through raw input,
  which scripted input can't drive, so unattended runs press the game's own
  named menu buttons instead (`mod/BattleTechAutopilot.cs`).

## Later
- **Past skirmish**: only skirmish combat has been played so far, under the
  test autopilot.

## Out of scope
- Shipping BATTLETECH's files or anything generated from them (lifted C, the
  built `mono-2.0-bdwgc.dll`, decompiled source): you build from your own copy.
- Test runs against your real profile: tests go through `tools/run.sh` only.
