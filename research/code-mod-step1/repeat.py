import json,statistics as st
from collections import Counter,defaultdict
exec(open('osgap.py').read().split('V={}')[0])
D={x:L(x) for x in OFF+ON}
key=lambda q:(q['type'],q['cat'],q['dev'],round(q['quality'],3),round(q['release'],1))
S={x:{key(q):q for q in D[x]['products'] if q['id'] not in U} for x in D}
cnt=lambda G:Counter(k for x in G for k in S[x]);co,cn=cnt(OFF),cnt(ON)
print('year  released/match  identical in all 7 off | all 7 on | all 14')
for y in range(1990,2000):
    f=lambda c,n:sum(v==n and y<=k[4]<y+1 for k,v in c.items())
    print(y,'%6.0f'%st.mean(sum(y<=k[4]<y+1 for k in S[x]) for x in D),f(co,7),f(cn,7),f(co+cn,14))
print('\nOS releases to 1994.0: maker name, quality, price, units M, income $B')
for x in ('ge00','offc00','pay00','payc00'):
    N={c['id']:c['name'] for c in D[x]['companies']};print(x)
    for q in sorted((q for q in D[x]['products'] if q['type']=='Operating System' and q['id'] not in U and q['release']<1994.1),key=lambda q:q['release']): print('   %.2f %-8s q%.3f $%.0f %5.1fM $%.2fB %s'%(q['release'],q['cat'],q['quality'],q['price'],q['units']/1e6,q['income']/1e9,N.get(q['dev'])))
print('\nquality of new OS, released before / from 1994')
for G,n in((OFF,'off'),(ON,'on')):
    for lo,hi in((1990,1994),(1994,2001)): print(n,lo,['%.2f'%st.mean(q['quality'] for q in D[x]['products'] if q['type']=='Operating System' and q['id'] not in U and lo<=q['release']<hi) for x in G])
print('\nlonger matches, OS released after 2000')
for f in('ge00','pay00'): pass
import os
sp='C:/Users/User/AppData/Local/Temp/claude/s/999019495344/scratchpad/'
for a,b in(('ge00',sp+'ge20'),('pay00','pay20')):
    old={q['id'] for q in L(a)['products']};s=[q for q in L(b)['products'] if q['type']=='Operating System' and q['id'] not in old];print(b[-5:],len(s),'quality %.3f income %.1fB'%(st.mean(q['quality'] for q in s),sum(q['income'] for q in s)/1e9))
