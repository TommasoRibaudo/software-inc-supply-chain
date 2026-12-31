"""What rivals' exclusive apps and upgrades do, from the output of hold-cells.py.
  python hold-rivals.py OUT OFF     ten-year markets (cells idle/...), OFF is a folder with the same matches and the rule off
  python hold-rivals.py OUT         player matches, each cell against the one with the same start and Renew=0 or ExclusiveOthers=0"""
import collections, glob, json, math, os, re, sys


def m(v):
    v = list(v); a = sum(v) / len(v); return a, 2 * math.sqrt(sum((x - a) ** 2 for x in v) / max(1, len(v) - 1) / len(v))
def text(n): return open(os.path.join(n, 'log.txt'), encoding='utf8').read()
def market(n):
    o = {}
    for f in sorted(glob.glob(n + '/*.json')):
        d = json.load(open(f, encoding='utf8')); r = {}; C = {c['id']: c for c in d['companies']}
        for kind in ('Computer', 'Phone', 'Console'):
            by = collections.Counter()
            for p in d['products']:
                if p['type'] == 'Operating System' and p['cat'] == kind: by[p['dev']] += p['users']
            r['biggest ' + kind + ' %'] = 100 * max(by.values()) / max(1, sum(by.values())) if by else 0
        ai = [c for c in C.values() if not c['bankrupt'] and not c['player']]; r['companies'] = len(ai); r['cash bn'] = sum(c['money'] for c in ai) / 1e9
        makers = {p['dev'] for p in d['products'] if p['type'] == 'Operating System' and p['users'] > 0}; r['makers'] = sum(c['id'] in makers for c in ai)
        r['makers cash bn'] = sum(c['money'] for c in ai if c['id'] in makers) / 1e9; r['new systems'] = sum(p['type'] == 'Operating System' and p['release'] >= 2001 for p in d['products'])
        o[os.path.basename(f)] = r
    return o


if __name__ == '__main__':
    R = sys.argv[1]
    if len(sys.argv) > 2:
        off = market(sys.argv[2]); print('rule off', {k: round(m(v[k] for v in off.values())[0], 1) for k in next(iter(off.values()))})
        for n in sorted(glob.glob(R + '/idle*')):
            if not os.path.isdir(n): continue
            x = text(n); print('\n' + os.path.basename(n)); k = [tuple(map(int, g)) for g in re.findall(r'exclusive apps at most (\d+), others chose it (\d+) of \d+ times \(of \d+ apps of system makers\), opened up (\d+), had (\d+) made', x)]
            print('  most at once, chosen, opened up, commissioned:', k); a = market(n)
            for q in off[next(iter(off))]: print('  %-20s %+.1f +- %.1f' % ((q,) + m(a[f][q] - off[f][q] for f in off if f in a)))
    D = {os.path.basename(n): [float(b) / 1e6 for b in re.findall(r'part exclusive end .*? all ([\d.-]+)', text(n))] for n in sorted(glob.glob(R + '/*')) if os.path.isdir(n) and 'idle' not in n}
    U = {n: [float(b) / 1e6 for b in re.findall(r'month 36 system.*?users ([\d.]+) of', text(os.path.join(R, n)))] for n in D}
    S = {n: [float(b) / 1e6 for b in re.findall(r'month 36 system [\d.]+ ([\d.]+),', text(os.path.join(R, n)))] for n in D}
    print()
    for n in D:
        w = n.replace('Others1', 'Others0') if 'Others1' in n else re.sub(r'Renew[\d.]+', 'Renew0', n)
        if w == n or w not in D: continue
        d = [a - b for a, b in zip(D[n], D[w])]
        print('%-52s n%d income %.0f -> %.0f (%+.1f +- %.1f, %+.0f%%, won %d) users %+.2f +- %.2f of %.2f M' % ((n, len(d), m(D[w])[0], m(D[n])[0]) + m(d) + (100 * m(d)[0] / m(D[w])[0], sum(x > 0 for x in d)) + m(a - b for a, b in zip(U[n], U[w])) + (m(U[w])[0],)))
