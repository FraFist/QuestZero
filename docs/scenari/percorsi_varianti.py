"""Prova sulla pianta Rev07 che ogni variante si possa superare. Uso: python percorsi_varianti.py <cartella Scenari> [mappa.png]
Servono numpy e scipy; matplotlib solo per la mappa. Controlla distanze e passaggi in pianta, non la scena Unity."""
import contextlib,io,json,os,re,sys,tempfile
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import dijkstra
from scipy.ndimage import distance_transform_edt
qui=os.path.dirname(os.path.abspath(__file__));dati=os.path.abspath(sys.argv[1])
P={k:v for k,v in json.load(open(qui+'/punti.json',encoding='utf-8')).items() if k[0]!='_'}
r=json.load(open(dati+'/incendio-magazzino.regia.json',encoding='utf-8'))
# Riusa la geometria della tavola: tutto lo script fino alle sue prove.
src=open(qui+'/../magazzino/rev07/verifica_rev07.py',encoding='utf-8').read().split('def span(')[0]
g={}
with tempfile.TemporaryDirectory() as t,contextlib.redirect_stdout(io.StringIO()):
    casa=os.getcwd();os.chdir(t)
    try: exec(compile(src,'rev07','exec'),g)
    finally: os.chdir(casa)
muri=list(g['allobs'][0])+[(x,y,x+w,y+h) for x,y,w,h in (v['blocco'] for v in P.values() if 'blocco' in v)]
for k,v in P.items():
    if 'blocco' in v:
        x,y,w,h=v['blocco']
        for a in g['allobs'][0]: assert min(x+w,a[2])<=max(x,a[0])+1e-6 or min(y+h,a[3])<=max(y,a[1])+1e-6,(k,'si sovrappone a',a)
S=10;OX,OY=12,11;NY,NX=48*S,56*S   # celle da 10 cm
YY,XX=np.mgrid[0:NY,0:NX];CX=(XX+.5)/S-OX;CY=(YY+.5)/S-OY
def m(x,y,w,h): return (CX>=x)&(CX<x+w)&(CY>=y)&(CY<y+h)
libero=m(0,0,34.8,34.8)
for p in g['paths']+[(-11,-9,6,6)]: libero|=m(*p)
pieno=np.zeros_like(libero)
for a in muri: pieno|=m(a[0]-1e-6,a[1]-1e-6,a[2]-a[0]+2e-6,a[3]-a[1]+2e-6)
for x,y,w,h in g['doors']: pieno|=m(x,y,max(w,.1),max(h,.1))
libero&=~pieno
base=distance_transform_edt(libero)/S>.35
usc={'U%d'%(i+1):(x+w/2,y+h/2) for i,(x,y,w,h) in enumerate(g['exits'])}
porte={'PT1':(10.8,9),'PT2':(23.75,7)}
PE={k:(v['x'],v['d']) for k,v in P.items() if v['tipo']=='estintori'};N={'N1':(1.1,15.6),'N2':(33.6,27.6)}
AL={'AL1':(8.7,9.8),'AL2':(3.45,11.9),'AL3':(33.6,12.3),'AL4':(28.6,33.6),'AL7':(18.5,3)}
QZ={k:(P[k]['x'],P[k]['d']) for k in P if P[k]['tipo'] in('quadro','comando')}
def fuoco(k):
    v=P[k];rx,ry=v.get('raggio',[0,0])
    return np.hypot(np.maximum(abs(CX-v['x'])-rx,0),np.maximum(abs(CY-v['d'])-ry,0))
def mappa(no):
    ok=base&~no;ids=-np.ones(ok.shape,int);ids[ok]=np.arange(ok.sum());I=[];J=[];W=[]
    for dy,dx,c in((0,1,1),(1,0,1),(1,1,2**.5),(1,-1,2**.5)):
        a=ids[:NY-dy,max(0,-dx):NX-max(0,dx)];b=ids[dy:,max(0,dx):NX-max(0,-dx)];q=(a>=0)&(b>=0);I.append(a[q]);J.append(b[q]);W.append(np.full(q.sum(),c/S))
    n=ok.sum();G=coo_matrix((np.concatenate(W),(np.concatenate(I),np.concatenate(J))),(n,n)).tocsr();return ids,G
def cella(M,p,oltre=1.3):
    ids,_=M;d=np.hypot(CX-p[0],CY-p[1]);d[ids<0]=9e9;k=np.argmin(d);assert d.flat[k]<=oltre,('punto irraggiungibile',p,d.flat[k]);return ids.flat[k]
def da(M,p): return dijkstra(M[1],directed=False,indices=cella(M,p))
def vista(a,b,k,salta=0,vicino=1.6):
    n=int(np.hypot(a[0]-b[0],a[1]-b[1])*20);bl=P[k].get('blocco')
    for t in np.linspace(0,1,n+2)[1:-1]:
        x,y=a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t
        if salta and np.hypot(x-a[0],y-a[1])<salta: continue
        if np.hypot(x-b[0],y-b[1])<vicino: break
        if pieno[int((y+OY)*S),int((x+OX)*S)]: return False
    return True
