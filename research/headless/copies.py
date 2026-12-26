"""Do rich companies copy what earns a lot, and what does that do? Compares sets of matches played with --set Copy=0 or 1.
  python copies.py NAME=FOLDER [NAME=FOLDER ...]     every FOLDER holds the .json files and, next to it, FOLDER.txt with what run.py printed
"""
import glob, json, os, re, statistics as st, sys
from collections import Counter

PARTS = ['Processor', 'Storage', 'Memory', 'Motherboard', 'Computer Case', 'Database Software', '2D Editor', 'Audio Tool']


def profit(d):
    """What the player keeps from delivered batches, in millions"""
    made = {p['id']: p['hardware'] for p in d['products']}; x = 0
    for v in (l.split('|') for l in (d['orders'] or '').split('\n')[1:]):
        if v[0] == 'D' and int(v[2]) in made: x += float(v[6]) * (float(v[3]) - made[int(v[2])]) / 1e6
    return x


for name, folder in (x.split('=', 1) for x in sys.argv[1:]):
    files = [json.load(open(f, encoding='utf8')) for f in glob.glob(os.path.join(folder, '*_on.json'))]
    if not files: print(name, 'no matches'); continue
    n = len(files); text = open(folder.rstrip('/') + '.txt', encoding='utf8').read() if os.path.exists(folder.rstrip('/') + '.txt') else ''
    copies = re.findall(r'copy (\D+) by (\d+) of (\d+) out in (\d+)', text)
    p = [profit(d) for d in files]; err = st.stdev(p) / n ** .5 if n > 1 else 0
    print('\n%s: %d matches, player keeps $%.0fM +- %.0f' % (name, n, st.mean(p), err))
    print('  copies per match %.1f: %s' % (len(copies) / n, ', '.join('%s %.1f' % (t, c / n) for t, c in Counter(c[0] for c in copies).most_common())))
    print('  out in: ' + ', '.join('%s %.1f' % (y, c / n) for y, c in sorted(Counter(c[3] for c in copies).items())))
    end = max(q['release'] for d in files for q in d['products'])
    for t in PARTS:
        row = []
        for y in (end - 8, end - 6, end - 4, end - 2, end):
            on = [[q['dev'] for q in d['products'] if q['type'] == t and y - 5 < q['release'] <= y] for d in files]
            row.append('%.1f/%.1f' % (st.mean(len(o) for o in on), st.mean(len(set(o)) for o in on)))
        print('  %-18s on sale/makers, every two years: %s' % (t, '  '.join(row)))
    late = [Counter(q['type'] for q in d['products'] if q['release'] > end - 5) for d in files]
    types = set().union(*late); rich = [max(c.get('money', 0) for c in d['companies'] if not c['player']) / 1e6 for d in files]
    print('  released in the last five years %.0f, types nobody makes in half of the matches: %s' % (st.mean(sum(c.values()) for c in late),
        ', '.join(sorted(t for t in types if sum(c[t] == 0 for c in late) * 2 >= n)) or 'none'))
    print('  richest company $%.0fM, bankrupt %.1f' % (st.median(rich), st.mean(sum(bool(c.get('bankrupt')) for c in d['companies']) for d in files)))
