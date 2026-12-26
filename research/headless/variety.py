"""How evenly are parts and tools used, and do different companies pick different ones?
python variety.py name=FOLDER:on [name=FOLDER:off,FOLDER2:off ...]    * = differs from the first column by more than chance"""
import glob, json, re, statistics as st, sys
from collections import Counter, defaultdict
eff = lambda c: 1 / sum((v / sum(c.values())) ** 2 for v in c.values())
M = 0xffffffff


def trait(a, b):
    """The same sum as Trait in PartChoice.cs"""
    x = (a * 2654435761 + b * 2246822519 + 374761393) & M
    x = ((x ^ x >> 15) * 2246822519) & M; x = ((x ^ x >> 13) * 3266489917) & M; x ^= x >> 16
    return (x >> 8) / 16777216


def one(f):
    d = json.load(open(f, encoding='utf8')); P = {p['id']: p for p in d['products']}; new = [p for p in d['products'] if p['release'] >= 2002 and not p['inHouse']]
    use = defaultdict(Counter); mk = defaultdict(Counter); pos = defaultdict(list); lead = defaultdict(lambda: defaultdict(Counter)); r = {}
    for p in new:
        k = int(trait(p['dev'], 0) * 3) if p['dev'] is not None else 1
        for t in p['tools']:
            t = P.get(t)
            if not t: continue
            use[t['type']][t['id']] += 1; mk[t['type']][t['dev']] += 1; lead[t['type']][int((p['release'] - 2002) // 2)][t['id']] += 1
            off = [o['quality'] for o in d['products'] if o['type'] == t['type'] and not o['inHouse'] and p['release'] - 6.5 < o['release'] <= p['release'] - 1]
            if len(off) > 2: pos[k].append(sum(o < t['quality'] for o in off) / len(off))
    big = [k for k in use if sum(use[k].values()) >= 20]
    r['top product share %'] = 100 * st.mean(max(use[k].values()) / sum(use[k].values()) for k in big)
    r['products sharing the buyers'] = st.mean(eff(use[k]) for k in big)
    r['makers sharing the buyers'] = st.mean(eff(mk[k]) for k in big)
    r['never used %'] = 100 * st.mean(t['id'] not in use[t['type']] for t in new if t['type'] in big and t['release'] < 2008)
    ch = [L[a].most_common(1)[0][0] != L[b].most_common(1)[0][0] for L in (lead[k] for k in big) for a, b in zip(sorted(L), sorted(L)[1:])]
    r['leader changes in two years %'] = 100 * st.mean(ch); a = sum(pos.values(), [])
    r['picks from the weak third %'] = 100 * st.mean(x < 1 / 3 for x in a); r['picks from the good third %'] = 100 * st.mean(x >= 2 / 3 for x in a)
    for k, n in enumerate(('budget', 'middle', 'premium')): r[n + ' makers: from the good third %'] = 100 * st.mean(x >= 2 / 3 for x in pos[k])
    r['new products'] = len(new); r['their quality'] = st.mean(p['quality'] for p in new); r['their income $B'] = sum(p['income'] - p['licenceIncome'] for p in new) / 1e9; r['types released'] = len({p['type'] for p in new})
    r['AI cash $B'] = sum(c['money'] for c in d['companies'] if not c['player'] and not c['bankrupt']) / 1e9; r['bankrupt'] = sum(c['bankrupt'] for c in d['companies'])
    return r


if __name__ == '__main__':
    R = {}
    for a in sys.argv[1:]:
        n, L = a.split('=', 1); R[n] = defaultdict(list)
        for x in L.split(','):
            d, m = x.rsplit(':', 1)
            for f in glob.glob(d + '/SCTEST-S?-2000_s*_%s.json' % m): R[n][re.search('SCTEST-(S.)', f).group(1)].append(one(f))
    N = list(R); print('%-38s' % '' + ''.join('%11s' % n for n in N))
    for m in R[N[0]]['SA'][0]:
        g = lambda n: [st.mean(x[m] for x in v) for _, v in sorted(R[n].items())]; out = '%-38s' % m
        for n in N:
            d = [y - x for x, y in zip(g(N[0]), g(n))]; out += '%10.2f%s' % (st.mean(g(n)), '*' if n != N[0] and abs(st.mean(d)) > 2.571 * st.stdev(d) / len(d) ** .5 else ' ')
        print(out)
