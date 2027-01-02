"""Is the market more alive with the mod than without? Reads matches straight from the archive.
python alive.py NAME=WORDS[;WORDS] NAME=WORDS ...     the first group is what the others are compared with
WORDS: all must be in a match's line of results/all-matches.jsonl, e.g. "vanilla=NEW-2000|\"days\": 120|\"mod\": \"off\"|2026-12-27"
Every match counts once. '*' = differs from the first group by more than chance (Welch, 95%)."""
import json, lzma, math, os, statistics as st, sys
from collections import Counter, defaultdict
from concurrent.futures import ProcessPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); ARCHIVE = os.environ.get('SWINC_ARCHIVE', os.path.join(HERE, 'archive'))


def ranks(v):
    o = sorted(range(len(v)), key=lambda i: v[i]); r = [0.0] * len(v); i = 0
    while i < len(o):
        j = i
        while j + 1 < len(o) and v[o[j + 1]] == v[o[i]]: j += 1
        for k in range(i, j + 1): r[o[k]] = (i + j) / 2
        i = j + 1
    return r


def spearman(a, b):
    if len(a) < 5 or len(set(a)) < 2 or len(set(b)) < 2: return None
    a, b = ranks(a), ranks(b); ma, mb = st.mean(a), st.mean(b)
    return sum((x - ma) * (y - mb) for x, y in zip(a, b)) / math.sqrt(sum((x - ma) ** 2 for x in a) * sum((y - mb) ** 2 for y in b))


def gini(v):
    v = sorted(max(x, 0) for x in v); n = len(v); s = sum(v)
    return sum((2 * i - n + 1) * x for i, x in enumerate(v)) / (n * s) if s else 0