MIGLIORE={'ciabatta-imballaggi':['polvere'],'cartone-uscita':['polvere','schiuma'],'solvente-versato':['schiuma'],'quadro-elettrico':['co2']}
ADATTI={**MIGLIORE,'solvente-versato':['schiuma','polvere'],'quadro-elettrico':['co2','polvere']}
righe=[];stampa=[]
# Acqua e schiuma lontane dalla corrente: 6 m di getto più mezzo cumulo. Per le taniche vale se non c'è un muro in mezzo.
for k,v in P.items():
    if v['tipo'] not in('cumulo','taniche') or v.get('innesco')==False: continue
    mezzo={'RF1':2.25,'RF2':1.05}.get(k,v.get('blocco',[0,0,2.8])[2]/2)
    for e,w in P.items():
        if w['tipo'] not in('ciabatta','quadro','comando'): continue
        d=float(np.hypot(v['x']-w['x'],v['d']-w['d']))
        if d<6+mezzo and (v['tipo']=='cumulo' or vista((v['x'],v['d']),(w['x'],w['d']),e,2.2,.1 if w['tipo']=='quadro' else 1.6)): stampa.append((k,(f'corrente troppo vicina: {e} a {d:.1f} m, minimo {6+mezzo:.1f}',)))
aperta=mappa(np.zeros_like(base))
for k,q in PE.items():
    d,n=min((float(fuoco(f)[int((q[1]+OY)*S),int((q[0]+OX)*S)]),f) for f,w in P.items() if w['tipo'] in('ciabatta','cumulo','taniche','quadro') and w.get('innesco')!=False)
    if d<2.9: stampa.append((k,('postazione troppo vicina a un innesco',n,round(d,1))))
dentro=(aperta[0]>=0)&m(0,0,34.8,34.8);lontano=np.min([da(aperta,q) for q in PE.values()],0)[aperta[0][dentro]];lontano=lontano[np.isfinite(lontano)].max()
if lontano>16: stampa.append(('estintori',('punto troppo lontano da una postazione',round(float(lontano),1))))
for sid,s in r['situazioni'].items():
    for v in s['varianti']:
        p=v['punti'];k=p['innesco'];nome=sid+'/'+v['id'];F=fuoco(k);f=(P[k]['x'],P[k]['d'])
        try:
            grande=mappa(F<(2.0 if sid=='scaffalatura-estesa' else 3.0))
            c=(P[p['collega']]['x'],P[p['collega']]['d']);dc=da(grande,c)
            assert F.flat[np.flatnonzero(grande[0].ravel()==cella(grande,c))[0]]>=3.4,'collega troppo vicino al fuoco'
            pr=da(grande,(-8,-6));buone=[]
            for u,q in usc.items():
                if u==p.get('uscitaInvasa'): continue
                try: d=dc[cella(grande,q)]
                except AssertionError: continue
                if np.isfinite(d) and np.isfinite(pr[cella(grande,q)]): buone.append((round(float(d),1),u))
            assert buone,'nessuna uscita libera per il collega'
            if 'porta' in p:
                q=porte[p['porta']];df=np.hypot(max(abs(q[0]-f[0])-P[k].get('raggio',[0,0])[0],0),max(abs(q[1]-f[1])-P[k].get('raggio',[0,0])[1],0))
                assert df>=4.5,('porta vicina al fuoco',df);assert np.isfinite(dc[cella(grande,q)]),'porta irraggiungibile'
            tot=0
            if sid!='scaffalatura-estesa':
                piccolo=mappa(F<1.5);ids=piccolo[0]
                lim=(1.5,2) if sid=='quadro-elettrico' else (3,6)
                Z=(ids>=0)&(F>=lim[0])&(F<=lim[1]);cand=[(CX[i],CY[i],ids[i]) for i in zip(*np.nonzero(Z))][::7]
                cand=[z for z in cand if vista(z[:2],f,k)];assert cand,'nessun posto da cui spegnere'
                fuga=set()
                for u,q in usc.items():
                    if u!=p.get('uscitaInvasa'): fuga|=set(np.flatnonzero(np.isfinite(da(mappa(F<lim[0]-.05),q)))) and {u}
                assert fuga
                # Serve un posto da cui spruzzare senza fiamme sul percorso verso l'uscita libera piu' vicina.
                lib=[q for u,q in usc.items() if u!=p.get('uscitaInvasa')]
                A=np.min([da(aperta,q) for q in lib],0);B=np.min([da(piccolo,q) for q in lib],0)
                sicuri=sum(B[z[2]]<=A[aperta[0][int((z[1]+OY)*S),int((z[0]+OX)*S)]]+.3 for z in cand)
                assert sicuri>=max(3,.15*len(cand)),('quasi nessun posto con la via di fuga libera',sicuri,len(cand))
                cella_ok=np.array([z[2] for z in cand])
                dist=lambda q:da(piccolo,q)[cella_ok].min()
                pe=p['estintori'];assert pe!=p['estintoreCoperto'],'estintore indicato coperto'
                vicini=sorted((dist(q),n) for n,q in PE.items() if n!=p['estintoreCoperto'] and F[int((q[1]+OY)*S),int((q[0]+OX)*S)]>=2.9)
                # 'estintori' e' la postazione piu' vicina con il mezzo migliore; quella piu' vicina in assoluto deve averne almeno uno adatto.
                te,vic=min((d,n) for d,n in vicini if set(r['postazioni'][n])&set(MIGLIORE[sid]));assert vic==pe,('estintore con il mezzo migliore piu vicino',vic,te)
                assert te<=15,('mezzo migliore lontano',te);assert set(r['postazioni'][vicini[0][1]])&set(ADATTI[sid]),('nessun mezzo adatto in',vicini[0])
                assert np.isfinite(da(grande,PE[pe])[cella(grande,c)]),'il fuoco cresciuto chiude la strada verso gli estintori'
                if 'naspo' in p:
                    h=dist(N[p['naspo']]);assert h<=25,('naspo corto',h);tot=max(tot,h)
                al=min((da(piccolo,q)[cella_ok].min(),n) for n,q in AL.items());passi=al[0]
                if 'tensione' in v['stati']:
                    b='QG' if sid=='quadro-elettrico' else p['quadro'];q=min(['QG',b],key=lambda z:da(piccolo,AL[al[1]])[cella(piccolo,QZ[z])])
                    assert QZ[q]!=f;passi+=da(piccolo,AL[al[1]])[cella(piccolo,QZ[q])]+da(piccolo,QZ[q])[cella(piccolo,PE[pe])]+te
                else: passi+=da(piccolo,AL[al[1]])[cella(piccolo,PE[pe])]+te
                assert passi<=120,('troppa strada prima di spegnere',passi)
                tot=passi
            righe.append(f"{nome:42} collega->uscita {min(buone)}  uscite {len(buone)}  strada {tot:5.0f} m  naspo {p.get('naspo','-')}")
        except AssertionError as e: stampa.append((nome,e.args))
