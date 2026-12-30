"""Controlla che catalogo e regia dicano la stessa cosa. Uso: python valida_scenari.py <cartella Scenari>"""
import json,os,re,sys
d=sys.argv[1]+'/incendio-magazzino.'
c=json.load(open(d+'catalogo.json',encoding='utf-8'));r=json.load(open(d+'regia.json',encoding='utf-8'))
O=[o['id'] for o in c['objectives']];E={e['code']:e for e in c['errors']}
C={x['id']:[o['id'] for o in x['options']] for x in c['choices']};S={s['id']:s for s in c['situations']}
F=re.compile(r'^[a-z0-9][a-z0-9-]{0,63}$')
for i in [*O,*E,*C,*S,*[z['id'] for z in c['zones']],*[o for x in C.values() for o in x]]: assert F.match(i),i
assert list(r['obiettivi'])==O and list(S)==list(r['situazioni']) and {z['id'] for z in c['zones']}==set(r['zone'])
assert set(C)==set(r['scelte']) and set(r['errori'])<=set(E)
liberi={'tensione','giro-valutato','getto-attivo','getto-vicino','fuoco-generalizzato','fuoco-spento','fuoco-esteso','fuoco-medio','collega-con-me','fuoco-acceso','fuoco-affrontato','tempo-scaduto','scarica-conduttiva'}
inneschi={v['punti']['innesco'] for s in r['situazioni'].values() for v in s['varianti']}
def se(x,sid=None):
    for s in x:
        s=s.lstrip('!')
        if ':' in s:
            k,i=s.split(':');assert i in {'innesco':inneschi,'fatto':O,'situazione':S,'percorso':['controllo','intervento','evacuazione','chiusura-intervento','chiusura-evacuazione']}[k],s
        else: assert s in liberi,s
usati={r['erroreSequenza'],'chiamata-incompleta','via-di-fuga-non-garantita','montacarichi-usato','rientro-prima-cessato-allarme','getto-su-persona'}
for k,o in r['obiettivi'].items():
    assert set(o['dopo'])<=set(O)
    if o['seSaltato']: usati.add(o['seSaltato'])
    for x in o.get('casi',[]): se(x['se'])
for k,x in r['scelte'].items():
    assert list(x['opzioni'])==C[k],k
    se(x['se'])
    for i,o in x['opzioni'].items():
        b={a:y for a,y in o.items() if a!='casi'}
        for v in [b]+[{**b,**q} for q in o.get('casi',[])]:
            se(v.get('se',[]));assert v['conseguenza']
            if v['corretta']: assert not v.get('errore'),(k,i,v)
            else: assert v['errore'] in E and not v.get('punti') and not v.get('completa'),(k,i,v);usati.add(v['errore'])
assert usati<=set(E)
# Niente quiz: si scelgono solo le frasi della telefonata; mezzo e getto li registra il motore da ciò che si spruzza.
assert set(C)=={'informazioni-chiamata','tipo-estintore','direzione-getto'},C
tel=r['scelte']['informazioni-chiamata']
assert all(o['corretta'] for o in tel['opzioni'].values()) and 0<len(tel['commiato'])<=90
# L'operatore: una domanda per dato e, in ogni versione e momento, una sola risposta vera (due se il fuoco è a metà, perché a occhio non si distingue); quella vaga si può sempre dare.
def vale(x,st): return all((t.lstrip('!') in st)!=t.startswith('!') for t in x)
for k,o in tel['opzioni'].items():
    assert 0<len(o['domanda'])<=90 and any(x.get('insiste') for x in o['risposte']),k
    for x in o['risposte']:
        assert 0<len(x['testo'])<=65 and len(x.get('insiste',''))<=90,x
        for f in('se','unoDi','escludi'): se(x.get(f,[]))
        assert not(x.get('insiste') and x.get('falsa'))
    for sid,s in r['situazioni'].items():
        for v in s['varianti']:
            for collega in((),('collega-con-me',),('collega-con-me','fatto:raggiungere-uscita'),('fatto:raggiungere-uscita',)):
                for fuoco in(('fuoco-acceso',),('fuoco-acceso','fuoco-medio'),('fuoco-acceso','fuoco-medio','fuoco-esteso'),('fuoco-acceso','fuoco-esteso'),('fuoco-acceso','fuoco-esteso','fuoco-generalizzato'),('fuoco-spento',)):
                    st={'situazione:'+sid,'innesco:'+v['punti']['innesco'],*collega,*fuoco}
                    si=[x for x in o['risposte'] if not any(vale([e],st) for e in x.get('escludi',[]))]
                    vere=[x for x in si if not x.get('insiste') and not x.get('falsa') and vale(x.get('se',[]),st) and(not x.get('unoDi') or any(vale([e],st) for e in x['unoDi']))]
                    assert len(vere)==1+(k=='stadio-evento' and 'fuoco-medio' in fuoco),(k,sid,v['id'],fuoco,vere)
                    assert k=='indirizzo-e-telefono' or len([x for x in si if not x.get('insiste')])>=2,(k,sid,v['id'])
