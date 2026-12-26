"""What do links between products do? python linkuse.py YEARS BEFORE[+FOLDER] AFTER[+FOLDER], for new games (NEW-*.json).
Per type: products made, income, paid by other companies, and how many products of others were built with it. Every match counts once; '<--' is outside the 95% range."""
import glob, os, statistics as st, sys
from collections import Counter, defaultdict
from health import L
years = int(sys.argv[1]); NAMES = {'Enterprise Management': 'Business Suite', 'Customer Relationship Management': 'Customer Manager', 'IT Service Management': 'Helpdesk', 'Accounting Software': 'Accounting', 'Database Software': 'Database', 'Software Testing': 'Testing Tool', 'Web Development Software': 'Web Software', 'Video Game Engine': 'Game Engine', 'Online Game Backend': 'Game Backend', 'GE Competitive Hacks': 'Online Cheats', 'GE Server Hosting': 'Server Hosting', 'Personal Computer': 'Computer'}
def read(folders):
    R = defaultdict(list)
    for g in sorted(sum([glob.glob(os.path.join(x, 'NEW-*.json')) for x in folders.split('+')], [])):
        d = L(g); y = d['date'] - years; by = {p['id']: p for p in d['products']}; q = {k: Counter() for k in ('made', 'income', 'paid', 'used')}; pair = Counter(); groups = Counter()
        for p in d['products']:
            if p['release'] < y + .02: continue
            t = p['type']; q['made'][t] += 1; q['income'][t] += (p['income'] or 0) / 1e6; q['paid'][t] += (p['licenceIncome'] or 0) / 1e6
            for x in set(tool(p)):
                if x in by: q['used'][by[x]['type']] += 1; pair[t, by[x]['type']] += 1
            for x in p['groups'] or []: groups[t, x if isinstance(x, str) else str(x)] += 1
        R[os.path.basename(g).split('_')[0]].append((q, pair, groups))
    return R
def tool(p):
    x = p['tools'] or []
    return [v for v in (x.values() if isinstance(x, dict) else x) if isinstance(v, int)]
if __name__ == '__main__':
    A, B = read(sys.argv[2]), read(sys.argv[3])
    for s in B:
        print('\n%s, matches %d and %d. Per match in %d years' % (s, len(A[s]), len(B[s]), years)); print('%-18s' % '' + ''.join('%22s' % h for h in ('made', 'income $M', 'paid by others $M', 'products built with it')))
        for t in sorted({t for m in A[s] + B[s] for t in m[0]['made']}):
            r = '%-18s' % NAMES.get(t, t)[:18]
            for k in ('made', 'income', 'paid', 'used'):
                a, b = [m[0][k][t] for m in A[s]], [m[0][k][t] for m in B[s]]; e = 2.1 * (st.variance(a) / len(a) + st.variance(b) / len(b)) ** .5 if min(len(a), len(b)) > 1 else 0
                r += '%9.1f %7.1f %-4s' % (st.mean(a), st.mean(b), '<--' if abs(st.mean(b) - st.mean(a)) > e else '')
            print(r)
        made = Counter(); pairs = Counter(); old = Counter(); omade = Counter()
        for m in B[s]: made += m[0]['made']; pairs += m[1]
        for m in A[s]: omade += m[0]['made']; old += m[1]
        print('  links used by at least one in 50 products, share of products before and after:')
        for (t, u), n in sorted(pairs.items()):
            if n / made[t] >= .02 and abs(n / made[t] - old[t, u] / max(1, omade[t])) > .04: print('  %-18s with %-18s %4.0f%% to %3.0f%%' % (NAMES.get(t, t)[:18], NAMES.get(u, u)[:18], 100 * old[t, u] / max(1, omade[t]), 100 * n / made[t]))