def look(a):
    run, file, days = a; d = json.load(lzma.open(os.path.join(ARCHIVE, 'runs', run, file), 'rt', encoding='utf8'))
    end = d['date']; start = end - int(days) / 12; P = {p['id']: p for p in d['products']}
    C = {c['id']: c for c in d['companies']}; ai = [c for c in d['companies'] if not c['player']]; alive = [c for c in ai if not c['bankrupt']]
    new = [p for p in d['products'] if p['release'] >= start + 1 and not C.get(p['dev'], {}).get('player')]      # made during the match, after a first year
    R = {'products a year': len(new) / (end - start - 1), 'quality': st.mean(p['quality'] for p in new), 'companies alive': len(alive),
         'companies founded in the match': sum(c['founded'] >= start for c in ai), 'gone bankrupt, of all': 100 * sum(c['bankrupt'] for c in ai) / len(ai),
         'cash: five richest hold %': 100 * sum(sorted((c['money'] for c in alive), reverse=True)[:5]) / max(1, sum(max(c['money'], 0) for c in alive)),
         'cash: unequal (Gini)': gini([c['money'] for c in alive]), 'customers spent $B a year': sum(p['income'] for p in new) / 1e9 / (end - start - 1)}
    # markets: a product type; who earns in it
    T = defaultdict(list)
    for p in new: T[p['type']].append(p)
    top, eff, makers, turn, turns, qpay, lowpay, ratio = [], [], [], 0, 0, [], [], []
    for t, L in T.items():
        inc = Counter()
        for p in L: inc[p['dev']] += p['income']
        s = sum(inc.values())
        if len(L) < 6 or s <= 0: continue
        top.append(100 * max(inc.values()) / s); eff.append(1 / sum((v / s) ** 2 for v in inc.values())); makers.append(len(inc))
        best = {}                                              # best seller of every 2 years of releases
        for p in L:
            k = int((p['release'] - start - 1) // 2)
            if k not in best or p['income'] > best[k]['income']: best[k] = p
        ks = sorted(best)
        for x, y in zip(ks, ks[1:]): turns += 1; turn += best[x]['dev'] != best[y]['dev']
        old = [p for p in L if p['release'] <= end - 2]         # two years on sale at least, so income is comparable
        r = spearman([p['quality'] for p in old], [p['income'] for p in old])
        if r is not None: qpay.append(r)
        if len(old) >= 8:
            o = sorted(old, key=lambda p: p['quality']); q = len(o) // 4; lo, hi = st.median(p['income'] for p in o[:q]), st.median(p['income'] for p in o[-q:]); m = st.median(p['income'] for p in o)
            if m > 0: lowpay.append(100 * lo / m); ratio.append(100 * hi / m)
    R.update({'markets (product types)': len(top), 'makers per market': st.mean(makers), 'makers that share a market (effective)': st.mean(eff), 'biggest maker takes %': st.mean(top),
              'best seller is from another maker than 2 years before %': 100 * turn / max(1, turns), 'better quality earns more (-1 to 1)': st.mean(qpay) if qpay else 0,
              'worst quarter earns, % of the middle product': st.mean(lowpay) if lowpay else 0, 'best quarter earns, % of the middle product': st.mean(ratio) if ratio else 0})
    # tools and parts: does the better one win customers?
    byType = defaultdict(list)
    for p in d['products']: byType[p['type']].append(p)
    pct, used, shareTop = [], Counter(), []
    for p in new:
        for t in p.get('tools') or []:
            if t not in P: continue
            tool = P[t]; used[t] += 1
            rivals = [x for x in byType[tool['type']] if p['release'] - 5 <= x['release'] <= p['release']]
            if len(rivals) >= 3: pct.append(sum(x['quality'] < tool['quality'] for x in rivals) / (len(rivals) - 1) if tool in rivals else 0.5)
    U = defaultdict(Counter)
    for t, n in used.items(): U[P[t]['type']][P[t]['dev']] += n
    for t, c in U.items():
        if sum(c.values()) >= 10: shareTop.append(1 / sum((v / sum(c.values())) ** 2 for v in c.values()))
    R.update({'chosen tool or part is better than % of its rivals': 100 * st.mean(pct) if pct else 0, 'tool makers that share a type (effective)': st.mean(shareTop) if shareTop else 0})
    # money between companies
    led = [l.split('|') for l in (d.get('ledger') or '').split('\n')[1:] if l]; got = Counter(); total = 0
    for l in led:
        if int(l[1]) in P: got[P[int(l[1])]['dev']] += float(l[5]); total += float(l[5])
    sales = Counter()
    for p in d['products']: sales[p['dev']] += p['income']
    R.update({'paid between companies, % of sales': 100 * total / max(1, sum(sales.values())), 'companies earning from other companies': sum(1 for c in alive if got[c['id']] > 1e6),
              'companies with 10%+ of income from other companies': sum(1 for c in alive if got[c['id']] > 0.1 * (got[c['id']] + sales[c['id']]) and got[c['id']] > 1e6)})
    return R


def welch(a, b):
    if len(a) < 3 or len(b) < 3: return False
    va, vb = st.variance(a) / len(a), st.variance(b) / len(b)
    return va + vb > 0 and abs(st.mean(a) - st.mean(b)) / math.sqrt(va + vb) > 2.05


if __name__ == '__main__':
    lines = open(os.path.join(HERE, 'results', 'all-matches.jsonl'), encoding='utf8').read().split('\n'); G = []
    for a in sys.argv[1:]:
        name, words = a.split('=', 1); M = []
        for alt in words.split(';'):
            M += [json.loads(l) for l in lines if l and all(w in l for w in alt.split('|'))]
        G.append((name, [(m['run'], m['file'], m['days']) for m in M]))
    with ProcessPoolExecutor(3) as ex: D = [(n, list(ex.map(look, M, chunksize=4))) for n, M in G]
    print('%-58s' % '' + ''.join('%16s' % ('%s (%d)' % (n, len(v))) for n, v in D))
    for k in D[0][1][0]:
        base = [r[k] for r in D[0][1]]
        print('%-58s' % k + ''.join('%15.2f%s' % (st.mean(r[k] for r in v), '*' if i and welch(base, [r[k] for r in v]) else ' ') for i, (n, v) in enumerate(D)))
