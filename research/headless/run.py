"""Plays Software Inc. matches without a window and turns each result into JSON.

It never touches the installed game: it makes a private copy in WORK and runs that. Steam must be running.
  python run.py WORK OUT --start A.sav B.sav --seeds 0 1 2 --mod off on --days 120 [--parallel 4]
  python run.py WORK OUT --start NEW:2000 ...   starts a new game in that year instead of loading a save
--days   1 day = 1 month in the test saves, so 120 = ten years
--seeds  0 keeps the random state in the save. Any other number gives an independent match
         (a match number, not a replay: the same seed twice does not give the same match).
Results: OUT/<start>_s<seed>_<on|off>.json, and always also in archive/ with all the rules of the match (see archive.py)
First time, and after every change to a code mod:  python run.py WORK OUT --accept
  opens the copy with a window. Answer Yes to the question about the code mod(s), then close it.
"""
import argparse, ctypes, glob, json, os, re, shutil, subprocess, sys, time
import archive
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__))
MODS = {'Match Runner': os.path.join(HERE, 'Match Runner'),
        'Supply Chain Contracts': os.path.join(HERE, '..', '..', 'code-mod', 'Supply Chain Contracts')}
CSC = r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
EXE, DATA = 'Software Inc.exe', 'Software Inc_Data'
ROW = 8                                                 # matches one game plays before it is started anew
PACKS = 'Software Expansion,Gaming Expansion,Hardware Expansion,Supply Chain Strict,Supply Chain Hardware'   # for new games
CONFIG = ['Hints.bin', 'settings.txt', 'sharedsettings.txt', 'ColumnWidths.txt', 'WindowSizes.txt', 'WorkshopCache.txt', 'ac.bin']
FOLDERS = ['Mods', 'Localization', 'Buildings', 'Blueprints', 'Furniture', 'Materials', 'Images', 'Characters']


def together():
    """Windows closes the game copies when this program ends, also when it is stopped from outside"""
    k = ctypes.WinDLL('kernel32', use_last_error=True); k.CreateJobObjectW.restype = k.GetCurrentProcess.restype = ctypes.c_void_p
    job = ctypes.c_void_p(k.CreateJobObjectW(None, None)); limits = (ctypes.c_uint32 * 36)(); limits[4] = 0x2000   # JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
    if not k.SetInformationJobObject(job, 9, limits, ctypes.sizeof(limits)) or not k.AssignProcessToJobObject(job, ctypes.c_void_p(k.GetCurrentProcess())):
        sys.exit('could not tie the game copies to this program: %d' % ctypes.get_last_error())
    return job


def expansions(game):
    """Name and version of the Workshop expansions: they update by themselves, and new games change with them"""
    found = {}
    for f in glob.glob(os.path.join(os.path.dirname(os.path.dirname(game)), 'workshop', 'content', '362620', '*', 'meta.tyd')):
        x = open(f, encoding='utf8', errors='replace').read(); n = re.search(r'Name\s+"?([^"\r\n]*Expansion)', x); v = re.search(r'Version\s+"?([\d.]+)', x)
        if n: found[n.group(1)] = v.group(1) if v else '?'
    return found


def read(p): return open(p, 'rb').read()


def base(a):
    b = os.path.join(a.work, 'base')
    if not os.path.isdir(os.path.join(b, DATA)):
        os.makedirs(b, exist_ok=True)
        for d in (DATA, 'MonoBleedingEdge'): shutil.copytree(os.path.join(a.game, d), os.path.join(b, d), dirs_exist_ok=True)
        for f in (EXE, 'UnityPlayer.dll', 'WinPixEventRuntime.dll'): shutil.copy(os.path.join(a.game, f), b)
    boot = os.path.join(b, DATA, 'boot.config')            # allow several copies at once
    t = read(boot); n = re.sub(rb'single-instance=\r?\n?', b'', t)
    if n != t: open(boot, 'wb').write(n)
    if read(os.path.join(b, DATA, 'Managed', 'Assembly-CSharp.dll')) != read(os.path.join(a.game, DATA, 'Managed', 'Assembly-CSharp.dll')):
        sys.exit('The game was updated. Delete %s and run --accept again.' % a.work)
    return b


