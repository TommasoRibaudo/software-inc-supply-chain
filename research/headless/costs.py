"""Is the cost view right? python costs.py OUT [OUT ...]
Works out from units, prices and hardware what the products of the player's group cost, and compares with what the mod counted."""
import glob, json, os, sys
for folder in sys.argv[1:]:
    n = b = 0; links = 0; months = 0; bad = []
    for f in glob.glob(os.path.join(folder, '*_on.json')):
        d = json.load(open(f, encoding='utf8')); P = {p['id']: p for p in d['products']}
        me = next(c['id'] for c in d['companies'] if c['player']); group = {me} | {c['id'] for c in d['companies'] if c.get('owner') == me}
        by = {}
        orders = {(int(v[1]), int(v[2])): float(v[6]) - float(v[5]) for v in (l.split('|') for l in (d.get('orders') or '').split('\n')[1:]) if v[0] == 'D'}
        for l in d['ledger'].split('\n')[1:]:
            v = l.split('|'); by.setdefault(int(v[0]), []).append((int(v[1]), float(v[3]), int(v[4]), float(v[5]), float(v[8]), float(v[9]), float(v[10]), float(v[12]))); links += 1
        for i, L in by.items():
            for part, price, last, paid, free, base, share, spent in L:
                if share > 0 or part not in P or price <= 0: continue
                std = base or price; gone = P[part]['dev'] is None or next((c['bankrupt'] for c in d['companies'] if c['id'] == P[part]['dev']), True)
                lo, hi = sorted((std, .6 * base or price)); seen = paid / price; before = max(0, last - seen - free)
                used = orders.get((i, part))     # supplied in batches: delivered parts at the agreed price, the other computers at the standard price
                n += 1; low = paid + before * std + free * lo; high = paid + before * std + free * hi     # free units: making cost, or the standard price once the maker is gone
                if used is not None and P[part]["dev"] != me: continue     # the player sold the part since, so its owners cannot be told apart afterwards
                if used is not None: low = high = used * price + (last - used) * std
                if not low * (1 - 1e-4) - 2 <= spent <= high * (1 + 1e-4) + 2: bad.append((os.path.basename(f), i, part, round(low), round(high), round(spent)))
        # Since SC2 the total also holds the commission of publishers, stores and royalties, in a field of its own. T: lists what the player was warned about, P: what publishers took and paid, M: what tools took each month
        costs = {int(v[0]): float(v[1]) - (float(v[3]) if len(v) > 3 else 0) for v in (x.split(':') for x in (d['costs'] or 'SC1').split('|')[1:]) if v[0] not in 'TPM'}
        for i, total in costs.items():
            if i not in P: continue
            p = P[i]; L = by.get(i, []); rest = max(0, p['hardware'] - sum(l[5] or l[1] for l in L)) if p['hardware'] else 0
            want = sum(l[7] for l in L) + rest * p['units'] + p['toolPaid']; b += 1
            if want < total * (1 - 1e-4) - 1: bad.append((os.path.basename(f), i, 'total', round(want), round(total)))
            months += abs(want - total) <= 1 + 1e-4 * total
    print('%s: %d links, %d with a unit price checked; %d products of the group, %d equal to the last month-end; %d wrong' % (os.path.basename(folder), links, n, b, months, len(bad)))
    for x in bad[:8]: print(' ', x)
