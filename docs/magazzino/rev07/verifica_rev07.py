import xml.etree.ElementTree as E
from itertools import count
W,H=1160,936
m=E.Element('mxfile',host='app.diagrams.net');d=E.SubElement(m,'diagram',name='QuestZero • Rev. 03a',id='qz03');g=E.SubElement(d,'mxGraphModel',pageWidth=str(W),pageHeight=str(H),page='1',grid='1',gridSize='5');r=E.SubElement(g,'root');E.SubElement(r,'mxCell',id='0');E.SubElement(r,'mxCell',id='1',parent='0')
s=E.Element('svg',xmlns='http://www.w3.org/2000/svg',width=str(W),height=str(H))
ink='#233545';grey='#506678';base='#ffffff';green='#12694F';pale='#D9EFE4';red='#A83336';gold='#87550A';yellow='#FCE9B9';blue='#28577F';purple='#6B4C8A';n=count(2)
def shape(x,y,w,h,f='none',b='none',v='',z=12,bold=0,c=ink,left=False,sw=1):
 a=E.SubElement(r,'mxCell',id=str(next(n)),parent='1',vertex='1',value=v,style=f'rounded=0;fillColor={f};strokeColor={b};strokeWidth={sw};fontFamily=DejaVu Sans;fontSize={z};fontColor={c};fontStyle={bold};align={"left" if left else "center"};verticalAlign=middle;spacing=0;html=0;')
 E.SubElement(a,'mxGeometry',{'as':'geometry',**dict(zip(('x','y','width','height'),map(str,[x,y,w,h])))})
 E.SubElement(s,'rect',x=str(x),y=str(y),width=str(w),height=str(h),fill=f,stroke=b,**{'stroke-width':str(sw)})
 if v:E.SubElement(s,'text',x=str(x if left else x+w/2),y=str(y+h/2+z*.35),fill=c,**{'font-family':'DejaVu Sans','font-size':str(z),'font-weight':'bold' if bold else 'normal','text-anchor':'start' if left else 'middle'}).text=v
def label(x,y,t,z=13,c=ink,b=0,w=450):shape(x,y,w,z+7,v=t,z=z,c=c,bold=b,left=True)
def tag(x,y,t,c=red,w=32):shape(x,y,w,17,base,c,t,10,1,c)
def box(x,y,w,h,t,f='#F2F4F5',c=ink,z=11):shape(x,y,w,h,f,c,t,z,1,c)
def bar(x,y,w,h,c=ink):shape(x,y,w,h,c)
def rack(x,y,w,h,k):
 for i in range(k):
  q=h/k
  shape(x,y+i*q,w,q,'#F3E2C8','#85755D')
  if w>30:bar(x+w/2,y+i*q,1,q,'#85755D')
  bar(x+3,y+i*q+3,w-6,2,'#DDC29B')
 for yy in (y-3,y+h):bar(x-3,yy,w+6,3,'#C89435')

from pathlib import Path
Path("deliverables").mkdir(exist_ok=True)
import numpy as np
from scipy.ndimage import distance_transform_edt,label as components
W,H=1310,960
m.clear();m.set('host','app.diagrams.net')
X=lambda x:82+20*x
Y=lambda y:132+20*y
def rect(x,y,w,h,f,b='none',t='',z=10,c=ink,solid=False):
 shape(X(x),Y(y),20*w,20*h,f,b,t,z,1,c)
 if solid:obs.append((x,y,x+w,y+h))
def block(x,y,w,h,t='',f='#F6E6CB',c=gold):rect(x,y,w,h,f,c,t,10,c,True)
def wall(x,y,w,h):rect(x,y,w,h,ink,solid=True)
def mark(x,y,t,c=blue,w=1.65):rect(x-w/2,y-.4,w,.8,base,c,t,10,c)
def note(y,t,z=14,b=0,c=grey):label(852,y,t,z,c,b,440)
def section(y,t,*lines):
 note(y,t,18,1,ink)
 for i,l in enumerate(lines):note(y+34+i*22,l)
