# How many markets have one seller, and what a price rise does. Run from the research folder. Numbers are in docs/MONOPOLY.md.
import json, glob, collections

def markets(path, years=5):
    d = json.load(open(path, encoding='utf-8-sig'))
    by = collections.defaultdict(collections.Counter)
    for p in d['products']:
        if p.get('inHouse') or p['release'] <= 1970 or p['release'] < d['date'] - years: continue
        by[(p['type'], p['cat'])][p['dev']] += p.get('users', 0)
    return list(by.values())

for name, pattern in (('1990', 'headless/starts/GE1S-1990.json'), ('2000', 'headless/starts/S?-2000.json'), ('2010', 'code-mod-step1/p?off.json')):
    m = [x for f in glob.glob(pattern) for x in markets(f)]
    used = [x for x in m if sum(x.values()) > 0]
    print(name, len(m), 'markets', *('%d%%' % round(100 * sum(t(len(x)) for x in m) / len(m)) for t in (lambda n: n == 1, lambda n: n == 2, lambda n: n > 2)),
          'leader over 70%%: %d%%' % round(100 * sum(max(x.values()) > .7 * sum(x.values()) for x in used) / len(used)))

# MarketSimulation.PriceFactEval and PricePenalty
F = [.1,.14,.18,.24,.31,.42,.6,.8,.92,1.05,1.12,1.18,1.21,1.23,1.24,1.23,1.21,1.18,1.12,1.05,1,.9,.8,.65,.5,.38,.27,.2,.16,.12,.1,.09,.08,.07,.06,.05,.04,.03,.02,.01,0]
def appeal(r):
    x = r * 20; i = min(int(x), 39); return F[i] + (F[i + 1] - F[i]) * (x - i)
def units(share, r):
    rivals = 1 / share - 1
    return appeal(r) / (appeal(r) + rivals) * (1 if r <= 1.75 else max(0, (2 - r) / .25)) / share
for share in (1, .95, .9, .7, .5):
    best = max((i / 100 for i in range(30, 200)), key=lambda r: r * units(share, r))
    print('share %3d%%: best price %.2f, income %+d%%, kept at 1.75x %d%%' % (share * 100, best, round(100 * best * units(share, best)) - 100, round(100 * units(share, 1.75))))