def instance(a, i):
    b, d = base(a), os.path.join(a.work, 'i%d' % i)
    for s in ('Saves', 'DLLMods'): os.makedirs(os.path.join(d, s), exist_ok=True)
    if not os.path.exists(os.path.join(d, DATA)):
        subprocess.run(['cmd', '/c', 'mklink', '/J', os.path.join(d, DATA), os.path.join(b, DATA)], check=True, stdout=subprocess.DEVNULL)
    for f in (EXE, 'UnityPlayer.dll', 'WinPixEventRuntime.dll'):
        if not os.path.exists(os.path.join(d, f)): shutil.copy(os.path.join(b, f), d)
    shutil.copytree(os.path.join(b, 'MonoBleedingEdge'), os.path.join(d, 'MonoBleedingEdge'), dirs_exist_ok=True)
    for f in FOLDERS:                                      # data mods follow the installed game
        shutil.rmtree(os.path.join(d, f), ignore_errors=True)
        if os.path.isdir(os.path.join(a.game, f)): shutil.copytree(os.path.join(a.game, f), os.path.join(d, f))
    if a.data:                                              # packs to try out before they are installed
        for n in os.listdir(a.data): shutil.rmtree(os.path.join(d, 'Mods', n), ignore_errors=True); shutil.copytree(os.path.join(a.data, n), os.path.join(d, 'Mods', n))
    for f in CONFIG:
        if os.path.exists(os.path.join(a.game, f)): shutil.copy(os.path.join(a.game, f), d)
    p = os.path.join(d, 'sharedsettings.txt'); t = read(p)
    for k, v in ((b'AutoSave', b'False'), (b'RunInBackground', b'True')):
        t, n = re.subn(rb'(\[%s\]\s+)\w+' % k, lambda m: m.group(1) + v, t)
        if n != 1: sys.exit('setting %s not found' % k.decode())
    open(p, 'wb').write(t)
    open(os.path.join(d, 'steam_appid.txt'), 'w').write('362620')
    return d


def install_mods(d, accepted):
    """The game keeps a proof of your Yes next to each code mod. It is only valid for exactly the same source."""
    for name, src in MODS.items():
        t = os.path.join(d, 'DLLMods', name)
        names = [f for f in os.listdir(src) if f.endswith('.cs')]
        if accepted:
            same = os.path.exists(os.path.join(accepted, name, name + 'H.bin')) and all(
                os.path.exists(os.path.join(accepted, name, f)) and read(os.path.join(accepted, name, f)) == read(os.path.join(src, f)) for f in names)
            if not same: sys.exit('"%s" is new or changed. Run --accept first.' % name)
            if os.path.abspath(accepted) == os.path.abspath(os.path.dirname(t)): continue
            shutil.rmtree(t, ignore_errors=True); shutil.copytree(os.path.join(accepted, name), t)
        else:
            os.makedirs(t, exist_ok=True)
            # What was removed from the mod must go here too, or the game does not compile it
            for f in os.listdir(t):
                if f.endswith('.cs') and f not in names: os.remove(os.path.join(t, f))
            for f in names: shutil.copy(os.path.join(src, f), t)


def settings(d, contracts, jobs, values=(), packs=PACKS):
    for name, text in (('Supply Chain Contracts', '[Active]\n%s\n' % contracts + ''.join('[%s]\n%s\n' % tuple(v.split('=')) for v in values)), ('Match Runner', '[Active]\nTrue\n[Jobs]\n%s\n[Packs]\n%s\n' % (jobs, packs))):
        open(os.path.join(d, 'DLLMods', name + 'Setting.txt'), 'w').write(text)


def play(a, i, mod, jobs):
    """A game that plays many matches in a row fills its log, and at about 1 MB the game stops writing it. So a copy starts anew every ROW matches."""
    for k in range(0, len(jobs), ROW): play_row(a, i, mod, jobs[k:k + ROW])


