"""Prova che gli arredi di arredi.json e arredi_estetica.json non tolgano spazio a scenario ed evacuazione. Uso: python verifica_arredi.py <cartella Scenari>
1) aggiunge gli ingombri a punti.json in una copia temporanea e rilancia percorsi_varianti.py (tutte le varianti restano superabili);
2) controlla lo spazio libero davanti a uscite, porte, estintori, pulsanti, naspi, quadri, posti del collega, pericoli del giro e punti d'incendio;
3) controlla i passaggi segnati a terra e, sul soppalco, che si arrivi dappertutto. Vale per la pianta, non per la scena Unity."""
import contextlib,io,json,os,shutil,subprocess,sys,tempfile
import numpy as np
from scipy.ndimage import label,distance_transform_edt
qui=os.path.dirname(os.path.abspath(__file__));dati=os.path.abspath(sys.argv[1]);errori=[]
P={k:v for k,v in json.load(open(qui+'/punti.json',encoding='utf-8')).items() if k[0]!='_'}
A={k:v for k,v in json.load(open(qui+'/arredi.json',encoding='utf-8')).items() if k[0]!='_'}
ALTRI={k:v for k,v in json.load(open(qui+'/arredi_estetica.json',encoding='utf-8')).items() if k[0]!='_'};errori+=[f'{k} e\' in tutti e due gli elenchi' for k in set(A)&set(ALTRI)];A.update(ALTRI)
B={k:v['blocco'] for k,v in A.items() if 'blocco' in v}
terra={k for k in B if A[k]['piano']==0};sopra=set(B)-terra
def dist(b,p): return float(np.hypot(max(b[0]-p[0],0,p[0]-b[0]-b[2]),max(b[1]-p[1],0,p[1]-b[1]-b[3])))
def muro(b,p): return min(p[1],b[1])<7 and (p[0]>17.56)!=(b[0]+b[2]/2>17.56)   # parete fra imballaggi e ricarica
def tocca(a,b): return min(a[0]+a[2],b[0]+b[2])-max(a[0],b[0])>.01 and min(a[1]+a[3],b[1]+b[3])-max(a[1],b[1])>.01
# 1) varianti: i paracolonna sporgono 3 cm dal pilastro, che e' gia' un ostacolo
with tempfile.TemporaryDirectory() as t:
    os.makedirs(t+'/scenari');shutil.copytree(qui+'/../magazzino',t+'/magazzino');shutil.copy(qui+'/percorsi_varianti.py',t+'/scenari')
    f=dict(P);f.update({'arredo_'+k:{'x':0,'d':0,'tipo':'arredo','blocco':B[k]} for k in terra if A[k]['modello']!='Paracolonna' and min(B[k][2:])>.05})
    json.dump(f,open(t+'/scenari/punti.json','w'))
    r=subprocess.run([sys.executable,t+'/scenari/percorsi_varianti.py',dati],capture_output=True,text=True)
    print((r.stdout.strip().split('\n') or [''])[-1])
    if r.returncode: errori.append('percorsi_varianti: '+r.stderr.strip().split('\n')[-1])
# 2) spazio davanti a cio' che serve
USCITE={'U1':(0,13.9),'U2':(34.8,13.9),'U3':(3.85,34.8),'U4':(31.35,34.8),'U5':(10.8,0),'U6':(27.8,0),'U7':(18.85,0),'PT1':(10.8,9),'servizi':(2,9),'PT2':(23.75,7),'portone':(23.75,34.8)}
libero=[(k,p,1.1) for k,p in USCITE.items()]+[(k,p,.9) for k,p in {'N1':(.3,15.6),'N2':(34.5,27.6),'AL1':(8.7,9.3),'AL2':(3.45,9.3),'AL3':(34.2,12.2),'AL4':(28.6,34.5),'AL7':(17.8,3),'comando PT2':(26.15,7.3),'QG a muro':(.3,7.6),'QR':(20.2,7.4)}.items()]
libero+=[(k,p,1.0) for k,p in {'giro RF1':(8.6,32.9),'giro RF2':(32,14.6),'giro RF3':(9.9,1.5),'giro RF4':(28,32.9),'lavaocchi':(28.3,5),'montacarichi':(33,5.5)}.items()]
for k,v in P.items():
    if v['tipo']!='scaffale': libero.append((k,(v['x'],v['d']),{'estintori':.9,'collega':.7,'quadro':1.0,'comando':1.0}.get(v['tipo'],1.5)))
