r"""Set up BATTLETECH on netrecomp, end to end. Setup.cmd runs this.

    py -3 tools\setup.py [--game <folder>] [--netrecomp <dir>] [--yes] [--force]

  1. check the prerequisites (asks before installing any)
  2. find your Steam copy of the game (or --game)
  3. copy it to game\steam\ (your install is never modified)
  4. get netrecomp, branch battletech (--netrecomp, NETRECOMP, ../netrecomp-bt,
     or a clone in tools\netrecomp), and build its recompiler
  5. tools/rebuild.sh: compile the mod, lift the game to C, build
     mono-2.0-bdwgc.dll and install it into the copy (the original is kept
     as .orig)
  6. write "Play BATTLETECH.cmd"

Steps already done are skipped, so a rerun resumes; --force lifts and builds
again. Details go to setup.log; a failure stops with one sentence on what to do.
Test runs go through tools/run.sh, never the launcher (README).
"""
import argparse, os, shutil, subprocess, sys, winreg

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LOG = os.path.join(ROOT, "setup.log")
APPID = "637090"
NETRECOMP_URL = "https://github.com/sp00nznet/netrecomp"
NETRECOMP_BRANCH = "battletech"
MONO = os.path.join("MonoBleedingEdge", "EmbedRuntime", "mono-2.0-bdwgc.dll")
ASSUME_YES = False


def log(m):
    with open(LOG, "a", encoding="utf-8") as f:
        f.write(m + "\n")


def say(m):
    print(m, flush=True)
    log(m)


def fail(m):
    say("\nSetup stopped: " + m)
    say(f"Details are in {LOG}")
    sys.exit(1)


def run(args, **kw):
    log("$ " + " ".join(f'"{a}"' if " " in a else a for a in args))
    r = subprocess.run(args, capture_output=True, text=True, **kw)
    log(r.stdout[-20000:] + r.stderr[-20000:])
    return r


def ask(q):
    if ASSUME_YES:
        return True
    return input(q + " [y/N] ").strip().lower().startswith("y")


def refresh_path():
    """PATH as the registry has it now. A tool winget just installed is on the
    machine's PATH, not on this process's: Windows copied that at its start."""
    parts = []
    for root, key in ((winreg.HKEY_LOCAL_MACHINE, r"SYSTEM\CurrentControlSet\Control\Session Manager\Environment"),
                      (winreg.HKEY_CURRENT_USER, r"Environment")):
        try:
            with winreg.OpenKey(root, key) as k:
                parts.append(os.path.expandvars(winreg.QueryValueEx(k, "Path")[0]))
        except OSError:
            pass
    os.environ["PATH"] = os.pathsep.join(parts + [os.environ.get("PATH", "")])


def winget(pkg, what, size):
    if not ask(f"{what} is missing. Install it with winget ({pkg}, about {size})?"):
        fail(f"{what} is needed. Install it, then run Setup again.")
    if run(["winget", "install", "-e", "--id", pkg, "--accept-package-agreements", "--accept-source-agreements"]).returncode:
        fail(f"winget couldn't install {what}. Install it by hand, then run Setup again.")
    refresh_path()


def git_bash():
    """Git for Windows' bash (the tools are sh scripts); not WSL's System32\\bash.exe."""
    git = shutil.which("git")
    for p in ([os.path.join(os.path.dirname(os.path.dirname(git)), "bin", "bash.exe")] if git else []) + [r"C:\Program Files\Git\bin\bash.exe"]:
        if os.path.exists(p):
            return p
    return None