def play_row(a, i, mod, jobs):
    """One game without a window (it has no window, but it does need the graphics card) plays several matches in a row. All with, or all without, the contracts mod."""
    d = os.path.join(a.work, 'i%d' % i); saves = os.path.join(d, 'Saves'); log = os.path.join(d, 'log.txt')
    shutil.rmtree(saves); os.makedirs(saves)
    for s, _ in jobs:
        if not s.startswith('NEW:'): shutil.copy(s, saves)
    name = lambda s: s if s.startswith('NEW:') else os.path.splitext(os.path.basename(s))[0]
    clean = lambda s: name(s).replace(' ', '-').replace(':', '-')
    line = ';'.join('%s|%d|%d|OUT%d|%s|%s' % (name(s), a.days, r, k, a.own, a.make) + (';OUT%d_B|0|0|LOOK%d||look' % (k, k) if a.make.startswith('make') else '') for k, (s, r) in enumerate(jobs))
    settings(d, mod == 'on', line, a.set, a.packs)
    if os.path.exists(log): os.remove(log)
    t0 = time.time()
    g = subprocess.Popen([os.path.join(d, EXE)] + (['-screen-fullscreen', '0', '-screen-width', '1600', '-screen-height', '900'] if a.window else ['-batchmode']) + ['-disableresolution', '-logFile', log], cwd=d, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=subprocess.BELOW_NORMAL_PRIORITY_CLASS)
    text = ''; problem = 'time ran out'
    while time.time() - t0 < 90 + len(jobs) * a.limit:
        time.sleep(1)
        text = open(log, encoding='utf8', errors='replace').read() if os.path.exists(log) else ''
        if 'RUNNER all done' in text: problem = ''; break
        if 'at MatchRunner.' in text or 'RUNNER failed' in text: problem = 'an error while loading or playing: ' + ' '.join(re.findall(r'RUNNER failed[^\n]*(?:\n  at[^\n]*){0,4}', text)); break
        if g.poll() is not None: problem = 'the game stopped by itself'; break
    if g.poll() is None: g.kill()
    g.wait()
    for x in re.findall(r'RUNNER played.*', text): print('  copy %d, mod %s: %s' % (i, mod, x[14:]), flush=True)
    for x in re.findall(r'RUNNER (new game .*|packs .*|moving .*)|Supply Chain Contracts: ((?:before|stopped|watching|open source|tools) .*)', text): print('  copy %d, mod %s: %s' % (i, mod, x[0] or x[1]), flush=True)
    if a.make:
        for x in re.findall(r'RUNNER ((?:part|own|order|beta|gave|later gave|no company|auto|price|look|toggle|broken).*)|Supply Chain Contracts: ((?:own|copy) .*)', text): print('  copy %d, mod %s: %s' % (i, mod, x[0] or x[1]), flush=True)
    given = re.findall(r'RUNNER gave (?:product (\d+)|nothing)', text)
    for x in re.findall(r'Supply Chain Contracts: (projects .*)', text): print('  copy %d: %s' % (i, x), flush=True)
    watching = len(re.findall('Supply Chain Contracts: watching', text))
    fresh = sum(s.startswith('NEW:') for s, _ in jobs)      # a new game can be read twice: when it is made and when the mod starts
    want = len(jobs) * (2 if a.make.startswith('make') or a.make == 'move' else 1) if mod == 'on' else 0
    if a.make in ('toggle', 'broken'): want = watching                  # the match itself switches the mod off and on
    counted = want <= watching <= want + (fresh if want else 0)
    if not counted and a.make in ('toggle', 'broken'): problem = (problem + ', and ' if problem else '') + 'mod was not %s' % mod
    if 'Steamworks successfully initialized' not in text: problem = 'no connection to Steam, so no Workshop mods'
    a.run.log('=== copy %d, mod %s, matches %s\n' % (i, mod, ' '.join('%s/%d' % (clean(s), r) for s, r in jobs)) + '\n'.join(l for l in text.split('\n') if re.search(r'RUNNER|Supply Chain Contracts|Exception|PROBLEM', l)) + '\n')
    if problem: print('PROBLEM copy %d: %s, see %s' % (i, problem, log), flush=True); return
    for k, (s, r) in enumerate(jobs):
        if a.own: open(os.path.join(a.out, 'given.txt'), 'a').write('%s_s%d_%s.json %s\n' % (clean(s), r, mod, given[k] or 0))
        out = os.path.join(a.out, '%s_s%d_%s.json' % (clean(s), r, mod))
        with open(out, 'wb') as o:
            bad = subprocess.run([os.path.join(a.work, 'read-save.exe'), os.path.join(a.work, 'base', DATA, 'Managed'), os.path.join(saves, 'OUT%d.sav' % k)], stdout=o).returncode
        if bad: os.remove(out); print('PROBLEM copy %d: save OUT%d could not be read, so %s is missing' % (i, k, os.path.basename(out)), flush=True); continue
        if a.make not in ('toggle', 'broken'):                # the save itself says whether the mod took part: it keeps its books in it
            has = json.load(open(out, encoding='utf8')).get('ledger') is not None
            if has != (mod == 'on') and (mod == 'on' or s.startswith('NEW:')): os.remove(out); print('PROBLEM copy %d: mod was not %s in OUT%d, so %s is missing' % (i, mod, k, os.path.basename(out)), flush=True); continue
        a.run.match(out, clean(s), r, mod, {'given': given[k]} if a.own and k < len(given) else None)
    if not counted and a.make not in ('toggle', 'broken'): print('  copy %d: the log shows %d starts of the mod where %d were expected; the saves were checked instead' % (i, watching, want), flush=True)
    print('copy %d finished %d matches in %.0f s' % (i, len(jobs), time.time() - t0), flush=True)


