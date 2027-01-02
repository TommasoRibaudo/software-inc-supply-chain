"""What does a price for companies bring the player with computer parts?  python cheap.py NAME=OUT [NAME=OUT ...]
For matches played with --own TYPE:best:1:12 --set Orders=1, the same starts and seeds in every folder. The first folder is what the others are compared with, match by match."""
import glob, json, os, random, statistics as st, sys
R = {}
for a in sys.argv[1:]:
    n, folder = a.split('=', 1); R[n] = {}
    for f in sorted(glob.glob(os.path.join(folder, '*_on.json'))):
        d = json.load(open(f, encoding='utf8')); P = {p['id']: p for p in d['products']}
        me = next(c for c in d['companies'] if c['player']); mine = {i for i, p in P.items() if p['dev'] == me['id']}; kinds = {P[i]['type'] for i in mine}
        L = [l.split('|') for l in d['ledger'].split('\n')[1:]]
        new = [l for l in L if int(l[0]) in P and P[int(l[0])]['dev'] != me['id'] and P[int(l[0])]['release'] >= 2001 and l[2] in kinds and float(l[9]) > 0]
        us = [l for l in new if int(l[1]) in mine]
        R[n][os.path.basename(f)] = {'buyers': len(us), 'of all possible %': 100 * len(us) / max(1, len(new)), 'they paid $M': sum(float(l[5]) for l in us) / 1e6, 'cash at the end $M': me['money'] / 1e6}
base = next(iter(R)); same = sorted(set.intersection(*(set(v) for v in R.values()))); print(len(same), 'matches in every folder'); random.seed(1)
for m in R[base][same[0]]:
    print(m)
    for n in R:
        v = [R[n][f][m] for f in same]; d = [R[n][f][m] - R[base][f][m] for f in same]
        b = sorted(st.mean(random.choices(d, k=len(d))) for _ in range(4000))
        print('  %-10s average %8.1f  middle %8.1f  none %2d' % (n, st.mean(v), st.median(v), sum(x <= 0 for x in v)) + ('' if n == base else '   against %s %+7.1f (95%%: %+.1f to %+.1f), better in %d, worse in %d' % (base, st.mean(d), b[100], b[3899], sum(x > 0 for x in d), sum(x < 0 for x in d))))
