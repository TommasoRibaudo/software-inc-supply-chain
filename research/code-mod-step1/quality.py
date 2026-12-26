import json,statistics as st
exec(open('osgap.py').read().split('V={}')[0])
D={x:L(x) for x in OFF+ON};types=sorted({q['type'] for q in D['ge00']['products']})
print('range of match averages: off | on')
for t in ['ALL','ALL but OS']+types:
    r={}
    for x in D:
        s=[q for q in D[x]['products'] if q['id'] not in U and (t=='ALL' or (t=='ALL but OS' and q['type']!='Operating System') or q['type']==t)]
        r[x]=(st.mean(q['quality'] for q in s) if s else None,len(s))
    a=[r[x][0] for x in OFF if r[x][0] is not None];c=[r[x][0] for x in ON if r[x][0] is not None]
    if len(a)<5 or len(c)<5: continue
    P=p(a,c)
    if P<.06 or t.startswith('ALL') or t in PARTS+('Desktop Computer','Portable Computer','Game'): print('%-26s off %.3f (%.2f-%.2f) on %.3f (%.2f-%.2f) p%.3f n~%d'%(t,st.mean(a),min(a),max(a),st.mean(c),min(c),max(c),P,r['ge00'][1]))
print('\nOS quality list by release year')
for x in ('ge00','offc00','offe00','payb00','payc00','payf00'):
    print(x,' '.join('%.0f:%.2f%s'%(q['release'],q['quality'],q['cat'][0]) for q in sorted((q for q in D[x]['products'] if q['type']=='Operating System' and q['id'] not in U),key=lambda q:q['release'])))
print('\nold products, quality now vs 1990')
for x in D:
    o=[q for q in D[x]['products'] if q['id'] in U];print(x,len(o),'%.4f'%st.mean(q['quality'] for q in o),'changed',sum(abs(q['quality']-U[q['id']]['quality'])>.01 for q in o))