def stair(x,i):
 rect(x,2,1.5,8.2,'#E1EFFA',blue,solid=True)
 for a in [2,6.9]:
  for j in range(12):rect(x,a+j*.3,1.5,.04,blue)
 for a in [x-.05,x+1.5]:rect(a,2,.05,8.2,blue)
 rect(x,5.3,1.5,1.6,base,blue,'SC'+str(i),11,blue)
 rect(x+.25,3,.99,1,base,'none','↓' if up else '↑',16,blue)
 rect(x+.25,7.9,.99,1,base,'none','↓' if up else '↑',16,blue)
 if up:rect(x,10.2,1.5,.09,green)
def page(up):
 global s,g,r,obs
 obs=[]
 d=E.SubElement(m,'diagram',name=['00 • Terra','01 • Soppalco'][up],id='lev'+str(up))
 g=E.SubElement(d,'mxGraphModel',pageWidth=str(W),pageHeight=str(H),page='1',grid='1',gridSize='2');r=E.SubElement(g,'root');E.SubElement(r,'mxCell',id='0');E.SubElement(r,'mxCell',id='1',parent='0')
 s=E.Element('svg',xmlns='http://www.w3.org/2000/svg',width=str(W),height=str(H))
 bar(0,0,W,H,base)
 label(40,18,'QUESTZERO    /    AMBIENTE VR     •     REV. 07     •     '+['00   /   ±0,00 m','01   /   +4,08 m'][up],13,blue,1,755)
 label(40,44,['Piano terra','Soppalco parziale'][up],28,ink,1,690)
 box(852,38,413,37,'STUDIO PER UNITY   /   NON VALIDATO','#FFF4DC',gold,14)
 bar(826,108,1,780,'#D6E0E7')
 for i in [0,34.8]:
  bar(X(i),99,1,24,grey);bar(51,Y(i),22,1,grey)
 bar(82,104,696,1,grey);bar(60,132,1,696,grey)
 shape(377,93,106,22,base,'none','34,80 m',13,1)
 shape(2,464,76,23,base,'none','34,80 m',12,1)
 rect(0,0,34.8,34.8,'#F1F5F7' if up else base,ink)
 for i in range(5):shape(82+i*20,863,20,8,ink if i%2==0 else base,ink)
 label(82,875,'0',11,w=15);label(172,875,'5 m',11,w=32)
 label(259,856,'Quote di scena   •   1 unità Unity = 1 m   •   Nord in alto',14,blue,1,535)
 bar(40,905,1225,1,'#C9D6DF')
 label(40,917,'Quote ipotetiche per la simulazione. La tavola non costituisce un piano di emergenza né una verifica di conformità.',14,ink,1,1190)
racks=[(.5,17,1.3,9),(6.7,17,2.5,13),(13.8,17,1.5,13),(18.8,17,1.5,13),(27,17,2.5,13),(33,17,1.3,9)]
def drawracks():
 for i,(x,y,w,h) in enumerate(racks):
  if up:rect(x,y,w,h,'#E3EAEF','#D3DEE5')
  else:
   rack(X(x),Y(y),w*20,h*20,round(h/2.5));obs.append((x-.15,y-.15,x+w+.15,y+h+.15))
   mark(x+w/2,23,'SA'+str(i+1),blue)