def main():
    sys.stdout.reconfigure(errors='replace')                # a sign this console cannot show must not stop a run
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('work'); p.add_argument('out')
    p.add_argument('--game', default=r'F:\SteamLibrary\steamapps\common\Software Inc')
    p.add_argument('--start', nargs='+', default=[]); p.add_argument('--seeds', nargs='+', type=int, default=[0])
    p.add_argument('--mod', nargs='+', choices=['off', 'on'], default=['off', 'on']); p.add_argument('--days', type=int, default=120)
    p.add_argument('--parallel', type=int, default=4); p.add_argument('--limit', type=int, default=180, help='most seconds per match')
    p.add_argument('--set', nargs='+', default=[], help='balance numbers of the contracts mod, for example Worth=0.3 Effect=0.1')
    p.add_argument('--own', default='', help='give the player a recent product: type:best or worst:business reputation, for example Processor:best:1. Processor:best:1:36 hands over a new one every 36 days')
    p.add_argument('--make', default='', help='the player and a subsidiary of theirs build a product, for example make:best:"Desktop Computer". Or subs:best:4 gives the player four companies and a recent part of every type')
    p.add_argument('--packs', default=PACKS, help='data mods for new games, separated by commas')
    p.add_argument('--data', default='', help='folder with data packs to use in place of the installed ones, for example ../../dist')
    p.add_argument('--first', type=int, default=0, help='number of the first game copy, so that a second run can play next to another one')
    p.add_argument('--note', default='', help='what these matches are for, kept in the archive')
    p.add_argument('--window', action='store_true', help='show the game, for pictures of its windows (--make auto:Game:show). It stops at each one for 6 seconds')
    p.add_argument('--accept', action='store_true')
    a = p.parse_args(); a.work, a.out = os.path.abspath(a.work), os.path.abspath(a.out); os.makedirs(a.out, exist_ok=True)
    if b'steam.exe' not in subprocess.run(['tasklist'], stdout=subprocess.PIPE).stdout.lower(): sys.exit('Start Steam first: without it the Workshop mods do not load.')
    first = os.path.join(a.work, 'i0')                     # another run may be playing in it, so leave it alone unless it is needed
    if a.accept or not os.path.isdir(os.path.join(first, 'DLLMods')): first = instance(a, 0)
    accepted = os.path.join(first, 'DLLMods')
    if a.accept:
        install_mods(first, None); settings(first, False, 'none|0|0|none')
        subprocess.Popen([os.path.join(first, EXE), '-disableresolution', '-logFile', os.path.join(first, 'log.txt')], cwd=first); return
    reader = os.path.join(a.work, 'read-save.exe')
    if not os.path.exists(reader) or os.path.getmtime(reader) < os.path.getmtime(os.path.join(HERE, 'read-save.cs')): subprocess.run([CSC, '-nologo', '-out:' + reader, os.path.join(HERE, 'read-save.cs')], check=True)
    jobs = {m: [(s, r) for r in a.seeds for s in a.start] for m in a.mod}
    share = max(1, a.parallel // len(a.mod)); batches = []
    for m, j in jobs.items(): batches += [(m, j[k::share]) for k in range(share) if j[k::share]]
    for i in range(len(batches)): install_mods(instance(a, a.first + i), accepted)
    job = together()
    # Nothing is played that is not kept: this fails before the first match if the archive cannot be written
    a.run = archive.Run(os.path.basename(a.out), {'command': sys.argv[1:], 'start': a.start, 'seeds': a.seeds, 'mods': a.mod, 'days': a.days, 'set': a.set, 'own': a.own, 'make': a.make, 'note': a.note, 'code': archive.code(MODS), 'folder': a.out, 'expansions installed': expansions(a.game), 'data': a.data, 'data code': archive.code({n: os.path.join(a.data, n) for n in os.listdir(a.data)}, deep=True) if a.data else '',
                                                 'packs': a.packs if any(s.startswith('NEW:') for s in a.start) else 'those of the save'})
    with ThreadPoolExecutor(a.parallel) as ex:
        for f in [ex.submit(play, a, a.first + i, m, j) for i, (m, j) in enumerate(batches)]: f.result()


if __name__ == '__main__': main()