tolti=['valutare-incendio','intervenire-o-evacuare','dialogo-collega','esito-appello','aiuto-vigili-del-fuoco','valore-merce','colpevole','panico-trasmesso']
assert not [t for t in tolti if t in json.dumps([c,r])]
punti={k:v for k,v in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'punti.json'),encoding='utf-8')).items() if k[0]!='_'};giri={}
for sid,s in r['situazioni'].items():
    for k,p in s['percorsi'].items():
        assert set(p)<=set(O) and len(set(p))==len(p) and p[-1]==('raggiungere-uscita' if k.startswith('chiusura-') else O[-1]),(sid,k)
        if k in('intervento','evacuazione'): assert set(s['percorsi']['chiusura-'+k])==set(p) and any(g.get('percorso')=='chiusura-'+k for g in s['regole']),(sid,k)
    assert S[sid]['objectives']==s['percorsi']['controllo'] and S[sid]['choices']==s['scelte'] and set(s['scelte'])<=set(C)
    assert ('tensione' in s['varianti'][0]['stati'])==('togliere-tensione' in s['percorsi']['controllo'])
    se(s['fuoco']['se']);assert set(s['fuoco']['agenti'])==set(C['tipo-estintore'])
    for g in s['regole']:
        se(g['se'])
        if g.get('errore'):usati.add(g['errore'])
        if g.get('percorso'):assert g['percorso'] in s['percorsi']
    assert len({v['id'] for v in s['varianti']})==len(s['varianti'])
    for v in s['varianti']:
        q=list(v['punti'].values());assert len(set(q))==len(q),(sid,v)
        assert ('porta' in v['punti'])==('chiudere-porte' in s['percorsi']['evacuazione'] and 'chiudere-porte' not in v.get('senza',[])),(sid,v['id'])
        assert set(q)<=set(punti)|{'PT1','PT2','N1','N2','U1','U2','U3','U4','U5','U6','U7',*r['postazioni']},(sid,v['id'],q)
        assert punti[v['punti']['innesco']].get('innesco',True) and v['punti']['innesco'] not in('QG',)
        giri.setdefault(tuple(v['punti'][k] for k in('multipresa','rifiuti','portaBloccata','estintoreCoperto')),set()).add(sid)
    assert len({v['punti']['innesco'] for v in s['varianti']})>=3,(sid,'servono almeno 3 inneschi')
assert usati==set(E),usati^set(E)
assert all(len(x)>1 for x in giri.values()),('il giro svela l incendio',giri)
testo=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'conseguenze.md'),encoding='utf-8').read()
senza=[x for x in [*E,*O,*r['zone']] if '`'+x+'`' not in testo]
assert not [t for t in tolti if t in testo]
assert not senza,('senza conseguenza visibile',senza)
print('OK',len(S),'incendi,',sum(len(s['varianti']) for s in r['situazioni'].values()),'varianti,',len(O),'passi,',len(C),'scelte,',len(E),'errori di cui',sum(e['critical'] for e in E.values()),'critici,',len(r['schede']),'schede')