def ground():
 rect(21.5,7,4.5,27.8,yellow)
 rect(0,13,34.8,1.8,pale)
 for x in [3,30.5]:rect(x,10.2,1.7,24.6,pale)
 rect(3,10.5,2.8,1.4,pale);rect(4.3,10.2,1.5,1.1,pale)
 rect(10,9,1.6,4,pale)
 rect(3,31.4,13.4,1.6,pale)
 rect(15.85,13,1.55,20,pale)
 for j in range(9):rect(21.5+.5*j,13,.25,1.8,yellow)
 for x in [21.35,26.05]:
  for y,h in [(11.85,1.15),(14.8,1.6),(17,13)]:rect(x,y,.10,h,gold,solid=True)
 for y in [12.6,15.05]:rect(21.55,y,4.4,.15,red)
 for x,y in cols:block(x,y,.4,.4,'',grey,ink)
 for x in [0,34.8]:wall(x-.06,0,.12,13);wall(x-.06,14.8,.12,20)
 for x,w in [(0,10),(11.6,6.45),(19.65,7.35),(28.6,6.2)]:wall(x,0,w,.12)
 for x,w in [(0,3),(4.7,16.8),(26,4.5),(32.2,2.6)]:wall(x,34.7,w,.12)
 wall(4,0,.12,9);wall(6,0,.12,9);wall(17.5,0,.12,9)
 for x,w in [(0,1.2),(2.8,1.2),(6,4),(11.6,6)]:wall(x,9,w,.12)
 wall(29.5,0,.12,7);wall(17.5,7,4,.12);wall(26,7,3.6,.12)
 rect(.2,2,3.6,2,'none','none','SERVIZI')
 rect(6.3,1,10.8,1,'none','none','IMBALLAGGI')
 rect(19.9,.45,7,1,'none','none','RICARICA CARRELLI')
 for i,x in enumerate([6.7,12,14.8]):block(x,4,2.1,1,'BI'+str(i+1))
 for i,x in enumerate([20,22.5,25]):rect(x,1.8,1.8,2.1,'#E6EDF2',grey,'RC'+str(i+1),10,grey);obs.append((x,1.8,x+1.8,3.9))
 mark(28.45,3.6,'VENT.',blue,2.1);mark(28.3,5,'LAV.')
 for i,x in enumerate([18.1,26.5]):
  block(x,8.4,2.8,3.3,'MT'+str(i+1))
 for i,x in enumerate([4.3,30.5]):stair(x,i+1)
 for x,y,w,h in leaves[up]:rect(x,y,w,h,blue,solid=True)
 drawracks()
 for x,y,t in [(-1,13.9,'U1'),(35.9,13.9,'U2'),(3.85,35.45,'U3'),(31.35,35.45,'U4'),(10.8,-.52,'U5'),(27.8,-.52,'U6'),(18.85,-.52,'U7')]:mark(x,y,t,green)
 mark(10.8,9,'PT1');mark(23.75,7,'PT2')
 mark(23.75,35.45,'PORTONE MERCI',gold,5.6)
 for i,y in enumerate([18,23,28,32]):rect(22,y,3.5,1,'none','none','↕',19,gold)
 rect(5.2,13.25,9.5,1.3,'none','none','PASSAGGIO PEDONALE',11,green)
 for x,y,t in [(1.2,12.2,'PE1'),(14,12.2,'PE2'),(1.3,33.6,'PE3'),(28,16,'PE4'),(33.6,33.6,'PE5'),(1.1,15.6,'N1'),(33.6,27.6,'N2'),(8.7,9.8,'AL1'),(3.45,11.9,'AL2'),(33.6,12.3,'AL3'),(28.6,33.6,'AL4'),(18.5,3,'AL7')]:mark(x,y,t,red)
 for x,y,t in [(1.2,28,'QZ1'),(2,7.6,'QG'),(33.6,30,'QZ2'),(20.2,6.4,'QR')]:mark(x,y,t,gold)
 block(6.5,10.4,2.6,1,'OP','#E2E6E9',grey)
 for x,y,w,h,t in [(9,33.35,4.5,1,'RF1'),(32.5,15.2,2.1,1.1,'RF2'),(6.6,.35,2.6,1,'RF3')]:block(x,y,w,h,t,'#E2E6E9',grey)
 block(*lift,'MC','#E2E6E9',ink)
 for x,y,t in [(15.6,7.3,'C1'),(11.5,29,'C2'),(29.6,32.6,'C3')]:mark(x,y,t,purple,1.2)
 for x,y in [(20.9,16.1),(26.6,16.1),(20.8,30.6),(26.6,30.6)]:mark(x,y,'!',gold,.7)
 section(110,'Varchi e scale','SC1 e SC2 salgono allo stesso soppalco.','PT1 collega imballaggi e magazzino.','PT2 collega ricarica e corsia dei carrelli.','U1–U7 sono aperture pedonali ipotetiche.','U6 e U7 servono il personale della ricarica.','Il portone merci è escluso dai test pedonali.')
 section(294,'Flussi e punti di conflitto','Verde chiaro  /  percorsi pedonali indicativi','Giallo  /  asse dei carrelli verso la ricarica','Strisce  /  incrocio a transito alternato','!  /  possibile occlusione in testa agli scaffali','MT1 e MT2  /  merci ferme in attesa di transito','SA1–SA6  /  scaffali con protezioni di testata')
 section(480,'Postazioni','BI  /  imballaggio      OP  /  banco operativo','RC  /  ricarica      QG, QZ e QR  /  quadri elettrici','VENT. e LAV.  /  ventilazione e lavaocchi ipotetici','PE  /  estintori     AL  /  pulsanti di allarme','N  /  punti idrici antincendio ipotetici','RF  /  rifiuti    MC  /  montacarichi    C  /  collega')
 section(670,'Limiti della tavola','I simboli identificano oggetti della scena VR.','Blu scuro  /  ante interne aperte a 90°','Grigio scuro  /  appoggio ipotetico di 40 × 40 cm','Rosso a terra  /  arresto simulato dei carrelli','Vedi tavola 02 per le ante esterne e la raccolta.','Ocra  /  barriere longitudinali ipotetiche')
