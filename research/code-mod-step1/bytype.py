import json,statistics as st,itertools,sys
from collections import defaultdict
L=lambda f:json.load(open(f+'.json',encoding='utf8'))
OFF=['ge00','offa00','offb00','offc00']+[x for x in sys.argv[1:] if x.startswith('off')]
ON=['pay00','payb00','payc00','payd00']+[x for x in sys.argv[1:] if x.startswith('pay')]
b=L('ge90');U={p['id']:p['income'] for p in b['products']}
R={}
for x in OFF+ON:
    t=defaultdict(float);d=L(x);s=sorted(((p['income']-U.get(p['id'],0))/1e9,p['type']) for p in d['products'])[::-1]
    for v,k in s: t[k]+=v
    t['TOTAL']=sum(v for v,_ in s);t['top 10 products']=sum(v for v,_ in s[:10]);t['all other products']=t['TOTAL']-t['top 10 products'];R[x]=t
print('%-20s'%'$B',*['%6s'%x[:6] for x in OFF+ON],'  off   on   p')
def p(a,c):
    z=a+c;n=len(a);o=abs(st.mean(a)-st.mean(c));m=k=0
    for i in itertools.combinations(range(len(z)),n):
        A=[z[j] for j in i];C=[z[j] for j in range(len(z)) if j not in i];m+=1;k+=abs(st.mean(A)-st.mean(C))>=o-1e-9
    return k/m
ks=['TOTAL','top 10 products','all other products']+sorted({k for t in R.values() for k in t if k not in('TOTAL','top 10 products','all other products')},key=lambda k:-sum(t[k] for t in R.values()))[:12]
for k in ks:
    a=[R[x][k] for x in OFF];c=[R[x][k] for x in ON];print('%-20s'%k[:20],*['%6.1f'%v for v in a+c],'%5.1f %5.1f %.2f'%(st.mean(a),st.mean(c),p(a,c)))
