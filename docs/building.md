# Building and testing BATTLETECH

## Tools

- `tools/rebuild.sh` lifts and builds; `tools/run.sh` runs a test on a hidden desktop.
- `mod/` holds the autopilot and AOT-hint helpers used by test runs.

## The test autopilot

`mod/BattleTechAutopilot.cs`, switched on with `BT_AUTO=skirmish`, ends each
player 'Mech's activation the way the HUD's "Done" button does; the enemy AI
moves and acts, and rounds advance.

## Profile safety

Runs only through `tools/run.sh`: hidden desktop, muted, offline, no Steam,
`-force-d3d11`, a fresh isolated profile each run; the real cloud-synced
profile and the PlayerPrefs registry key are never touched.

## netrecomp fixes (branch `battletech`)

Each with a conformance test: reflection's `MakeGenericMethod` on a shared
instance now returns the requested `List<T>` (the "List`1 cannot be converted
to List`1" settings error); large struct returns no longer smash `nr_invoke`'s
frame; one exception object per hardware fault (a stale, collected one was
being reused); array types have reflection constructors; named cultures get
time patterns; `Type.MakeByRefType`.
