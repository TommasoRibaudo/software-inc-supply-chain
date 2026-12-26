"""Is every part paid exactly? python payments.py OUT start.json [start.json ...]
Paid should be (units sold since the mod was on - free units) x unit price, for every computer and part. For tools with a share of sales: that share of what customers paid since the mod was on."""
import glob, json, os, sys
L = lambda f: json.load(open(f, encoding='utf8'))
n = old = gone = 0; gone_paid = 0; mixed = royal = 0; bad = []; total = 0
for f in sys.argv[2:]:
    s = L(f); before = {p['id']: p['units'] for p in s['products']}; earned = {p['id']: p['income'] - p['licenceIncome'] for p in s['products']}
    for g in glob.glob(os.path.join(sys.argv[1], os.path.splitext(s['file'])[0].replace(' ', '-') + '_s*_on.json')):
        d = L(g); units = {p['id']: p['units'] for p in d['products']}; sales = {p['id']: p['income'] - p['licenceIncome'] for p in d['products']}
        ordered = {(int(x[1]), int(x[2])) for x in (l.split('|') for l in (d.get('orders') or '').split('\n')) if x[0] == 'D'}   # paid per batch: see orders.py
        for line in (d['ledger'] or '').split('\n')[1:]:
            v = line.split('|'); buyer, price, last, paid, free = int(v[0]), float(v[3]), int(v[4]), float(v[5]), float(v[8])
            if (buyer, int(v[1])) in ordered: continue
            share = float(v[10]) if len(v) > 11 else 0
            if price <= 0 and share <= 0: continue
            if buyer not in units: gone += 1; gone_paid += paid; continue     # the game drops very old products, so there is nothing to check against
            n += 1; total += paid; old += buyer in before
            want = (units[buyer] - before.get(buyer, 0) - free) * price
            if share > 0:
                # A tool that was free for part of the time cannot be checked from the end result. Income may dip a little when copies are returned.
                if free > 0: mixed += 1; continue
                want = (max(sales[buyer], float(v[11])) - earned.get(buyer, 0)) * share; royal += paid
            if last != units[buyer] or abs(want - paid) > max(1, 1e-4 * want): bad.append((os.path.basename(g), buyer, int(v[1]), round(want), round(paid)))
print('%d links checked (%d on products older than the mod), %d wrong, $%.1fB paid in total' % (n, old, len(bad), total / 1e9))
if gone: print('%d more links ($%.1fB) could not be checked: the game has dropped the computer from its records' % (gone, gone_paid / 1e9))
for b in bad[:8]: print(b)
print('of which shares of sales $%.1fB; %d links that were free for a while not checked' % (royal / 1e9, mixed))
