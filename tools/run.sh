#!/bin/sh
# run.sh NAME SECS [SHOT,SECS,...]: run the work copy on a hidden desktop, muted, offline,
# without Steam. Logs and in-engine screenshots land in work/NAME.* and work/NAME/shot_*.png.
#
# The player's real data is never touched:
#  - NR_NO_STEAM: steam_api calls fail, so SteamAPI_Init is false and the game never
#    opens its Steam Cloud write location (userdata/<id>/637090/remote).
#  - NR_DATA_DIR: Application.persistentDataPath (saves, settings) -> work/userdata.
#  - NR_OFFLINE: no sockets/DNS from the process (analytics, AWS, crash upload).
#  - the PlayerPrefs registry key is exported before and put back after.
R=$(cd "$(dirname "$0")/.." && { pwd -W 2>/dev/null || pwd; }); n=$1; secs=$2
export NR_INPUT="${NR_INPUT:-}" NR_MUTE=1 NR_NO_STEAM=1 NR_OFFLINE=1 NR_LOG="$R/work/$n.nr.log" NR_SHOT="${3:-}" NR_SHOT_DIR="$R/work/$n"
export NR_DATA_DIR="$R/work/userdata"
unset SteamAppId SteamGameId
# each run starts from a fresh profile (a settings file a buggy earlier run wrote
# must not decide the next one); NR_KEEP_DATA=1 keeps it
[ -n "${NR_KEEP_DATA:-}" ] || rm -rf "$NR_DATA_DIR"
rm -rf "$R/work/$n" "$R/work/$n".*; mkdir -p "$R/work/$n" "$NR_DATA_DIR"
K='HKCU\Software\Harebrained Schemes\BATTLETECH'
had=0; MSYS_NO_PATHCONV=1 reg export "$K" "$R/work/prefs-before.reg" /y >/dev/null 2>&1 && had=1
LL="$LOCALAPPDATA/../LocalLow/Harebrained Schemes/BATTLETECH"; hadll=0; [ -e "$LL" ] && hadll=1
cd "$R/game/steam" && HIDDEN_DESKTOP="bt_recomp_${n}_$$" py -3 "$R/tools/hiddenrun.py" --secs $secs --out "$R/work/$n" -- "$R/game/steam/BattleTech.exe" -force-d3d11 -logFile "$R/work/$n.player.log" -screen-fullscreen 0 -screen-width 1280 -screen-height 720
# Unity writes PlayerPrefs as it shuts down: wait for the player to be gone before restoring
for i in $(seq 60); do powershell -c "if (Get-CimInstance Win32_Process | ? { \$_.ExecutablePath -like '*battletech-recomp*BattleTech.exe' }) { exit 1 }" && break; sleep 1; done
MSYS_NO_PATHCONV=1 reg delete "$K" /f >/dev/null 2>&1
[ $had = 1 ] && MSYS_NO_PATHCONV=1 reg import "$R/work/prefs-before.reg" >/dev/null 2>&1
[ $hadll = 0 ] && [ -e "$LL" ] && { echo "run.sh: removing $LL the player created:"; find "$LL" -type f; rm -rf "$LL"; }
exit 0
