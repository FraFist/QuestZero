"""Controlla fasi e cartelli della modalità guidata contro catalogo e regia. Uso: python valida_guida.py <cartella Scenari>"""
import json,re,sys
d=sys.argv[1]+'/incendio-magazzino.'
def leggi(n): return json.load(open(d+n+'.json',encoding='utf-8'))
c,r,g=leggi('catalogo'),leggi('regia'),leggi('guida')
O=[o['id'] for o in c['objectives']];E={e['code']:e['critical'] for e in c['errors']};Z={z['id'] for z in c['zones']}
ID=re.compile(r'^[a-z0-9][a-z0-9-]{0,63}$')
assert g['scenarioId']==c['scenarioId']==r['scenarioId']
assert list(g['passi'])==O,'ogni passo del catalogo ha i suoi cartelli, nello stesso ordine'
t=g['tempi'];assert 0<t['suggerimento']<t['strada'] and t['spiegazione']>0 and t['pausa']>=0
assert [p for f in g['fasi'] for p in f['passi']]==O,'le fasi contengono tutti i passi, nello stesso ordine'
MAX={'promemoria':40,'testo':90,'perche':110,'semplice':110}
MAX_FASE={'titolo':25,'situazione':130,'obiettivo':170,'perche':170,'fine':120,'lasciata':130}
def testi(x,dove,MAX=MAX):
    for k,m in MAX.items():
        v=x.get(k)
        if v is None: continue
        assert v.strip()==v and v and len(v)<=m,(dove,k,len(v))
        assert not re.search(r'frecce verdi|pulsante laterale|grilletto|levetta',v.lower()),(dove,'la guida non spiega i comandi e non usa le frecce verdi',v)
        assert not re.search(r'frecc|cerchio',v.lower()),(dove,'le frecce e il cerchio possono mancare: il testo dice dove andare senza nominarli',v)
        assert not re.search(r'\b(giusto|sbagliat|bravo|punti|superat)',v.lower()),(dove,'niente esito in partita',v)
def varianti(x):
    """Il cartello come si vede in ogni incendio: vince il primo caso valido."""
    for s in r['situazioni']:
        y={k:v for k,v in x.items() if k!='casi'}
        for q in x.get('casi',[]):
            assert all(z.startswith('situazione:') and z[11:] in r['situazioni'] for z in q['se']),q['se']
            if q['se']==['situazione:'+s]: y={**y,**q};break
        yield s,y
visti=set()
# L'incendio lo scopre chi gioca: finché non lo vede, il promemoria non deve svelare nulla e la zona c'è in ogni versione.
sc=g['scoperta'];testi(sc,'scoperta');visti.add(sc['id'])
assert not re.search(r'fuoco|fumo|incendio|allarme',sc['promemoria'].lower()) and all(sc.get(k) for k in('testo','perche','semplice','evidenzia'))
assert all(v['punti'][sc['dove']] in g['luoghi'] for s in r['situazioni'].values() for v in s['varianti'])
assert all(k+str(i) in g['luoghi'] for k in ('AL','U') for i in range(1,8)),'la scena scrive il pulsante di allarme e l\'uscita più vicini'
for p,cartelli in g['passi'].items():
    assert cartelli,p
    for x in cartelli:
        assert ID.match(x['id']) and x['id'] not in visti,x['id'];visti.add(x['id'])
        for s,y in varianti(x):
            testi(y,(p,s));assert y['testo'] and y['evidenzia'],(p,s)
            assert y['perche'] and y['semplice'],(p,s)
            assert ('promemoria' in y)==(x is cartelli[0]),(p,s,'il promemoria sta nel primo cartello del passo')
            # Ogni punto da raggiungere ha un nome, in tutte le varianti.
            for v in r['situazioni'][s]['varianti']:
                q=v['punti'].get(y.get('dove'),y.get('dove'))
                assert q is None or q in g['luoghi'] or p in v.get('senza',[]) or p not in r['situazioni'][s]['percorsi']['controllo'],(p,s,v['id'],q)
for f in g['fasi']:
    assert ID.match(f['id'])
    for s,y in varianti(f): testi(y,(f['id'],s),MAX_FASE);assert all(y[k] for k in ('titolo','situazione','obiettivo','perche','fine')),(f['id'],s)
# Il mezzo consigliato esiste nel magazzino ed è la scelta migliore della regia per quell'incendio.
tipi=r['scelte']['tipo-estintore']['opzioni'];presenti={a for x in r['postazioni'].values() for a in x}
for s,y in varianti(g['passi']['raggiungere-estintore'][0]):
    if 'raggiungere-estintore' not in r['situazioni'][s]['percorsi']['controllo']: continue
    def punti(a):
        o=tipi[a]
        for q in o.get('casi',[]):
            if q['se']==['situazione:'+s]: return q['punti'] if q['corretta'] else 0
        return o['punti'] if o['corretta'] else 0
    assert y['mezzo'] in presenti and punti(y['mezzo'])==max(map(punti,tipi)),(s,y['mezzo'])
    # In ogni variante la postazione più vicina indicata ha proprio il mezzo nominato dal cartello.
    for v in r['situazioni'][s]['varianti']:
        q=v['punti'].get('naspo' if y['mezzo']=='naspo' else 'estintori')
        assert q and y['mezzo'] in r['postazioni'][q],(s,v['id'],q,y['mezzo'])
# Ogni errore e zona: o si ferma, o si spiega, o nella guidata non può capitare. I critici si fermano sempre.
F,S,N=set(g['fermati'])-{'uscita-anticipata'},set(g['spiegati']),set(g['nonPossibili'])
assert not F&S and not F&N and not S&N and F|S|N==set(E)|Z,(F|S|N)^(set(E)|Z)
assert F=={k for k,v in E.items() if v},'si fermano tutti e soli gli errori critici'
for k,x in {**g['fermati'],**g['spiegati']}.items():
    for s,y in varianti(x): testi(y,(k,s));assert y['testo'] and y['perche']
print('OK',len(g['fasi']),'fasi,',len(O),'passi,',sum(map(len,g['passi'].values())),'cartelli,',len(F),'errori fermati,',len(S),'spiegati,',len(N),'non possibili')
