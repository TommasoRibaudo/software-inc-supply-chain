"""With the mod against without it. python compare.py OUT start.json [start.json ...]
start.json is the start save read with read-save.exe; its "file" field links it to the matches in OUT.
Pairs matches with the same start and seed. 'range' is the 95% range of the average change."""
import json, os, re, statistics as st, sys
from collections import defaultdict
from check import L, stats

out = sys.argv[1]; T = {5: 2.571, 11: 2.201, 23: 2.069}
for g in [sys.argv[2:]]:
    P = defaultdict(list); rel = {}
    for f in g:
        s = L(f); start = os.path.splitext(s['file'])[0].replace(' ', '-')
        for r in sorted({int(m.group(1)) for m in (re.match(re.escape(start) + r'_s(\d+)_on\.json', x) for x in os.listdir(out)) if m}):
            v = []
            for m in ('off', 'on'):
                d = L(os.path.join(out, '%s_s%d_%s.json' % (start, r, m))); q = stats(d, s)
                new = [p for p in d['products'] if p['id'] not in {z['id'] for z in s['products']}]
                q['types released'] = len({p['type'] for p in new}); rel[(start, r, m)] = {(p['name'], p['quality']) for p in new}; v.append(q)
            P[start].append(v)
    # one number per start when there are several starts, because matches from one start share a past
    if len(P) > 1: rows = [[{k: st.mean(v[i][k] for v in p) for k in p[0][0]} for i in (0, 1)] for p in P.values()]
    else: rows = list(P.values())[0]
    n = len(rows); print('%d matches with and %d without, %d independent pairs' % (sum(map(len, P.values())), sum(map(len, P.values())), n))
    print('%-14s %9s %9s %8s   %s' % ('', 'without', 'with', 'change', 'range'))
    for k in rows[0][0]:
        a, b = [r[0][k] for r in rows], [r[1][k] for r in rows]; d = [y - x for x, y in zip(a, b)]; m = st.mean(a)
        if not m: print('%-14s %9.3f %9.3f' % (k, m, st.mean(b))); continue
        e = T.get(n - 1, 2.1) * st.stdev(d) / n ** .5
        print('%-14s %9.3f %9.3f %+7.1f%%   %+.1f%% to %+.1f%%%s' % (k, m, st.mean(b), 100 * st.mean(d) / m, 100 * (st.mean(d) - e) / m, 100 * (st.mean(d) + e) / m, '  <-- not zero' if abs(st.mean(d)) > e else ''))
    s0 = list(P)[0]; keys = [k for k in rel if k[0] == s0 and k[2] == 'off']
    if len(keys) > 1: print('releases that two different seeds share: %.0f%%' % (100 * st.mean(len(rel[a] & rel[b]) / len(rel[a]) for a in keys for b in keys if a != b)))