def upper():
 drawracks()
 for x,y,w,h in [(0,0,17.5,12.5),(17.5,8,12.1,4.5),(29.6,0,5.2,12.5)]:rect(x,y,w,h,'#FCF3DF')
 wall(0,0,17.5,.1);wall(29.6,0,5.2,.1);wall(0,0,.1,12.5);wall(34.7,0,.1,12.5)
 for x,y,w,h in [(0,12.4,34.8,.1),(17.4,0,.1,8.1),(17.5,8,12.1,.1),(29.6,0,.1,8.1)]:rect(x,y,w,h,green,solid=True)
 for i,x in enumerate([4.3,30.5]):stair(x,i+1)
 for x,y,w,h in leaves[up]:rect(x,y,w,h,blue,solid=True)
 rect(17.6,2.4,11.9,1.3,'none','none','VUOTO SOPRA LA RICARICA',12,grey)
 rect(17.6,3.8,11.9,1,'none','none','Nessun piano calpestabile',11,grey)
 wall(7,0,.1,6);wall(15.7,0,.1,6);wall(7,6,3,.1);wall(11.6,6,4.2,.1)
 rect(7.2,.6,8.2,1.1,'none','none','UFFICIO LOGISTICA',11)
 for x in [7.6,12.8]:block(x,2,2.2,1,'PC',base,grey)
 block(.6,3,1.4,4,'AR')
 for x in [7.5,11,14.5]:block(x,8.2,2,.9,'MIN')
 block(20,8.6,5.5,1.1,'Controllo ordini',base,grey)
 block(*lift,'MC','#E2E6E9',ink)
 mark(11.3,4.5,'C4',purple,1.2)
 rect(.25,10.45,34.2,1.7,pale,'none','PASSAGGIO CON AFFACCIO SUL MAGAZZINO',12,green)
 for x,y,t in [(3.1,1,'AL5'),(7.9,6.6,'PE6'),(28.1,9,'PE7'),(33.4,1,'AL6')]:mark(x,y,t,red)
 rect(6,19.5,23,3.2,base,'#D6E0E7','VUOTO SUL MAGAZZINO',16,grey)
 rect(6,22.7,23,2,base,'#D6E0E7','Le sagome grigie indicano le scaffalature al piano terra.',12,grey)
 section(110,'Una sola superficie a quota +4,08 m','La fascia centrale collega i due lati del soppalco.','La zona grigia è vuota a questa quota.','Il bordo verde indica il parapetto previsto.','AR  /  archivio    MIN  /  minuteria    PC  /  scrivania','PE  /  estintori      AL  /  pulsanti ipotetici','MC  /  montacarichi    C4  /  partenza del collega')
 section(292,'SC1 e SC2  /  geometria proposta','Le frecce indicano la discesa verso il piano terra.','Ogni scala ha due rampe da 12 alzate di 17 cm','e 11 pedate di 30 cm per rampa.','Ripiano intermedio di 1,60 m a quota +2,04 m.','Sviluppo orizzontale di 8,20 m.','Larghezza utile ipotizzata di 1,50 m.')
 section(467,'Sezione schematica  /  una scala','Sbarco superiore a nord, partenza a sud.')
 for i in range(2):
  for j in range(12):bar(926+i*147+j*9,562+i*61.2+j*5.1,10,5.5,blue)
 bar(875,557,52,5,green);bar(1025,618,49,5,blue);bar(1173,679,83,5,ink)
 label(865,531,'+4,08 m',12,w=100);label(1032,591,'+2,04 m',12,w=100);label(1192,654,'±0,00 m',12,w=100)
 section(721,'Prima dell’uso formativo','Verificare appoggi, portata, altezza libera,','corrimano, protezione dei bordi e dei vani scala.','Due scale disegnate non dimostrano che le vie','di esodo siano indipendenti o utilizzabili.')
