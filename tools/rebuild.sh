#!/bin/sh
# rebuild.sh: compile the mod, relift, rebuild mono-2.0-bdwgc.dll, install it into game/steam.
R=$(cd "$(dirname "$0")/.." && { pwd -W 2>/dev/null || pwd; }); NRD=${NETRECOMP:-$R/../netrecomp-bt}; cd "$R/work" || exit 1
M=../game/steam/BattleTech_Data/Managed; NR="dotnet $NRD/tools/netrecomp/bin/Release/net8.0/netrecomp.dll"
mkdir -p pub; for a in Assembly-CSharp Assembly-CSharp-firstpass Dapper.Unity UnityEngine.CoreModule; do [ -e pub/$a.dll ] || $NR publicize $M/$a.dll pub/$a.dll >/dev/null; done
"C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe" -nologo -nostdlib -noconfig -nowarn:618 -t:library -out:BattleTechAot.dll \
  $(for r in mscorlib System System.Core System.Data UnityEngine UnityEngine.UI BattleTech.Common 0Harmony; do echo -r:$M/$r.dll; done) -r:pub/Assembly-CSharp.dll -r:pub/Assembly-CSharp-firstpass.dll -r:pub/Dapper.Unity.dll -r:pub/UnityEngine.CoreModule.dll \
  $(cygpath -w $R/mod/*.cs) || exit 1
$NR lift $M -o gen --report lift-failures.txt --mod BattleTechAot.dll > lift.log 2>&1 || { tail lift.log; exit 1; }
grep -E "^lifted|hooks" lift.log
py -3 $NRD/tools/build.py --gen gen --out build/mono-2.0-bdwgc.dll --arch x64 --opt=-O1 > build.log 2>&1; tail -c 1500 build.log
grep -q "^built" build.log && cp build/mono-2.0-bdwgc.dll ../game/steam/MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll && echo installed
