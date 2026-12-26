"""How healthy is the market, and how easy is it to earn money? With the mod against without.
python health.py OUT start.json [start.json ...]      matches with an idle player
python health.py OUT start.json ... --player          matches played with --own: what the player's products brought in
Matches from one start share a past, so with several starts each start counts once. 'range' is the 95% range of the change."""
import json, os, re, statistics as st, sys
from collections import defaultdict
L = lambda f: json.load(open(f, encoding='utf8'))
T = {1: 12.7, 2: 4.303, 3: 3.182, 4: 2.776, 5: 2.571, 6: 2.447, 11: 2.201, 23: 2.069}
med = lambda v: st.median(v) if v else 0
mean = lambda v: st.mean(v) if v else 0


def paid(d):
    "What each product paid other companies for parts and tools. Without the mod that is only the game's own licence fee"
    m = defaultdict(float)
    for p in d['products']: m[p['id']] += p['toolPaid']
    for l in (d['ledger'] or '').split('\n')[1:]:
        x = l.split('|')
        if len(x) > 9: m[int(x[0])] += float(x[5])
    return m


FREE = 2   # the game's own maker of free products, also used for open source


def market(d, s):
    old = {p['id'] for p in s['products']}; was = {c['id'] for c in s['companies']}
    P = [p for p in d['products'] if p['id'] not in old and not p['inHouse'] and p['dev'] != FREE]; C = [c for c in d['companies'] if not c['player'] and c['id'] != FREE]; fee = paid(d)
    alive = [c for c in C if not c['bankrupt']]; years = d['date'] - s['date']
    cust = lambda p: p['income'] - p['licenceIncome']                     # what people in the shops paid
    net = lambda p: p['income'] - p['units'] * p['hardware'] - fee[p['id']]
    by = defaultdict(float); types = defaultdict(lambda: defaultdict(float)); makers = defaultdict(set)
    for p in P:
        by[p['dev']] += cust(p); types[p['type']][p['dev']] += cust(p)
        if p['release'] > d['date'] - 5: makers[p['type']].add(p['dev'])
    tot = sum(by.values()); ripe = [p for p in P if p['release'] < d['date'] - 2]      # had two years to sell
    new = [c for c in alive if c['id'] not in was]; ids = {c['id'] for c in new}; cash = sorted((c['money'] for c in alive), reverse=True)
    q = {}
    q['HEALTH products a year'] = len(P) / years
    q['different types released'] = len(types)
    q['free products a year'] = sum(p['dev'] == FREE and p['id'] not in old for p in d['products']) / years
    q['quality'] = mean([p['quality'] for p in P])
    q['quality, last 5 years'] = mean([p['quality'] for p in P if p['release'] > d['date'] - 5])
    q['copies sold, millions a year'] = sum(p['units'] for p in P) / years / 1e6
    q['spent by customers, $B a year'] = tot / years / 1e9
    q['companies alive'] = len(alive)
    q['old companies gone'] = len([1 for c in s['companies'] if not c['player'] and not c['bankrupt']]) - (len(alive) - len(new))
    q['new companies alive'] = len(new)
    q['top 5 companies, % of sales'] = 100 * sum(sorted(by.values(), reverse=True)[:5]) / tot
    q['leader per type, % of sales'] = 100 * mean([max(v.values()) / sum(v.values()) for v in types.values() if sum(v.values()) > 0])
    q['types with one maker, %'] = 100 * mean([len(v) == 1 for v in makers.values()])
    q['paid to other makers, % of sales'] = 100 * sum(p['licenceIncome'] for p in P) / tot
    q['richest company, % of cash'] = 100 * cash[0] / sum(c for c in cash if c > 0)
    q['companies in debt'] = sum(c < 0 for c in cash)
    q['EARNING cash of all AI, $B'] = sum(cash) / 1e9
    q['cash of the median AI, $M'] = med(cash) / 1e6
    q['cash of the median newcomer, $M'] = med([c['money'] for c in new]) / 1e6
    q['newcomers over $100M, %'] = 100 * mean([c['money'] > 1e8 for c in new])
    q['newcomers share of sales, %'] = 100 * sum(v for k, v in by.items() if k in ids) / tot
    q['median product after costs, $M'] = med([net(p) for p in ripe]) / 1e6
    q['products under $1M, %'] = 100 * mean([net(p) < 1e6 for p in ripe])
    q['weak products (<0.5), median $M'] = med([net(p) for p in ripe if p['quality'] < .5]) / 1e6
    q['good products (>0.8), median $M'] = med([net(p) for p in ripe if p['quality'] > .8]) / 1e6
    return q


def player(d, s):
    # Only cash counts: a product's own sales include what it earned for its maker before the player got it
    me = next(c for c in d['companies'] if c['player']); start = next(c for c in s['companies'] if c['player'])['money']
    P = [p for p in d['products'] if p['dev'] == me['id']]
    return {'products given': len(P), 'quality': mean([p['quality'] for p in P]), 'cash gained, $M': (me['money'] - start) / 1e6,
            'from other companies, $M': sum(p['licenceIncome'] for p in P) / 1e6, 'made a loss, %': 100 * (me['money'] < start), 'over $5M, %': 100 * (me['money'] - start > 5e6), 'over $20M, %': 100 * (me['money'] - start > 2e7)}


if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if x != '--player']; f = player if '--player' in sys.argv else market; out = a[0]; W = defaultdict(list)
    for x in a[1:]:
        s = L(x); n = os.path.splitext(s['file'])[0].replace(' ', '-')
        for z in sorted(os.listdir(out)):
            m = re.fullmatch(re.escape(n) + r'_s(\d+)_on\.json', z)
            if m and os.path.exists(os.path.join(out, z.replace('_on.', '_off.'))): W[n].append([f(L(os.path.join(out, z.replace('_on.', k))), s) for k in ('_off.', '_on.')])
    rows = [[{k: mean([v[i][k] for v in p]) for k in p[0][0]} for i in (0, 1)] for p in W.values()] if len(W) > 1 else list(W.values())[0]
    n = len(rows); print('%d matches with and as many without, from %d starts' % (sum(map(len, W.values())), len(W)))
    print('%-36s %9s %9s %8s   %s' % ('', 'without', 'with', 'change', 'range of the change'))
    for k in rows[0][0]:
        d = [r[1][k] - r[0][k] for r in rows]; m = mean([r[0][k] for r in rows]); e = T.get(n - 1, 2.1) * st.stdev(d) / n ** .5; x = mean(d)
        print('%-36s %9.2f %9.2f %+8.2f   %+.2f to %+.2f%s%s' % (k, m, m + x, x, x - e, x + e, '  (%+.0f%%)' % (100 * x / m) if m > 0 else '', '  <-- not chance' if abs(x) > e else ''))
    if f is player:
        for i, w in ((0, 'without'), (1, 'with')):
            v = sorted(r[i]['cash gained, $M'] for p in W.values() for r in p); print('%-8s cash gained, worst to best tenth: %.0f  %.0f  half %.0f  %.0f  %.0f' % (w, v[0], v[len(v) // 10], med(v), v[-1 - len(v) // 10], v[-1]))
