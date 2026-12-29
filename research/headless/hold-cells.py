"""Plays the control cells of the rule about exclusive apps, several game copies at a time.
  python hold-cells.py WORK OUT COPIES "WORLDS" "SEEDS" DAYS CELL...     CELL is size:app:fit:only or all:price[:type]/setting,setting"""
import os, sys, subprocess, queue, threading, time
work, out, copies, worlds, seeds, days = sys.argv[1:7]; cells = queue.Queue(); here = os.path.dirname(os.path.abspath(__file__))
for c in sys.argv[7:]: cells.put(c)


def copy(first):
    while True:
        try: c = cells.get_nowait()
        except queue.Empty: return
        make, _, values = c.partition('/'); name = c.replace(':', '-').replace('/', '_').replace('=', '').replace(',', '_').replace(' ', '')
        r = subprocess.run([sys.executable, 'run.py', work, os.path.join(out, name), '--start'] + ['starts/SCTEST %s 2000.sav' % w for w in worlds.split()] + ['--seeds'] + seeds.split() + ['--mod', 'on', '--days', days] + (['--make', 'exclusive:' + make] if make != 'idle' else []) + ['--parallel', '1', '--first', str(first), '--note', 'consumer hold: cell ' + c, '--set'] + (values.split(',') if values else ['Exclusive=1']), cwd=here, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding='utf8', errors='replace')
        os.makedirs(os.path.join(out, name), exist_ok=True); open(os.path.join(out, name, 'log.txt'), 'w', encoding='utf8').write(r.stdout)
        print(name, 'PROBLEM' if 'PROBLEM' in r.stdout or r.returncode else 'ok', flush=True)


all_ = [threading.Thread(target=copy, args=(i + 1,)) for i in range(int(copies))]
# The first run archives the code of the mod. Two at the same moment would write the same file
for t in all_: t.start(); time.sleep(8)
for t in all_: t.join()