lift=(33.3,4.5,1.4,2)
cols=[(.2,12),(6.1,12),(11.95,12),(17.65,12),(20.9,12),(26.2,12),(29.7,12),(34.2,12),(17.7,7.8),(21,7.8),(26.2,7.8),(29.7,7.8),(6.2,6.3),(12.1,6.3)]
leaves=[[(1.2,9,.08,1.6),(10,9,.08,1.6)],[(10,6,.08,1.6)]]
exits=[(0,13,0,1.8),(34.8,13,0,1.8),(3,34.8,1.7,0),(30.5,34.8,1.7,0),(10,0,1.6,0),(27,0,1.6,0),(18.05,0,1.6,0)]
doors=[(-1.8,13,1.8,.08),(34.8,13,1.8,.08),(3,34.8,.08,1.7),(30.5,34.8,.08,1.7),(10,-1.6,.08,1.6),(27,-1.6,.08,1.6),(18.05,-1.6,.08,1.6)]
def outside():
 global X,Y
 page(0)
 m[-1].set('name','02 • Esterno');m[-1].set('id','ext')
 for a in list(r)[2:]:r.remove(a)
 s.clear();s.attrib.update(xmlns='http://www.w3.org/2000/svg',width=str(W),height=str(H))
 bar(0,0,W,H,base)
 X=lambda x:220+14*x
 Y=lambda y:258+14*y
 def R(x,y,w,h,f,b='none',t='',z=11,c=ink):shape(X(x),Y(y),14*w,14*h,f,b,t,z,1,c)
 label(40,18,'QUESTZERO    /    AMBIENTE VR     •     REV. 07     •     02   /   ±0,00 m',13,blue,1,755)
 label(40,44,'Percorsi esterni',28,ink,1,690)
 box(852,38,413,37,'STUDIO PER UNITY   /   NON VALIDATO','#FFF4DC',gold,14)
 bar(826,108,1,780,'#D6E0E7')
 R(-12,-10,54.8,53,'#F6F8FA','#CAD5DC')
 for x,y,w,h in paths:R(x,y,w,h,pale)
 R(-11,-9,6,6,pale,green,'PR',18,green)
 R(0,0,34.8,34.8,base,ink)
 R(0,0,17.5,9,'#EAF0F5',grey,'Servizi   /   SC1   /   Imballaggi')
 R(17.5,0,12.1,7,'#FFF1D6',grey,'Ricarica')
 R(29.6,0,5.2,10.2,'#EAF0F5',grey,'SC2')
 R(21.5,7,4.5,36,yellow)
 R(19,34.8,10,8.2,yellow,gold,'Manovra merci')
 R(0,13,34.8,1.8,pale,green,'Attraversamento interno')
 for x in [3,30.5]:R(x,14.8,1.7,20,pale)
 R(6,19,14,7,base,'none','MAGAZZINO',16)
 for i,(x,y,w,h) in enumerate(exits):
  R(x-.1,y-.1,w+.2,h+.2,pale)
  a,b,u,v=doors[i];R(a,b,u,v,blue,blue)
  p,q=[(1.7,13.9),(33,13.9),(3.85,33.6),(31.35,33.6),(10.8,1.1),(27.8,1.1),(18.85,1.1)][i]
  R(p-1.1,q-.6,2.2,1.2,base,green,'U'+str(i+1),10,green)
 for x,y,t in [(-3,19,'↑'),(37.8,19,'↑'),(7,-3,'←'),(31,-3,'←'),(.7,37.8,'←'),(34,37.8,'→')]:R(x-1,y-1,2,2,'none','none',t,20,green)
 section(120,'Destinazione nella scena','PR  /  punto di raccolta ipotetico a nord-ovest.','Centro in coordinate locali (−8 m, −6 m).','Il settore merci a sud resta escluso dal percorso.','Il disegno interno serve solo per orientarsi.')
 section(283,'Lettura della tavola','Verde  /  camminamento pedonale proposto','Giallo  /  area riservata ai mezzi','Blu  /  ante esterne aperte verso il piazzale','U1, U3  /  lato ovest     U2, U4  /  lato est','U5  /  imballaggi     U6, U7  /  ricarica')
 section(463,'Controllo geometrico','Il test attraversa la soglia e prosegue fino a PR.','Le fasce a sud sono separate per evitare che','il percorso attraversi la zona di manovra.','Le frecce indicano il verso verso PR.'.replace('verso verso','percorso verso'))
 section(639,'Verifiche sul sito','Servono il rilievo del piazzale e la valutazione','di irraggiamento, fumi, affollamento, recinzioni,','accessi dei soccorsi e ostacoli esterni.','PR non è qualificato come luogo sicuro.')
 bar(52,887,70,4,ink);label(135,878,'5 m   •   Nord in alto',13)
 label(40,915,'Proposta per la simulazione. La posizione del punto di raccolta non è stata validata per un edificio reale.',14,ink,1,1190)
