"""Is squeezing customers still worth it when they can sue?  python court.py FOLDER NAME [NAME ...]   The first one is the comparison.
FOLDER holds NAME/ (matches) and NAME.game.log (every line starts with 'copy N: '). Matches with CourtPay=1, so the player pays the whole claim.
Paid = what companies outside the player's group paid for using the player's products. Net = paid minus the claims. Pairs by starting world; 'range' is the 95% range over the worlds."""
import glob, json, os, re, statistics as st, sys
folder, R = sys.argv[1], {}
for n in sys.argv[2:]:
    log = open(os.path.join(folder, n + '.game.log'), encoding='utf8', errors='replace').read(); W = R[n] = {}
    files = sorted(glob.glob(os.path.join(folder, n, '*_on.json'))); worlds = sorted({os.path.basename(f).split('_s')[0] for f in files})
    ends = {}
    for c, k, claim, others, back in re.findall(r'copy (\d+): .*player sued (\d+) for (\d+), others gave back (\d+) times (\d+)', log): ends.setdefault(int(c), []).append((int(k), int(claim) / 1e6, int(others), int(back) / 1e6))
    for i, w in enumerate(worlds):                         # run.py gives every copy one world, seeds in order
        mine = [f for f in files if os.path.basename(f).startswith(w + '_s')]; assert len(mine) == len(ends[i]), (n, w, len(mine), len(ends[i]))
        for f, e in zip(mine, ends[i]):
            d = json.load(open(f, encoding='utf8')); P = {p['id']: p for p in d['products']}; C = {c['id']: c for c in d['companies']}
            me = next(c['id'] for c in d['companies'] if c['player']); group = {me} | {i for i, c in C.items() if c.get('owner') == me}
            L = [l.split('|') for l in d['ledger'].split('\n')[1:]]
            paid = sum(float(l[5]) for l in L if int(l[1]) in P and P[int(l[1])]['dev'] in group and int(l[0]) in P and P[int(l[0])]['dev'] not in group) / 1e6
            W.setdefault(w, []).append((paid, paid - e[1]) + e)
base = sys.argv[2]; mean = lambda v, k: st.mean(x[k] for x in v)
print('%-16s %8s %8s %8s %18s %7s %9s %12s' % ('', 'paid $M', 'claims', 'net', 'net against first', 'sued', 'others', 'gave back $M'))
for n, W in R.items():
    d = [mean(W[w], 1) - mean(R[base][w], 1) for w in W]; b = st.mean(mean(v, 1) for v in R[base].values()); A = [x for v in W.values() for x in v]
    e, b = 2.571 * st.stdev(d) / len(d) ** .5, b or 1
    print('%-16s %8.1f %8.1f %8.1f %+7.0f%% %+4.0f..%+-4.0f %4d/%d %9.1f %12.1f' % (n, mean(A, 0), mean(A, 3), mean(A, 1), 100 * st.mean(d) / b, 100 * (st.mean(d) - e) / b, 100 * (st.mean(d) + e) / b, sum(x[2] > 0 for x in A), len(A), mean(A, 4), mean(A, 5)))