print('\n'.join(righe));print('OK' if not stampa else 'ERRORI',len(righe),'varianti superabili in pianta, estintore sempre entro',round(float(lontano),1),'m');[print(' NO',*x) for x in stampa]
if len(sys.argv)>2:
    import matplotlib;matplotlib.use('Agg');import matplotlib.pyplot as pl
    fig,ax=pl.subplots(figsize=(11,11.6));ax.imshow(np.where(pieno&m(-.2,-.2,35.2,35.2),1,0),cmap='Greys',vmax=2.2,extent=(-OX,NX/S-OX,NY/S-OY,-OY))
    col={'ciabatta':'#D9480F','cumulo':'#8A5A00','scaffale':'#A61E4D','taniche':'#1864AB','quadro':'#5F3DC4'};nomi={'ciabatta':'Ciabatta','cumulo':'Cartone e rifiuti','scaffale':'Scaffale','taniche':'Taniche di solvente','quadro':'Quadro elettrico'}
    for t,c in col.items():
        q=[v for k,v in P.items() if v['tipo']==t and v.get('innesco')!=False];ax.scatter([v['x'] for v in q],[v['d'] for v in q],s=230,c=c,label=f"{nomi[t]}: {len(q)} punti",zorder=3,edgecolor='white')
    for k,v in P.items():
        if v['tipo'] in col and v.get('innesco')!=False: ax.annotate(k,(v['x'],v['d']),(0,13),textcoords='offset points',ha='center',weight='bold',fontsize=10,zorder=4,bbox=dict(fc='white',ec='none',pad=.6,alpha=.8))
    q=[v for v in P.values() if v['tipo']=='collega'];ax.scatter([v['x'] for v in q],[v['d'] for v in q],s=110,marker='^',c='#2B8A3E',label=f'Collega: {len(q)} partenze',zorder=3)
    for u,(x,y) in usc.items(): ax.text(x,y,u,color='white',weight='bold',ha='center',va='center',fontsize=9,bbox=dict(fc='#12694F',ec='none',pad=2),zorder=5)
    ax.set_xlim(-1.5,36.3);ax.set_ylim(36.2,-1.5);ax.axis('off');ax.legend(loc='upper center',bbox_to_anchor=(.5,-.005),ncol=3,frameon=False,fontsize=11);ax.set_title("Dove può scoppiare l'incendio",fontsize=17,weight='bold',loc='left')
    fig.savefig(sys.argv[2],dpi=130,bbox_inches='tight',facecolor='white')
if stampa: sys.exit(1)