paths=[(-4,-4,42.8,2),(-4,-4,2,42.8),(36.8,-4,2,42.8),(-4,36.8,9,2),(30.3,36.8,8.5,2),(-8,-7,6,4),(-3,12.8,3,2.2),(34.8,12.8,3,2.2),(2.8,34.8,2.1,3),(30.3,34.8,2.1,3)]+[(x-.2,-3,2,3) for x in [10,18.05,27]]
allobs=[]
for up in (0,1,2):
 if up==2:outside()
 else:page(up);(upper if up else ground)();allobs.append(obs)
 E.ElementTree(s).write('deliverables/t'+str(up)+'.svg',encoding='utf-8')
E.ElementTree(m).write('deliverables/QuestZero_Rev07.drawio',encoding='utf-8')
def span(x,y,w,h):
 return np.s_[round((y+11)*20):round((y+h+11)*20),round((x+12)*20):round((x+w+12)*20)]
def at(x,y):return round((y+11)*20),round((x+12)*20)
def map2(i):
 a=np.zeros((1100,1120),bool)
 a[span(0,0,34.8,34.8)]=1
 if i:
  a[span(0,12.5,34.8,22.3)]=0;a[span(17.5,0,12.1,8)]=0
 else:
  for p in paths+[(-11,-9,6,6)]:a[span(*p)]=1
  for p in doors:a[span(*p)]=0
  a[span(21.5,7,4.5,28)]=0
 for x,y,u,v in allobs[i]:a[span(x,y,u-x,v-y)]=0
 return distance_transform_edt(a)
