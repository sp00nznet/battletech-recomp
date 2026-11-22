"""sample.py PID [N]: sample every thread's instruction pointer N times and print the hottest
functions of mono-2.0-bdwgc.dll (symbolized with llvm-symbolizer from its PDB). Read-only."""
import ctypes, ctypes.wintypes as W, subprocess, sys, time, collections
k = ctypes.windll.kernel32
pid, n = int(sys.argv[1]), int(sys.argv[2]) if len(sys.argv) > 2 else 200
class CTX(ctypes.Structure): _fields_ = [("b", ctypes.c_ubyte * 1232)]
TH32 = 0x4
class TE(ctypes.Structure): _fields_ = [("sz", W.DWORD), ("u", W.DWORD), ("tid", W.DWORD), ("pid", W.DWORD), ("b", W.LONG), ("d", W.LONG), ("f", W.DWORD)]
class ME(ctypes.Structure): _fields_ = [("sz", W.DWORD), ("id", W.DWORD), ("pid", W.DWORD), ("g", W.DWORD), ("p", W.DWORD), ("base", ctypes.c_void_p), ("size", W.DWORD), ("h", W.HMODULE), ("name", ctypes.c_char * 256), ("path", ctypes.c_char * 260)]
snap = k.CreateToolhelp32Snapshot(0x18, pid); m = ME(); m.sz = ctypes.sizeof(m); mods = []
ok = k.Module32First(snap, ctypes.byref(m))
while ok: mods.append((m.base, m.size, m.path.decode())); ok = k.Module32Next(snap, ctypes.byref(m))
snap = k.CreateToolhelp32Snapshot(TH32, 0); t = TE(); t.sz = ctypes.sizeof(t); tids = []
ok = k.Thread32First(snap, ctypes.byref(t))
while ok:
    if t.pid == pid: tids.append(t.tid)
    ok = k.Thread32Next(snap, ctypes.byref(t))
buf = ctypes.create_string_buffer(1232 + 16); addr = (ctypes.addressof(buf) + 15) & ~15
hits = collections.Counter()
for _ in range(n):
    for tid in tids:
        h = k.OpenThread(0x0008 | 0x0002, False, tid)   # GET_CONTEXT | SUSPEND
        if not h: continue
        if k.SuspendThread(h) != 0xFFFFFFFF:
            ctypes.memset(addr, 0, 1232); ctypes.c_uint32.from_address(addr + 0x30).value = 0x100001  # CONTEXT_CONTROL
            if k.GetThreadContext(h, ctypes.c_void_p(addr)):
                rip = ctypes.c_uint64.from_address(addr + 0xF8).value
                for b, s, p in mods:
                    if b <= rip < b + s: hits[(p, rip - b)] += 1; break
            k.ResumeThread(h)
        k.CloseHandle(h)
    time.sleep(0.02)
by = collections.Counter()
for (p, off), c in hits.items(): by[(p, off)] += c
dll = [(off, c) for (p, off), c in by.items() if p.lower().endswith("mono-2.0-bdwgc.dll")]
other = collections.Counter()
for (p, off), c in by.items():
    if not p.lower().endswith("mono-2.0-bdwgc.dll"): other[p.split("\\")[-1]] += c
src = next(p for b, s, p in mods if p.lower().endswith("mono-2.0-bdwgc.dll"))
r = subprocess.run([r"C:\Program Files\LLVM\bin\llvm-symbolizer.exe", "--obj=" + src, "--relative-address"] + [hex(o) for o, _ in dll], capture_output=True, text=True).stdout.split("\n\n")
fn = collections.Counter()
for (o, c), s in zip(dll, r): fn[s.strip().split("\n")[0]] += c
for f, c in fn.most_common(25): print(c, f)
print("--- other modules:", other.most_common(8))
