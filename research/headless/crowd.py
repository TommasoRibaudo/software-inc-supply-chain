"""How companies price by number of other makers, and what each price would earn there compared with Normal (1.00).
python crowd.py LOG.txt [LOG.txt ...]    the printed output of run.py; every file is one group"""
import re, sys
for p in sys.argv[1:]:
    T = [[0.0] * 9 for _ in range(5)]
    for m in re.findall(r'prices by crowd ([0-9. /-]+)', open(p, encoding='utf8', errors='replace').read()):
        for i, part in enumerate(m.split('/')):
            for k, x in enumerate(part.split()[:9]): T[i][k] += float(x)
    print(p.replace('\\', '/').split('/')[-1])
    print('  %-14s %6s | %-31s | earns, against Normal' % ('other makers', 'times', 'chosen: cheap normal dear extort'))
    for n, t in zip(('none', '1', '2', '3 to 4', '5 or more'), T):
        if t[8]: print('  %-14s %6d | %12.0f%% %5.0f%% %4.0f%% %5.0f%% | %5.2f %5.2f %5.2f %5.2f' % (n, t[8], *(100 * x / t[8] for x in t[:4]), *(x / t[8] for x in t[4:8])))
