"""Two or more batches of matches from the same saved worlds against each other:
python against.py [--player | --types] NAME=FOLDER[+FOLDER][:off] NAME=FOLDER ...
The first batch is what the others are compared with. ':off' takes the matches without the mod.
Matches from one start share a past, so each start counts once. 'range' is the 95% range of the change."""
import glob, os, re, statistics as st, sys
from collections import defaultdict
from concurrent.futures import ProcessPoolExecutor
from health import L, T, market, player, med, mean
HERE = os.path.dirname(os.path.abspath(__file__))


KINDS = 'Human Resources Software|Enterprise Management|Business Intelligence|Groupware|Identity and Access Management|Integration Middleware|Network Management|IT Service Management|Database Software|Version Control|Developer Tools|Accounting Software|Customer Relationship Management|Project Management|Document Management|Backup and Recovery|Virtualization Software|Build Automation|Software Testing|Web Development Software'.split('|')


def types(d, s):
    "Per type that has business products: what customers paid a year in $M, products released a year, makers with a product of the last 5 years"
    # Old products count too, minus what they had earned at the start: contracts keep them selling for longer
    had = {p['id']: p['income'] - p['licenceIncome'] for p in s['products']}; y = d['date'] - s['date']; P = [p for p in d['products'] if not p['inHouse'] and p['dev'] != 2]; q = {}
    earn = lambda K: sum(p['income'] - p['licenceIncome'] - had.get(p['id'], 0) for p in K) / y / 1e6; new = lambda K: sum(p['id'] not in had for p in K) / y
    rest = [p for p in P if p['type'] not in KINDS]; busy = [p for p in P if p['type'] in KINDS]
    q['all these types: $M a year'] = earn(busy); q['all these types: products'] = new(busy); q['everything else: $M a year'] = earn(rest); q['everything else: products'] = new(rest)
    for k in KINDS:
        K = [p for p in P if p['type'] == k]; n = k[:22]
        q[n + ': $M a year'] = earn(K); q[n + ': products'] = new(K); q[n + ': makers'] = len({p['dev'] for p in K if p['release'] > d['date'] - 5})
    return q


def one(x):
    g, start, f = x; return f(L(g), L(start))


if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if not x.startswith('--')]; f = player if '--player' in sys.argv else types if '--types' in sys.argv else market
    S = {os.path.splitext(L(x)['file'])[0].replace(' ', '-'): x for x in glob.glob(os.path.join(HERE, 'starts', '*.json'))}; R = {}; J = []
    for x in a:
        n, d = x.split('=', 1); w = '_off.json' if d.endswith(':off') else '_on.json'; d = d[:-4] if d.endswith(':off') else d
        R[n] = defaultdict(list)
        for g in sorted(sum([glob.glob(os.path.join(p, '*' + w)) for p in d.split('+')], [])):
            k = re.sub(r'_s\d+$', '', os.path.basename(g)[:-len(w)]); J.append((n, k, (g, S[k], f)))
    with ProcessPoolExecutor(5) as e:
        for (n, k, _), q in zip(J, e.map(one, [j[2] for j in J])): R[n][k].append(q)
    N = list(R); both = [k for k in S if all(R[n][k] for n in N)]
    print('starts %d, matches: %s' % (len(both), ', '.join('%s %d' % (n, sum(len(R[n][k]) for k in both)) for n in N)))
    print('%-36s' % '' + ''.join('%11s' % n[-10:] for n in N) + ''.join('   %-32s' % ('%s against %s' % (n, N[0])) for n in N[1:]))
    for q in R[N[0]][both[0]][0]:
        V = {n: [mean([m[q] for m in R[n][k]]) for k in both] for n in N}; t = ''
        for n in N[1:]:
            if len(both) > 1:
                d = [y - x for x, y in zip(V[N[0]], V[n])]; r = T.get(len(both) - 1, 2.1) * st.stdev(d) / len(d) ** .5; m = mean(d)
            else:
                x, y = [m[q] for m in R[N[0]][both[0]]], [m[q] for m in R[n][both[0]]]; m = mean(y) - mean(x); r = 2.1 * (st.variance(x) / len(x) + st.variance(y) / len(y)) ** .5
            t += '   %-32s' % ('%+.2f to %+.2f%s' % (m - r, m + r, '  <-- real' if abs(m) > r else ''))
        print('%-36s' % q + ''.join('%11.2f' % mean(V[n]) for n in N) + t)
    if f is player:
        for n in N:
            v = sorted(m['cash gained, $M'] for k in both for m in R[n][k]); print('%-12s cash gained, $M: worst %.0f, worst tenth %.0f, middle %.0f, best tenth %.0f, best %.0f' % (n, v[0], v[len(v) // 10], med(v), v[-1 - len(v) // 10], v[-1]))