piano1=[(k,p,.8) for k,p in {'AL5':(3.1,1.2),'AL6':(34.3,1),'AL6 leggio':(33.3,1),'PE6':(7.9,6.9),'PE7':(28.1,9.3),'porta ufficio':(10.8,6),'montacarichi':(33,5.5),'SC1':(5.05,1.6),'SC2':(31.25,1.6)}.items()]+[('sedia PC1',(8.7,3.4),.7),('sedia PC2',(13.9,3.4),.7)]
for chi,punti in ((terra,libero),(sopra,piano1)):
    for n,p,m in punti:
        for k in chi:
            if min(B[k][2:])>.05 and A[k]['modello']!='Paracolonna' and not (chi is terra and muro(B[k],p)) and dist(B[k],p)<m: errori.append(f"{k} ({A[k]['modello']}) a {dist(B[k],p):.2f} m da {n}, servono {m}")
# 3) passaggi segnati e arredi fra loro
PASSAGGI=[(0,13,34.8,1.8),(3,10.2,1.7,24.6),(30.5,10.2,1.7,24.6),(10,9,1.6,4),(3,31.4,13.4,1.6),(15.85,13,1.55,20),(21.5,7,4.5,27.8)]
for k in terra:
    for q in PASSAGGI:
        if tocca(B[k],q) and A[k]['modello']!='Paracolonna': errori.append(f'{k} sul passaggio {q}')
# 4) fuori: percorsi verdi, piazzola di manovra, punto di raccolta e corsia dei soccorsi (misure di ESTERNO.md)
FUORI=[(-4,-4,42.8,2),(-4,-2,2,38.8),(36.8,-2,2,38.8),(-4,36.8,9,2),(30.3,36.8,8.5,2),(-8,-7,6,3),(-2,13,1.94,1.8),(34.86,13,1.94,1.8),(3,34.82,1.7,1.98),(30.5,34.82,1.7,1.98),(10,-2,1.6,2),(18.05,-2,1.6,2),(27,-2,1.6,2),(19,34.9,10,8.1),(-11,-9,6,6),(-12,-10,54.8,5)]
for k in terra:
    for q in FUORI:
        if tocca(B[k],q): errori.append(f'{k} sul passaggio esterno {q}')
L=sorted(B)
for i,k in enumerate(L):
    for j in L[i+1:]:
        if A[k]['piano']==A[j]['piano'] and tocca(B[k],B[j]) and {k,j}!={'AV1','PA1'}: errori.append(f'{k} e {j} si toccano')
g={};src=open(qui+'/../magazzino/rev07/verifica_rev07.py',encoding='utf-8').read().split('def span(')[0]
with tempfile.TemporaryDirectory() as t,contextlib.redirect_stdout(io.StringIO()):
    casa=os.getcwd();os.chdir(t)
    try: exec(compile(src,'rev07','exec'),g)
    finally: os.chdir(casa)
S=20;yy,xx=np.mgrid[0:int(12.4*S),0:int(34.8*S)];cx,cy=(xx+.5)/S,(yy+.5)/S;ok=np.ones(cx.shape,bool);ok[[0,-1]]=0;ok[:,[0,-1]]=0
for a in g['allobs'][1]: ok&=~((cx>=a[0])&(cx<=a[2])&(cy>=a[1])&(cy<=a[3]))
ok&=~((cx>17.4)&(cx<29.7)&(cy<8.1))
for k in sopra:
    b=B[k]
    if min(b[2:])>.05 and A[k]['y']<4.5: ok&=~((cx>=b[0])&(cx<=b[0]+b[2])&(cy>=b[1])&(cy<=b[1]+b[3]))
z,_=label(distance_transform_edt(ok)/S>.35)
def zona(p):
    d=np.hypot(cx-p[0],cy-p[1]);d[z==0]=9e9;return z.flat[d.argmin()] if d.min()<1.1 else 0
c=zona((5.05,1.5))
for n,p,_ in piano1:
    if not c or zona(p)!=c: errori.append(f'soppalco: {n} non si raggiunge')
for e in errori: print('ERRORE',e)
print('%d arredi, %d a terra, %d sul soppalco: %s'%(len(A),len(terra),len(sopra),'%d errori'%len(errori) if errori else 'OK'));sys.exit(bool(errori))
