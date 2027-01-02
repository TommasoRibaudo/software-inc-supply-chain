"""Keeps every test match for good. run.py calls this by itself: a match that cannot be stored stops the run.

  archive/runs/<run>/run.json          when, which command, start worlds, seeds, days, settings, code version
  archive/runs/<run>/<match>.json.xz   the whole market at the end of the match (what read-save.exe prints)
  archive/runs/<run>/log.txt.xz        what the mod and the runner wrote in the game log
  archive/code/<version>.zip           the mods exactly as they were played
  archive/runs/<run>/matches.jsonl     one line per match with its rules and a few key figures

python archive.py                      what is in it
python archive.py find Price=4 own=2D  matches whose rules contain every word
python archive.py get RUN FOLDER       unpacks a run as OUT folder for compare.py and the others
python archive.py index                writes results/all-matches.jsonl, the list of all matches that is in the repository
All copies of the project use the same archive, so a match played from a temporary folder is kept too."""
import datetime, glob, hashlib, json, lzma, os, sys, threading, zipfile
ROOT = os.environ.get('SWINC_ARCHIVE', r'C:\Users\User\Documents\coastalcode-dev\software-inc-supply-chain\research\headless\archive')
LOCK = threading.Lock()


def code(mods, deep=False):
    """Stores the source of the mods once and returns its version."""
    F = sorted((n, f, open(os.path.join(d, f), 'rb').read()) for n, d in mods.items() for f in (sorted(os.path.relpath(os.path.join(p, x), d).replace('\\', '/') for p, _, X in os.walk(d) for x in X) if deep else [x for x in os.listdir(d) if x.endswith('.cs')]))
    h = hashlib.sha256(b''.join(n.encode() + b'/' + f.encode() + b'\0' + b.replace(b'\r\n', b'\n') for n, f, b in F)).hexdigest()[:12]; p = os.path.join(ROOT, 'code', h + '.zip')
    if not os.path.exists(p):
        os.makedirs(os.path.dirname(p), exist_ok=True)
        with zipfile.ZipFile(p + '.tmp', 'w', zipfile.ZIP_DEFLATED) as z:
            for n, f, b in F: z.writestr(n + '/' + f, b)
        os.replace(p + '.tmp', p)
    return h


def figures(d):
    C = d['companies']; ai = [c for c in C if not c['player'] and not c['bankrupt']]; me = next((c for c in C if c['player']), None)
    L = [l.split('|') for l in (d.get('ledger') or '').split('\n')[1:]]
    return {'date': d['date'], 'products': len(d['products']), 'companies alive': len(ai), 'AI cash $B': round(sum(c['money'] for c in ai) / 1e9, 3), 'richest AI $B': round(max([c['money'] for c in ai] or [0]) / 1e9, 3),
            'player cash $M': round(me['money'] / 1e6, 3) if me else None, 'paid for parts and tools $B': round(sum(float(l[5]) for l in L) / 1e9, 4), 'deals': len(L)}


class Run:
    def __init__(self, name, info, when=None):
        when = when or datetime.datetime.now(); base = when.strftime('%Y-%m-%d_%H%M%S_') + ''.join(c if c.isalnum() or c in '.-_' else '-' for c in name)
        self.id = base; k = 1
        while True:                                        # two copies of the project may start in the same second
            try: os.makedirs(os.path.join(ROOT, 'runs', self.id)); break
            except FileExistsError: k += 1; self.id = '%s_%d' % (base, k)
        self.dir = os.path.join(ROOT, 'runs', self.id); self.info = dict(info, run=self.id)
        json.dump(self.info, open(os.path.join(self.dir, 'run.json'), 'w', encoding='utf8'), indent=1)

    def match(self, file, start, seed, mod, extra=None):
        raw = open(file, 'rb').read(); d = json.loads(raw.decode('utf8')); n = os.path.basename(file) + '.xz'; p = os.path.join(self.dir, n)
        with lzma.open(p, 'wb', preset=3) as o: o.write(raw)
        if lzma.open(p).read() != raw: raise IOError('archive copy of %s is damaged' % file)
        row = {'run': self.id, 'file': n, 'start': start, 'seed': seed, 'mod': mod}
        for k in ('days', 'set', 'own', 'make', 'code', 'note', 'packs'):
            if self.info.get(k) not in (None, '', [], {}): row[k] = self.info[k]
        row.update(extra or {}); row.update(figures(d)); line = json.dumps(row, ensure_ascii=False) + '\n'
        with LOCK, open(os.path.join(self.dir, 'matches.jsonl'), 'ab') as o: o.write(line.encode('utf8'))   # one file per run, so two runs at once cannot spoil it

    def log(self, text):
        with LOCK, lzma.open(os.path.join(self.dir, 'log.txt.xz'), 'ab', preset=3) as o: o.write(text.encode('utf8'))


def rows(): return [json.loads(l) for f in sorted(glob.glob(os.path.join(ROOT, 'runs', '*', 'matches.jsonl'))) for l in open(f, encoding='utf8')]


if __name__ == '__main__':
    a = sys.argv[1:]; R = rows()
    if a[:1] == ['get']:
        d = os.path.join(ROOT, 'runs', a[1]); os.makedirs(a[2], exist_ok=True); n = 0
        for f in os.listdir(d):
            if f.endswith('.json.xz'): open(os.path.join(a[2], f[:-3]), 'wb').write(lzma.open(os.path.join(d, f)).read()); n += 1
        print('%d matches in %s' % (n, a[2])); sys.exit()
    if a[:1] == ['index']:                                 # the public list: every match with its rules and key figures, without the end states
        p = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'results', 'all-matches.jsonl')
        with open(p, 'w', encoding='utf8', newline='\n') as o:
            for r in R: o.write(json.dumps(r, ensure_ascii=False) + '\n')
        print('%d matches of %d runs in %s' % (len(R), len(set(r['run'] for r in R)), p)); sys.exit()
    want = a[1:] if a[:1] == ['find'] else []; G = {}
    for r in R:
        info = '%s %s days set %s own=%s make=%s code %s %s' % (r['run'], r.get('days', '?'), ' '.join(r.get('set', [])) or '-', r.get('own', ''), r.get('make', ''), r.get('code', 'unknown'), r.get('note', ''))
        if all(w in info for w in want): G.setdefault(info, []).append(r)
    for k, v in sorted(G.items()): print('%4d  %s' % (len(v), k))
    print('%d matches in %d runs' % (sum(map(len, G.values())), len(G)))
