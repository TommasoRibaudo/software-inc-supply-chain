"""Is every delivered batch paid exactly?  python orders.py OUT
For matches played with run.py --own Processor:best:1 --set Orders=1 (accept everything and make it at factory cost) or Orders=2 (accept, make nothing).
Paid should be delivered x agreed price. Delivered parts that are not in a sold computer yet can never be more than what was delivered."""
import glob, json, os, sys
deals = open_ = resold = 0; bad = []; paid = units = sold = 0
for g in sorted(glob.glob(os.path.join(sys.argv[1], '*_on.json'))):
    d = json.load(open(g, encoding='utf8')); P = {p['id']: p for p in d['products']}
    L = {(int(v[0]), int(v[1])): v for v in (l.split('|') for l in (d['ledger'] or '').split('\n')[1:])}
    for v in (l.split('|') for l in (d.get('orders') or '').split('\n')[1:]):
        if v[0] == 'O': open_ += 1; continue
        if v[0] != 'D': continue                            # finished orders, offers, reasons and goals
        k = int(v[1]), int(v[2]); price, stock, got, early = float(v[3]), float(v[5]), float(v[6]), float(v[7])
        deals += 1; units += got; booked = early + (float(L[k][5]) if k in L else 0); paid += booked
        if k in L and k[0] in P: sold += P[k[0]]['units']
        want = got * price
        # A product the player sold afterwards is paid per computer again, once the delivered parts are used up
        me = next(c['id'] for c in d['companies'] if c['player']); more = 0
        if k[1] in P and P[k[1]]['dev'] != me and k in L: more = max(0, int(L[k][4]) - (got - stock) - float(L[k][8])) * price; resold += 1
        if not want - max(1, 1e-4 * want) <= booked <= want + more + max(1, 1e-4 * want) or stock < 0 or stock > got: bad.append((os.path.basename(g), k, round(want), round(booked), stock, got))
print('%d computers supplied by order, %d orders open, %d wrong, %.0f parts delivered for %.0f computers sold, $%.1fM paid' % (deals, open_, len(bad), units, sold, paid / 1e6))
print('%d of them for a product the player has sold since' % resold)
for b in bad[:8]: print(b)
