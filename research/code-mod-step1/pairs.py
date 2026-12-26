# same starting world, ten years with and without the mod; operating systems released in those ten years
import json,os,statistics as st
L=lambda f:json.load(open(f,encoding='utf8'));T=[]
print('world   quality off  on   diff | OS income $B off  on  diff% | all income off on diff% | n off on')
for x in 'ABCDEF':
    if not(os.path.exists('p%soff.json'%x) and os.path.exists('p%son.json'%x)): continue
    s=L('off%s00.json'%x.lower());U={q['id']:q['income'] for q in s['products']};r=[]
    for m in('off','on'):
        d=L('p%s%s.json'%(x,m));o=[q for q in d['products'] if q['type']=='Operating System'];n=[q for q in o if q['id'] not in U]
        inc=lambda Q:sum(max(0,q['income']-U.get(q['id'],0)) for q in Q)/1e9
        r.append((st.mean(q['quality'] for q in n),inc(o),inc(d['products']),len(n)))
    a,b=r;t=(b[0]-a[0],100*(b[1]/a[1]-1),100*(b[2]/a[2]-1));T.append(t)
    print('  %s       %.3f %.3f %+.3f |  %5.1f %5.1f %+5.0f%%      | %5.1f %5.1f %+4.0f%%  | %d %d'%(x,a[0],b[0],t[0],a[1],b[1],t[1],a[2],b[2],t[2],a[3],b[3]))
if len(T)>1:
    for i,n in enumerate(('quality','OS income %','all income %')):
        v=[t[i] for t in T];print('%-13s mean %+.3f  standard error %.3f  lower with the mod in %d of %d'%(n,st.mean(v),st.stdev(v)/len(v)**.5,sum(z<0 for z in v),len(v)))