D,E=map2(0),map2(1)
lower=[(5.05,11),(31.25,11),(2,6),(10.8,5),(27.8,4.2),(3.8,21),(11,24),(16.6,22),(31.3,25),(8,11.9),(19,12.45),(28,12.45),(11.5,29),(29.6,32.6),(15.6,7.3),(32.7,5.5),(20.2,5.6)]
higher=[(10.8,4.5),(22,11),(3,5),(12,7.2),(32.7,5.5),(11.3,4.5),(5.05,1),(31.25,1)]
for radius in [0.35,0.45]:
 for stop in range(8):
  a=D>radius*20
  if stop:
   x,y,w,h=exits[stop-1];a[span(x-.15,y-.15,w+.3,h+.3)]=0
  l,_=components(a);pr=l[at(-8,-6)]
  fail=[p for p in lower if not pr or l[at(*p)]!=pr]
  assert not fail,(radius,stop,fail)
  for sc in [0,1,2]:
   b=E>radius*20
   if sc:b[span([4.3,30.5][sc-1],0,1.5,2)]=0
   h,_=components(b)
   reach={h[at(*higher[-2+j])] for j in [0,1] if j+1!=sc and l[at(*lower[j])]==pr}-{0}
   assert all(h[at(*p)] in reach for p in higher[:-2])
print('upper OK')
from math import *
for tgt in [20.9,23.4,25.9]:
 x=23.75;z=7.1;R=1.5;delta=tgt-x;theta=acos(1-abs(delta)/(2*R))
 def arc(t):return x+copysign(R*(1-cos(t)),delta),z-R*sin(t)
 path=[(x,d) for d in np.arange(37,z,-.025)]+[arc(t) for t in np.linspace(0,theta,150)]
 path+=[(tgt+x-p[0],z-2*R*sin(theta)+z-p[1]) for p in path[-150:][::-1]]
 path+=[(tgt,d) for d in np.linspace(path[-1][1],2.85,150)]
 # Exclude bay paint and insert two parked vehicles
 obstacles=[p for p in allobs[0] if not (p[1]==1.8 and p[3]==3.9)]+[(k-.45,1.95,k+.45,3.75) for k in [20.9,23.4,25.9] if k!=tgt]
 dd=min((hypot(max(a-x,x-c,0),max(b-y,y-d,0)),(a,b,c,d),(x,y)) for x,y in path for a,b,c,d in obstacles)
 print(tgt,dd);assert dd[0]>1.05
for x,y in cols:
 for a,b,c,d in allobs[0]:
  if (a,b)==(x,y):continue
  assert min(x+.4,c)-max(x,a)<1e-6 or min(y+.4,d)-max(y,b)<1e-6,(x,y,a,b,c,d)
for i,x,y in [(0,1.2,9),(0,10,9),(1,10,6)]:
 for a,b,c,d in allobs[i]:
  if (a,b)==(x,y) or d<=y+.121 or c<=x or a>=x+1.6:continue
  assert hypot(max(a-x,0),max(b-y,0))>=1.6,(x,y,a,b,c,d)
for j in range(2):
 for x in (5.05,31.25):
  assert (D if not j else E)[at(x,10.75 if not j else 1.45)]>9
assert 4.08-.65>2.45 and 8.5-4.08>3
for d in m:
 ids=[a.get('id') for a in d.iter('mxCell')];assert len(ids)==len(set(ids))
assert len(set(d.get('id') for d in m))==3
print('OK: 2 radii x 8 exit states x 3 stair states; 14 supports; 3 inner doors; 3 pages')