def check_prereqs():
    say("[1/6] Checking prerequisites")
    # A tool an earlier run installed is on the machine's PATH, not always on
    # this process's (a terminal or the installer opened before it).
    refresh_path()
    if sys.version_info < (3, 10):
        fail("Python 3.10 or newer is needed.")
    r = run(["dotnet", "--list-sdks"]) if shutil.which("dotnet") else None
    if not r or not any(l.startswith(("8.", "9.", "10.")) for l in r.stdout.splitlines()):
        winget("Microsoft.DotNet.SDK.8", "The .NET 8 SDK (the recompiler runs on it)", "200 MB")
    vswhere = r"C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe"
    vs = run([vswhere, "-latest", "-products", "*", "-requires", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64", "-property", "installationPath"]).stdout.strip() if os.path.exists(vswhere) else ""
    if not vs:
        winget("Microsoft.VisualStudio.2022.BuildTools", "Visual Studio 2022 Build Tools with the C++ workload (headers and libraries)", "2 GB")
        say("  In the Visual Studio Installer, add 'Desktop development with C++', then run Setup again.")
        fail("the C++ workload needs adding in the Visual Studio Installer.")
    if not os.path.exists(r"C:\Program Files\LLVM\bin\clang-cl.exe"):
        winget("LLVM.LLVM", "LLVM (clang-cl, the C compiler used for the generated code)", "400 MB")
    if not shutil.which("git") or not git_bash():
        winget("Git.Git", "Git for Windows (fetches netrecomp; its bash runs the build scripts)", "60 MB")
    say("  ok")


def steam_libraries():
    out = []
    try:
        steam = winreg.QueryValueEx(winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Valve\Steam"), "SteamPath")[0]
        out.append(os.path.join(steam, "steamapps"))
        vdf = os.path.join(steam, "steamapps", "libraryfolders.vdf")
        for line in open(vdf, encoding="utf-8", errors="replace") if os.path.exists(vdf) else []:
            if '"path"' in line:
                out.append(os.path.join(line.split('"')[3].replace("\\\\", "\\"), "steamapps"))
    except OSError:
        pass
    return [os.path.join(d, "common", "BATTLETECH") for d in out]


def is_game(d): return bool(d) and os.path.exists(os.path.join(d, "BattleTech_Data", "Managed", "Assembly-CSharp.dll"))


def get_netrecomp(given):
    # Not ../netrecomp: that is often main, or another game's branch.
    say("[4/6] Getting netrecomp and building its recompiler")
    for d in [given, os.environ.get("NETRECOMP"), os.path.join(os.path.dirname(ROOT), "netrecomp-bt"), os.path.join(ROOT, "tools", "netrecomp")]:
        if d and os.path.exists(os.path.join(d, "tools", "build.py")):
            say(f"  using {d}")
            break
    else:
        d = os.path.join(ROOT, "tools", "netrecomp")
        if run(["git", "clone", "--depth", "1", "-b", NETRECOMP_BRANCH, NETRECOMP_URL, d]).returncode:
            fail(f"netrecomp couldn't be cloned from {NETRECOMP_URL}. Put its {NETRECOMP_BRANCH} branch next to this repo or set NETRECOMP.")
        say(f"  cloned {NETRECOMP_BRANCH} into {d}")
    if run(["dotnet", "build", "-c", "Release", os.path.join(d, "tools", "netrecomp")]).returncode:
        fail("the recompiler didn't build (is the .NET 8 SDK installed?).")
    return d


def main():
    global ASSUME_YES
    ap = argparse.ArgumentParser()
    ap.add_argument("--game")
    ap.add_argument("--netrecomp")
    ap.add_argument("--yes", action="store_true", help="install missing prerequisites without asking")
    ap.add_argument("--force", action="store_true", help="lift and build again")
    ap.add_argument("--skip-prereqs", action="store_true")
    a = ap.parse_args()
    ASSUME_YES = a.yes
    open(LOG, "w").close()
    if not a.skip_prereqs:
        check_prereqs()

    say("[2/6] Finding the game")
    src = next((d for d in ([a.game] if a.game else steam_libraries()) if is_game(d)), None)
    if not src:
        fail("no copy of BATTLETECH found. Run Setup with --game \"<game folder>\".")
    say(f"  {src}")

    game = os.path.join(ROOT, "game", "steam")
    say(r"[3/6] Copying it to game\steam (about 35 GB)")
    if os.path.exists(os.path.join(game, "BattleTech.exe")):
        say("  already there")
    elif run(["robocopy", src, game, "/E", "/NFL", "/NDL", "/NJH", "/NP", "/R:1", "/W:1"]).returncode >= 8:
        fail("copying the game failed (see the robocopy output in the log).")

    nr = get_netrecomp(a.netrecomp)
    built = os.path.join(ROOT, "work", "build", "mono-2.0-bdwgc.dll")
    say("[5/6] Recompiling and building mono-2.0-bdwgc.dll (an hour or more the first time)")
    dst = os.path.join(game, MONO)
    if not os.path.exists(dst + ".orig"):
        shutil.copy2(dst, dst + ".orig")
    if os.path.exists(built) and not a.force:
        say("  already built")
        shutil.copy2(built, dst)
    else:
        os.makedirs(os.path.join(ROOT, "work"), exist_ok=True)
        r = run([git_bash(), os.path.join(ROOT, "tools", "rebuild.sh")], env=dict(os.environ, NETRECOMP=nr))
        if r.returncode or "installed" not in r.stdout:
            fail("recompiling or building failed (work/lift.log and work/build.log have the details).")
        say("  " + next((l for l in r.stdout.splitlines() if l.startswith("lifted")), "built and installed"))

    say("[6/6] Writing the launcher")
    with open(os.path.join(ROOT, "Play BATTLETECH.cmd"), "w") as f:
        f.write(f'@echo off\r\nset SteamAppId={APPID}\r\nset SteamGameId={APPID}\r\ncd /d "%~dp0game\\steam"\r\nstart "" BattleTech.exe %*\r\n')
    say("\nDone. Run \"Play BATTLETECH.cmd\" with the Steam client running.")


if __name__ == "__main__":
    main()
