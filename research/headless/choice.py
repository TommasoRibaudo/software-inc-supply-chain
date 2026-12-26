"""Do better parts win more buyers?  python choice.py OUT/*_on.json
Rank of the chosen part by quality among the parts on sale (0 best, 1 worst, 0.5 = chance), buyers of the best and worst part, and the top maker's share."""
import json, glob, sys, statistics as st
from collections import defaultdict, Counter
rank = defaultdict(list); best = defaultdict(list); worst = defaultdict(list); top = defaultdict(list); lift = []
files = [f for a in sys.argv[1:] for f in glob.glob(a)]
for f in files:
    d = json.load(open(f, encoding='utf8')); P = {p['id']: p for p in d['products']}; by = defaultdict(list); wins = defaultdict(Counter)
    first = min(p['release'] for p in d['products']); start = 1990 if '1990' in f else 2000
    for p in d['products']: by[p['type']].append(p)
    for l in d['ledger'].split('\n')[1:]:
        b, p, t = l.split('|')[:3]; b, p = P.get(int(b)), P.get(int(p))
        if not b or not p or b['release'] < start + 2: continue          # projects started before the mod was watching
        when = b['release'] - 1.5
        offers = [q for q in by[t] if when - 5 < q['release'] <= when and not q['inHouse']]
        if p not in offers: offers.append(p)
        wins[t][p['id']] += 1
        if len(offers) < 2: continue
        q = sorted((o['quality'] for o in offers), reverse=True); r = q.index(p['quality']) / (len(q) - 1)
        g = 'hardware parts' if float(l.split('|')[3]) > 0 else 'software tools'
        for k in (g, 'all'): rank[k].append(r); best[k].append(p['quality'] == q[0]); worst[k].append(p['quality'] == q[-1])
        lift.append((b['quality'], p['quality']))
    for t, c in wins.items():
        if sum(c.values()) >= 20: top[t].append(max(c.values()) / sum(c.values()))
print(len(files), 'matches')
for k in rank: print('%-15s %6d choices  rank %.2f  best part %2.0f%%  worst part %2.0f%%' % (k, len(rank[k]), st.mean(rank[k]), 100 * st.mean(best[k]), 100 * st.mean(worst[k])))
x, y = zip(*lift); mx, my = st.mean(x), st.mean(y)
print('part and product quality move together: %.2f' % (sum((a - mx) * (b - my) for a, b in lift) / len(x) / st.pstdev(x) / st.pstdev(y)))
print('most used product, share of its type: %.0f%%' % (100 * st.mean(v for l in top.values() for v in l)))
