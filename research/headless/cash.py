"""Who holds the AI companies' cash, with and without the mod? python cash.py OUT START seed [seed ...]
'Part makers' are companies that released a computer part (same rule in both groups)."""
import os, statistics as st, sys
from check import L
R = []
for r in sys.argv[3:]:
    row = []
    for m in ('off', 'on'):
        d = L(os.path.join(sys.argv[1], '%s_s%s_%s.json' % (sys.argv[2], r, m)))
        paid = sum(float(l.split('|')[5]) for l in (d['ledger'] or '').split('\n')[1:]) / 1e9
        types = {l.split('|')[2] for l in (d['ledger'] or '').split('\n')[1:] if float(l.split('|')[3]) > 0}
        row.append((d, paid, types))
    t = row[1][2]                                            # the part types that are really paid
    v = []
    for d, paid, _ in row:
        mk = {p['dev'] for p in d['products'] if p['type'] in t}; ai = [c for c in d['companies'] if not c['player'] and not c['bankrupt']]
        c = [x['money'] / 1e9 for x in ai if x['id'] in mk], [x['money'] / 1e9 for x in ai if x['id'] not in mk]
        v += [sum(c[0]), sum(c[1]), len(c[0]), max(c[0] + c[1])]
    R.append(v + [row[1][1]]); print('seed %s: makers $%.1fB (%d) -> $%.1fB (%d) | others $%.1fB -> $%.1fB | richest $%.1fB -> $%.1fB | paid $%.1fB' % (r, v[0], v[2], v[4], v[6], v[1], v[5], v[3], v[7], row[1][1]))
T = {5: 2.571, 11: 2.201, 17: 2.110}.get(len(R) - 1, 2.1)
for n, f in (('part makers', lambda r: r[4] - r[0]), ('other companies', lambda r: r[5] - r[1]), ('all AI companies', lambda r: r[4] + r[5] - r[0] - r[1]), ('richest company', lambda r: r[7] - r[3])):
    d = [f(r) for r in R]; e = T * st.stdev(d) / len(d) ** .5; print('%-17s change $%+.1fB, 95%% range %+.1f to %+.1f' % (n, st.mean(d), st.mean(d) - e, st.mean(d) + e))
print('paid to makers    $%.1fB per match' % st.mean(r[8] for r in R))
print('part types paid:', sorted(t))
