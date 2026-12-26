import json,statistics as st,itertools
from collections import defaultdict
L=lambda f:json.load(open(f+'.json',encoding='utf8'))
OFF=['ge00']+['off%s00'%c for c in 'abcdef'];ON=['pay00']+['pay%s00'%c for c in 'bcdefg']
U={p['id']:p for p in L('ge90')['products']}
PARTS=('Processor','Memory','Storage','Motherboard','Computer Case')
def p(a,c):
    z=a+c;o=abs(st.mean(a)-st.mean(c));n=len(a);S=sum(z)
    h=[abs(sum(z[i] for i in I)/n-(S-sum(z[i] for i in I))/len(c))>=o-1e-9 for I in itertools.combinations(range(len(z)),n)];return sum(h)/len(h)
V={}
for x in OFF+ON:
    d=L(x);v=V[x]={};C={c['id']:c for c in d['companies']}
    inc=lambda q:(q['income']-(U[q['id']]['income'] if q['id'] in U else 0))/1e9
    un=lambda q:(q['units']-(U[q['id']]['units'] if q['id'] in U else 0))/1e6
    os=[q for q in d['products'] if q['type']=='Operating System'];new=[q for q in os if q['id'] not in U]
    v['old OS income']=sum(inc(q) for q in os if q['id'] in U)
    v['new OS income']=sum(map(inc,new));v['new OS count']=len(new);v['new OS units M']=sum(map(un,new))
    v['new OS $/unit']=1e3*sum(map(inc,new))/max(sum(map(un,new)),.001)
    v['mean quality']=st.mean(q['quality'] for q in new);v['mean price']=st.mean(q['price'] for q in new);v['mean release']=st.mean(q['release'] for q in new)
    v['distinct makers']=len({q['dev'] for q in new})
    for c in sorted({q['cat'] for q in L('ge00')['products'] if q['type']=='Operating System'}):
        s=[q for q in new if q['cat']==c];v[c+' income']=sum(map(inc,s));v[c+' count']=len(s)
    pm={q['dev'] for q in d['products'] if q['type'] in PARTS}
    v['OS count by part makers']=sum(q['dev'] in pm for q in new);v['OS income by part makers']=sum(inc(q) for q in new if q['dev'] in pm)
    v['OS income by others']=v['new OS income']-v['OS income by part makers']
    nonos=[q for q in d['products'] if q['type']!='Operating System' and q['type'] not in PARTS]
    v['non-OS non-part income']=sum(map(inc,nonos))
for k in V['ge00']:
    a=[V[x][k] for x in OFF];c=[V[x][k] for x in ON];print('%-26s'%k,*['%6.1f'%i if abs(i)<9999 else '%6.0f'%i for i in a],'|',*['%6.1f'%i for i in c],'| %.2f %.2f p%.2f'%(st.mean(a),st.mean(c),p(a,c)))
