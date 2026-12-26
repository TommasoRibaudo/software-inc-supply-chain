"""What does the player get from owning a part?  python own.py OUT
For matches played with run.py --own. Buyers = products released from a year after the start that use the player's part."""
import json, os, sys, statistics as st
rows = []
for line in open(os.path.join(sys.argv[1], 'given.txt')):
    f, i = line.split(); i = int(i)
    if not i: print(f, 'no recent product to give'); continue
    d = json.load(open(os.path.join(sys.argv[1], f), encoding='utf8')); P = {p['id']: p for p in d['products']}
    me = P[i]; begin = 2001 if '2000' in f else 1991
    L = [l.split('|') for l in d['ledger'].split('\n')[1:]]
    uses = [l for l in L if int(l[0]) in P and int(l[1]) in P and l[2] == me['type'] and begin <= P[int(l[0])]['release'] < begin + 4]
    mine = [l for l in uses if int(l[1]) == i]
    paid = sum(float(l[5]) for l in L if int(l[1]) == i)
    rows.append((len(mine) / len(uses) if uses else 0, len(mine), paid))
    print('%-28s quality %.2f  buyers %3d of %3d (%2.0f%%)  part payments $%.1fM  licence fees $%.1fM' % (f, me['quality'], len(mine), len(uses), 100 * rows[-1][0], paid / 1e6, me['licenceIncome'] / 1e6))
if rows: print('average share of buyers %.0f%%, buyers %.1f, part payments $%.1fM' % (100 * st.mean(r[0] for r in rows), st.mean(r[1] for r in rows), st.mean(r[2] for r in rows) / 1e6))
