"""New games against each other: python newgames.py YEARS FOLDER FOLDER [FOLDER ...]. FOLDER+FOLDER counts as one. The first folder is what the others are compared with.
Every new game is a world of its own, so each match counts. 'range' is the 95% range of the difference."""
import glob, os, statistics as st, sys
from health import L, market
years = int(sys.argv[1]); R = {}
PARTS = ['Processor', 'Motherboard', 'Memory', 'Drive', 'Case']
for f in sys.argv[2:]:
    for g in sorted(sum([glob.glob(os.path.join(x, 'NEW-*.json')) for x in f.split('+')], [])):
        d = L(g); y = d['date'] - years
        s = {'date': y, 'products': [p for p in d['products'] if p['release'] < y + .02], 'companies': [c for c in d['companies'] if c['founded'] < y + .02]}
        q = market(d, s); q.pop('old companies gone')                      # companies that disappeared are not in a new game's result
        new = [p for p in d['products'] if p['release'] >= y + .02]
        q['computers released'] = sum(p['type'] == 'Personal Computer' for p in new); q['parts released'] = sum((p['cat'] if p['type'] == 'Computer Part' else p['type']) in PARTS for p in new)
        q['longest wait for a computer, years'] = max((b - a for a, b in zip(*(lambda r: (r, r[1:]))([y] + sorted(p['release'] for p in new if p['type'] == 'Personal Computer') + [d['date']]))), default=years)
        R.setdefault(os.path.basename(g).split('_')[0], {}).setdefault(f, []).append(q)
F = sys.argv[2:]
for start, by in R.items():
    print('\n%s, matches: %s' % (start, ', '.join('%s %d' % (os.path.basename(f), len(by[f])) for f in F))); print('%-36s' % '' + ''.join('%12s' % os.path.basename(f)[-11:] for f in F) + '   difference with the first')
    for k in by[F[0]][0]:
        V = [[q[k] for q in by[f]] for f in F]; m = [st.mean(v) for v in V]; t = ''
        for v, x in zip(V[1:], m[1:]):
            e = 2.1 * (st.variance(v) / len(v) + st.variance(V[0]) / len(V[0])) ** .5; z = x - m[0]
            t += '   %+.2f to %+.2f%s' % (z - e, z + e, ' <--' if abs(z) > e else '')
        print('%-36s' % k + ''.join('%12.2f' % x for x in m) + t)
