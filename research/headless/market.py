"""The whole market in two groups of matches with the mod on.  python market.py WITHOUT WITH"""
import glob, json, os, statistics as st, sys
from collections import Counter
def look(f):
    d = json.load(open(f, encoding='utf8')); P = {p['id']: p for p in d['products']}; new = [p for p in d['products'] if p['release'] >= 2000.5]
    L = [l.split('|') for l in d['ledger'].split('\n')[1:]]; paid = Counter()
    for l in L: paid[int(l[1])] += float(l[5])
    AI = sorted((c['money'] for c in d['companies'] if not c['player'] and not c['bankrupt']), reverse=True)
    late = [l for l in L if int(l[0]) in P and int(l[1]) in P and P[int(l[0])]['release'] >= 2006]; tool = [l for l in late if float(l[9]) == 0]
    lead = []
    for t in {l[2] for l in late}:
        c = Counter(P[int(l[1])]['dev'] for l in late if l[2] == t); n = sum(c.values())
        if n >= 8: lead.append(c.most_common(1)[0][1] / n)
    return {'new products': len(new), 'quality': st.mean(p['quality'] for p in new), 'types released': len({p['type'] for p in new}), 'sales $B': sum(p['income'] - paid[p['id']] for p in d['products']) / 1e9,
            'paid for tools and parts $B': sum(paid.values()) / 1e9, 'average tool share %': 100 * st.mean(float(l[10]) for l in tool), 'highest tool share %': 100 * max(float(l[10]) for l in tool),
            'leader part of customers %': 100 * st.mean(lead), 'bankrupt': sum(c['bankrupt'] for c in d['companies']), 'AI cash $B': sum(AI) / 1e9, 'richest AI $B': AI[0] / 1e9}
G = []
for o in sys.argv[1:3]:
    W = {}
    for f in glob.glob(os.path.join(o, '*_on.json')): W.setdefault(os.path.basename(f).split('_s')[0], []).append(look(f))
    G.append(W)
print('%-30s %9s %9s %8s   95%% range, %d worlds' % ('', 'without', 'with', 'change', len(G[0])))
for k in next(iter(G[0].values()))[0]:
    a, b = [[st.mean(x[k] for x in W[w]) for w in sorted(G[0])] for W in G]; d = [y - x for x, y in zip(a, b)]; m = st.mean(a) or 1; e = 2.571 * st.stdev(d) / len(d) ** .5
    print('%-30s %9.2f %9.2f %+7.1f%%   %+.1f%% to %+.1f%%%s' % (k, m, st.mean(b), 100 * st.mean(d) / m, 100 * (st.mean(d) - e) / m, 100 * (st.mean(d) + e) / m, '  <--' if abs(st.mean(d)) > e else ''))
