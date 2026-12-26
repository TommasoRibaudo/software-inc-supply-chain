"""What does a price for companies bring the player, by group of matches?  python regulars.py NAME=OUT [NAME=OUT ...]   The first one is the comparison.
Paid = what companies outside the player's group paid for using the player's products. Pairs by starting world; 'range' is the 95% range over the worlds."""
import glob, json, os, statistics as st, sys
R = {}
for a in sys.argv[1:]:
    n, folder = a.split('='); R[n] = {}
    for f in sorted(glob.glob(os.path.join(folder, '*_on.json'))):
        d = json.load(open(f, encoding='utf8')); P = {p['id']: p for p in d['products']}; C = {c['id']: c for c in d['companies']}
        me = next(c['id'] for c in d['companies'] if c['player']); group = {me} | {i for i, c in C.items() if c.get('owner') == me}
        L = [l.split('|') for l in d['ledger'].split('\n')[1:]]; mine = {i for i, p in P.items() if p['dev'] in group}; sold = {P[i]['type'] for i in mine}
        new = [l for l in L if int(l[0]) in P and P[int(l[0])]['dev'] not in group and P[int(l[0])]['release'] >= 2001.5 and l[2] in sold]
        us = [l for l in new if int(l[1]) in mine]; paid = sum(float(l[5]) for l in L if int(l[1]) in mine and int(l[0]) in P and P[int(l[0])]['dev'] not in group)
        late = [l for l in new if P[int(l[0])]['release'] >= 2006]
        R[n].setdefault(os.path.basename(f).split('_s')[0], []).append((paid / 1e6, 100 * len(us) / max(1, len(new)), 100 * sum(int(l[1]) in mine for l in late) / max(1, len(late)), len(us)))
base = next(iter(R)); T = {5: 2.571}
mean = lambda v, k: st.mean(x[k] for x in v)
print('%-10s %8s %18s %12s %12s %8s' % ('', 'paid $M', 'change and range', 'use ours %', 'from 2006 %', 'uses'))
for n, W in R.items():
    d = [mean(W[w], 0) - mean(R[base][w], 0) for w in W if w in R[base]]; b = st.mean(mean(v, 0) for v in R[base].values()); m = st.mean(mean(v, 0) for v in W.values())
    e = T.get(len(d) - 1, 2.6) * st.stdev(d) / len(d) ** .5 if len(d) > 1 else 0
    print('%-10s %8.1f %+7.0f%% %+5.0f..%+.0f %12.0f %12.0f %8.1f   %d matches' % (n, m, 100 * st.mean(d) / b, 100 * (st.mean(d) - e) / b, 100 * (st.mean(d) + e) / b, *(st.mean(mean(v, k) for v in W.values()) for k in (1, 2, 3)), sum(map(len, W.values()))))
