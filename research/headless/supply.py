"""What does the supply setting of subsidiaries do?   python supply.py FOLDER_best_0 FOLDER_best_1 ...
Reads matches played with run.py --make subs:..."""
import glob, json, os, re, statistics as st, sys
from collections import defaultdict

OWN = {}    # start world -> the player's companies. The same four in every match of a world.


def one(f):
    d = json.load(open(f, encoding='utf8')); P = {p['id']: p for p in d['products']}; me = next(c['id'] for c in d['companies'] if c['player'])
    world = re.search('SCTEST-(S.)', f).group(1); subs = {c['id'] for c in d['companies'] if c.get('owner') == me}
    if subs: OWN.setdefault(world, subs)
    subs = subs or OWN[world]; group = subs | {me}
    links = [l.split('|') for l in (d['ledger'] or '').split('\n')[1:]]; use = defaultdict(list)
    for l in links:
        if int(l[0]) in P and int(l[1]) in P: use[int(l[0])].append(l)
    made = [p for p in d['products'] if p['dev'] in subs and p['release'] >= 2001.5 and not p['inHouse']]
    # Parts chosen after the companies joined the group: only products with a new deal or a free part
    parts = [l for p in made for l in use[p['id']]]
    r = {'products of the four': len(made), 'parts used': len(parts), 'of which ours %': 100 * sum(P[int(l[1])]['dev'] in group for l in parts) / max(1, len(parts))}
    if parts: r['quality of the parts used'] = st.mean(P[int(l[1])]['quality'] for l in parts)
    if made: r['quality of their products'] = st.mean(p['quality'] for p in made); r['income per product $M'] = st.mean(p['income'] for p in made) / 1e6
    paid = sum(float(l[5]) for l in parts if P[int(l[1])]['dev'] not in group); sales = sum(p['income'] - p['licenceIncome'] for p in made)
    r['paid to rivals for parts, % of sales'] = 100 * paid / max(1, sales)
    r['technology behind the newest part, years'] = st.mean([max(max(q['tech'].values()) for q in d['products'] if q['type'] == P[int(l[1])]['type'] and q['release'] <= P[int(l[0])]['release'] and q['tech']) - max(P[int(l[1])]['tech'].values()) for l in parts if P[int(l[1])]['tech']]) if parts else 0
    r['cash of the group $M'] = sum(c['money'] for c in d['companies'] if c['id'] in group) / 1e6
    return r


def cell(R, N, i, m, W):
    """Average over the worlds; * = differs from the first of its three settings by more than chance"""
    W = [w for w in W if all(any(m in x for x in R[n][w]) for n in N)]    # some worlds have too few products
    g = lambda n: [st.mean(x[m] for x in R[n][w] if m in x) for w in W]
    a, b = g(N[i - i % 3]), g(N[i]); d = [y - x for x, y in zip(a, b)]
    return '%14.2f%s' % (st.mean(b), '*' if i % 3 and len(W) == 6 and abs(st.mean(d)) > 2.571 * st.stdev(d) / 6 ** .5 else ' ')


if __name__ == '__main__':
    R = {}
    for d in reversed(sys.argv[1:]):
        for f in glob.glob(d + '/*_on.json'):
            c = json.load(open(f, encoding='utf8'))['companies']; me = next(x['id'] for x in c if x['player']); s = {x['id'] for x in c if x.get('owner') == me}
            if s: OWN.setdefault(re.search('SCTEST-(S.)', f).group(1), s)
    for d in sys.argv[1:]:
        R[os.path.basename(d)] = v = defaultdict(list)
        for f in glob.glob(d + '/*_on.json'): v[re.search('SCTEST-(S.)', f).group(1)].append(one(f))
    N = list(R); W = sorted(R[N[0]]); print('%-42s' % '' + ''.join('%15s' % n for n in N))
    for m in ('products of the four', 'parts used', 'of which ours %', 'quality of the parts used', 'technology behind the newest part, years', 'quality of their products', 'income per product $M', 'paid to rivals for parts, % of sales', 'cash of the group $M'):
        print('%-42s' % m + ''.join(cell(R, N, i, m, W) for i in range(len(N))))
