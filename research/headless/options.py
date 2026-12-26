"""How many options does the player have when a product needs a part or tool?
python options.py name=FOLDER:on [name=FOLDER:off ...]    several folders for one name: name=A:off,B:off
Looks at every type that others build on, each January from two years after the start. An option is sold by its maker and at most five years old, the game's own limit."""
import glob, json, re, statistics as st, sys
from collections import defaultdict
HW = {'Processor', 'Motherboard', 'Computer Case', 'Graphics Card', 'Memory', 'Storage', 'Power Supply'}
YEAR = {'yes': (.08, .1), 'no': (0, 0)}


def terms(p, v, now, hw, age):
    """The mod's price: share of sales for tools, times the standard price for computer parts"""
    y, n = YEAR[age]; a = st.mean(o['quality'] for o in v); pl = min(1, max(0, .5 + (p['quality'] - a) / .5)); k = 1 - y * max(0, now - p['release'] - 1)
    if any(o['dev'] == p['dev'] and o['release'] > p['release'] for o in v): k *= 1 - n
    return max(.6, (.8 + .6 * pl * pl) * k) if hw else .08 * pl * pl * k


def front(v, cost):
    """Options that no other option beats on both quality and price"""
    return [p for p in v if not any(o is not p and o['quality'] >= p['quality'] and cost[o['id']] <= cost[p['id']] and (o['quality'] > p['quality'] or cost[o['id']] < cost[p['id']]) for o in v)]


def one(f):
    d = json.load(open(f, encoding='utf8')); P = {p['id']: p for p in d['products']}; need = {P[t]['type'] for p in d['products'] for t in p['tools'] if t in P}; r = defaultdict(list)
    for now in range(2002, int(d['date']) + 1):
        by = defaultdict(list)
        for p in d['products']:
            if not p['inHouse'] and p['type'] in need and 0 <= now - p['release'] < 5: by[p['type']].append(p)
        for t in need:
            v = by[t]; r['on sale'].append(len(v)); r['makers'].append(len({p['dev'] for p in v})); r['one maker or none %'].append(100 * (len({p['dev'] for p in v}) < 2))
            if len(v) < 2: continue
            q = [p['quality'] for p in v]; r['at least Good (quality 0.6+)'].append(sum(x >= .6 for x in q)); r['gap best to worst quality'].append(max(q) - min(q)); r['age of the oldest, years'].append(max(now - p['release'] for p in v))
            hw = t in HW; w = .15 if hw else 1
            for a in YEAR: r['worth considering, age rule: ' + a].append(len(front(v, {p['id']: terms(p, v, now, hw, a) * w for p in v})))
            r['worth considering, no price rule'].append(len(front(v, {p['id']: 0 for p in v})))
            if t == '2D Editor': r['2D Editors on sale'].append(len(v)); r['2D Editor makers'].append(len({p['dev'] for p in v}))
    return {k: st.mean(x) for k, x in r.items()}


if __name__ == '__main__':
    R = {}
    for a in sys.argv[1:]:
        n, L = a.split('=', 1); R[n] = defaultdict(list)
        for x in L.split(','):
            d, m = x.rsplit(':', 1)
            for f in glob.glob(d + '/SCTEST-S?-2000_s*_%s.json' % m): R[n][re.search('SCTEST-(S.)', f).group(1)].append(one(f))
    N = list(R); print('%-36s' % '' + ''.join('%14s' % n for n in N))
    for m in R[N[0]]['SA'][0]:
        g = lambda n: [st.mean(x[m] for x in v if m in x) for _, v in sorted(R[n].items())]
        out = '%-36s' % m
        for n in N:
            d = [y - x for x, y in zip(g(N[0]), g(n))]; e = 2.571 * st.stdev(d) / len(d) ** .5
            out += '%13.2f%s' % (st.mean(g(n)), '*' if n != N[0] and abs(st.mean(d)) > e else ' ')
        print(out)
    print('* = differs from the first column by more than chance (95% range over the six worlds)')
