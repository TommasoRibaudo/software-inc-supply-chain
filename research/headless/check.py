"""Do hidden matches (OUT) behave like the matches played on screen? python check.py OUT
Same six starting worlds, ten years. Compares the average per world; t beyond about 2.6 would be suspicious."""
import json, os, statistics as st, sys
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'code-mod-step1')
L = lambda f: json.load(open(f, encoding='utf8'))


def stats(d, s):
    U = {q['id']: q['income'] for q in s['products']}; C = {c['id'] for c in s['companies']}
    n = [q for q in d['products'] if q['id'] not in U]; o = [q for q in n if q['type'] == 'Operating System']
    # The game books part payments as income of the part, but they are money moved between companies, not sales
    paid = {}
    for l in (d.get('ledger') or '').split('\n')[1:]: f = l.split('|'); paid[int(f[1])] = paid.get(int(f[1]), 0) + float(f[5])
    inc = lambda Q: sum(max(0, q['income'] - paid.get(q['id'], 0) - U.get(q['id'], 0)) for q in Q) / 1e9
    return {'new products': len(n), 'quality': st.mean(q['quality'] for q in n), 'income $B': inc(d['products']),
            'new OS': len(o), 'OS quality': st.mean(q['quality'] for q in o), 'OS income $B': inc([q for q in d['products'] if q['type'] == 'Operating System']),
            'new companies': sum(c['id'] not in C for c in d['companies']), 'bankrupt': sum(c['bankrupt'] for c in d['companies']),
            'AI cash $B': sum(c['money'] for c in d['companies'] if not c['player'] and not c['bankrupt']) / 1e9}


if __name__ == '__main__':
    out = sys.argv[1]
    for m in ('off', 'on'):
        P = []
        for x in 'ABCDEF':
            s = L(os.path.join(R, 'off%s00.json' % x.lower())); h = [f for f in os.listdir(out) if f.startswith('SCTEST-S%s-2000_' % x) and f.endswith('_%s.json' % m)]
            if h: P.append((stats(L(os.path.join(R, 'p%s%s.json' % (x, m))), s), [stats(L(os.path.join(out, f)), s) for f in h]))
        print('\nmod %s, %d worlds, %d hidden matches\n%-14s %10s %10s %8s %6s' % (m, len(P), sum(len(h) for _, h in P), '', 'on screen', 'hidden', 'diff', 't'))
        for k in P[0][0]:
            a = [p[k] for p, _ in P]; b = [st.mean(q[k] for q in h) for _, h in P]; d = [y - x for x, y in zip(a, b)]
            e = st.stdev(d) / len(d) ** .5 if len(d) > 1 else 0
            print('%-14s %10.3f %10.3f %+8.3f %6s' % (k, st.mean(a), st.mean(b), st.mean(d), '%.1f' % (st.mean(d) / e) if e else '-'))
