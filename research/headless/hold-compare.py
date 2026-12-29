"""What the control cells of hold-cells.py say. Each exclusive match is compared with the same world and seed where the app runs everywhere.
  python hold-compare.py OUT"""
import os, re, sys, math, collections
D = collections.defaultdict(dict)
for n in sorted(os.listdir(sys.argv[1])):
    f = os.path.join(sys.argv[1], n, 'log.txt')
    if not os.path.exists(f): continue
    # Matches are played by seed, then by world, so the order gives the pair
    for i, x in enumerate(re.findall(r'part exclusive end \S+(?: \S+)? system ([\d.-]+) app ([\d.-]+) all ([\d.-]+) cash ([\d.-]+)', open(f, encoding='utf8').read())): D[n][i] = [float(v) / 1e6 for v in x]


def mean(v):
    m = sum(v) / len(v); return m, 2 * math.sqrt(sum((x - m) ** 2 for x in v) / max(1, len(v) - 1) / len(v))


print('%-44s %3s %20s %16s %14s %14s %6s' % ('exclusive minus everywhere, $M', 'n', 'all income', 'of it system', 'app', 'cash', 'won'))
for n in D:
    if '-only-' not in n: continue
    w = D.get(n.replace('-only-', '-all-'))
    if not w: continue
    k = [i for i in D[n] if i in w]; d = [[D[n][i][j] - w[i][j] for i in k] for j in range(4)]
    print('%-44s %3d %+8.1f +-%5.1f (%3.0f) %+8.1f +-%4.1f %+7.1f +-%4.1f %+7.1f +-%4.1f %3d' % ((n.replace('-only-', ' '), len(k)) + mean(d[2]) + (mean([w[i][2] for i in k])[0],) + mean(d[0]) + mean(d[1]) + mean(d[3]) + (sum(x > 0 for x in d[2]),)))
