"""Tests the mod's windows and buttons in a real, loaded game without using the screen, the mouse or the keyboard.

python bench.py F:\\sctest-save "load:HW TEST" "click:Supply chain" "row:LightFast" "rows:Supply chain" "shot:window"
python bench.py F:\\sctest-save --accept     after every change to a code mod: the only time somebody has to click Yes

The steps are explained in Test Bench/TestBench.cs. The game copy starts behind your other windows and with a low priority. Pictures go to WORK/shots.
--set gives the contracts mod other balance numbers, which needs no new Yes."""
import argparse, os, re, shutil, subprocess, sys, time
import run
HERE = os.path.dirname(os.path.abspath(__file__))
MODS = {'Test Bench': os.path.join(HERE, 'Test Bench'), 'Supply Chain Contracts': run.MODS['Supply Chain Contracts']}


def sources(folder): return {f: run.read(os.path.join(folder, f)) for f in os.listdir(folder) if f.endswith('.cs')} if os.path.isdir(folder) else {}


def approved(d, name):
    """The game keeps a proof of the Yes next to each mod, only valid for exactly this source. This only looks at it and never writes it."""
    t = os.path.join(d, 'DLLMods', name)
    proof = os.path.join(t, name + 'H.bin')
    if not os.path.exists(proof) or sources(t) != sources(MODS[name]): return False
    return os.path.getmtime(proof) >= max(os.path.getmtime(os.path.join(t, f)) for f in sources(t))      # an older proof belongs to older source


def start(d, log, window):
    s = subprocess.STARTUPINFO(); s.dwFlags = subprocess.STARTF_USESHOWWINDOW; s.wShowWindow = 1 if window else 4      # 4: shown, but without taking over from what you are doing
    return subprocess.Popen([os.path.join(d, run.EXE), '-disableresolution', '-screen-fullscreen', '0', '-screen-width', '2300', '-screen-height', '920', '-logFile', log],
                            cwd=d, startupinfo=s, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=subprocess.BELOW_NORMAL_PRIORITY_CLASS)


def text(log): return open(log, encoding='utf8', errors='replace').read() if os.path.exists(log) else ''


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('work'); p.add_argument('steps', nargs='*'); p.add_argument('--accept', action='store_true'); p.add_argument('--set', nargs='+', default=[]); p.add_argument('--limit', type=int, default=300)
    a = p.parse_intermixed_args(); d = os.path.join(a.work, 'i0'); log = os.path.join(d, 'bench-log.txt'); sys.stdout.reconfigure(encoding='utf8'); shots = os.path.join(a.work, 'shots'); os.makedirs(shots, exist_ok=True)
    new = [n for n in MODS if not approved(d, n)]
    if new and not a.accept: sys.exit('New or changed: %s. Run --accept once and answer Yes.' % ', '.join(new))
    job = run.together()                                    # the game copy closes when this program ends
    if a.accept and new:
        for n in new:
            t = os.path.join(d, 'DLLMods', n); os.makedirs(t, exist_ok=True); want = sources(MODS[n])
            for f in sources(t):
                if f not in want: os.remove(os.path.join(t, f))
            for f in want: shutil.copy(os.path.join(MODS[n], f), t)
    for n, body in (('Test Bench', '[Active]\nTrue\n[Steps]\n%s\n' % ';;'.join(a.steps)), ('Supply Chain Contracts', '[Active]\nTrue\n' + ''.join('[%s]\n%s\n' % tuple(v.split('=')) for v in a.set))):
        open(os.path.join(d, 'DLLMods', n + 'Setting.txt'), 'w').write(body)
    for f in (log, os.path.join(d, 'ScreenCap.png')):
        if os.path.exists(f): os.remove(f)
    g = start(d, log, a.accept); t0 = time.time(); shown = 0; problem = ''
    try:
        while True:
            time.sleep(0.3)
            if a.accept:
                if all(approved(d, n) for n in MODS): print('Approved: ' + ', '.join(MODS)); time.sleep(1); return
            lines = [l for l in text(log).split('\n') if l.startswith('BENCH ')]
            for l in lines[shown:]:
                print(l[6:], flush=True)
                m = re.match(r'BENCH picture (.*)', l)
                if m:
                    s = os.path.join(d, 'ScreenCap.png'); to = os.path.join(shots, re.sub(r'[^\w -]', '_', m.group(1).strip()) + '.png')
                    if os.path.exists(s): os.replace(s, to); print('  ' + to, flush=True)
                    else: print('  NO PICTURE', flush=True)
            shown = len(lines)
            if any('all done' in l for l in lines): break
            # The game catches mistakes of a mod itself and shows a window, so a failed step would otherwise wait for the time limit
            if not a.accept and re.search(r'^\s*at TestBench\.', text(log), re.M): problem = 'the step "%s" failed' % (lines[-1][6:].strip() if lines else '?'); break
            if g.poll() is not None: problem = 'the game stopped by itself'; break
            if time.time() - t0 > a.limit: problem = 'time ran out after %d s' % a.limit; break
    finally:
        if g.poll() is None: g.kill()
        g.wait()
    bad = [l for l in text(log).split('\n') if re.search(r'Exception|FAILED|error CS', l)]
    for l in bad[:10]: print('PROBLEM ' + l.strip()[:300])
    if problem: print('PROBLEM ' + problem)
    print('%.0f s' % (time.time() - t0)); sys.exit(1 if bad or problem else 0)


if __name__ == '__main__': main()
