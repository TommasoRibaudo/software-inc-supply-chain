"""What does each price for companies bring?  python prices.py NAME=OUT [NAME=OUT ...]
For matches played with --make subs:... --set Price=N. Buyers = products of companies outside the player's group, released from 2001, that need a type the player sells."""
import glob, json, os, statistics as st, sys
R = {}
for a in sys.argv[1:]:
    n, folder = a.split('='); R[n] = {}
    for f in sorted(glob.glob(os.path.join(folder, '*_on.json'))):
        d = json.load(open(f, encoding='utf8')); P = {p['id']: p for p in d['products']}
        me = next(c['id'] for c in d['companies'] if c['player']); group = {me} | {c['id'] for c in d['companies'] if c.get('owner') == me}
        L = [l.split('|') for l in d['ledger'].split('\n')[1:]]; mine = {i for i, p in P.items() if p['dev'] == me}; sold = {P[i]['type'] for i in mine}
        new = [l for l in L if int(l[0]) in P and P[int(l[0])]['dev'] not in group and P[int(l[0])]['release'] >= 2001 and l[2] in sold]
        us = [l for l in new if int(l[1]) in mine]; hw = [l for l in us if float(l[9]) > 0]
        late = [p for p in d['products'] if p['release'] >= 2001 and p['dev'] not in group]
        R[n][os.path.basename(f).split('_s')[0]] = R[n].get(os.path.basename(f).split('_s')[0], []) + [{
            'uses of our products': len(us), 'of all possible %': 100 * len(us) / max(1, len(new)), 'computers with our parts': len(hw),
            'paid by them $M': sum(float(l[5]) for l in us) / 1e6, 'of which per unit $M': sum(float(l[5]) for l in hw) / 1e6,
            'our cash $M': next(c['money'] for c in d['companies'] if c['player']) / 1e6,
            'market: new products': len(late), 'market: their quality': st.mean(p['quality'] for p in late), 'market: types released': len({p['type'] for p in late})}]
N = list(R); print('%-28s' % '' + ''.join('%14s' % n for n in N))
for m in next(iter(R[N[0]].values()))[0]:
    print('%-28s' % m + ''.join('%14.2f' % st.mean(st.mean(x[m] for x in v) for v in R[n].values()) for n in N))
