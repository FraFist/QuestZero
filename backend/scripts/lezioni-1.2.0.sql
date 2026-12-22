-- Descrizioni e immagini delle lezioni (docs/da-fare-studente.md, decisione di Francesco del 22/12/2026).
-- Aggiunge a ogni lezione del materiale di studio una frase "description" e un'immagine "image", come in seed.sql.
-- Non è una migrazione: cambia solo i dati. Il materiale pubblicato non si modifica, quindi si
-- pubblica la versione 1.2.0, uguale alla 1.1.0 con in più descrizioni e immagini. Si può rilanciare.
-- Testi scritti per lo sviluppo: vanno riletti da Francesco e dall'esperto di sicurezza (D2).
with d(id, description, image) as (values
    ('come-nasce-un-incendio', 'Che cosa serve perché un fuoco parta e come si riconoscono le classi di fuoco.', '/lezioni/triangolo-del-fuoco.svg'),
    ('fumo-gas-e-calore', 'Perché in un incendio il fumo è più pericoloso delle fiamme e come proteggersi.', '/lezioni/fumo.svg'),
    ('cause-e-prevenzione', 'Le cause più frequenti in un magazzino e le abitudini che le evitano.', '/lezioni/ciabatta.svg'),
    ('scegliere-l-estintore', 'Come leggere l''etichetta e quale estintore usare su ogni tipo di fuoco.', '/lezioni/estintore.svg'),
    ('segnaletica-e-illuminazione', 'Come trovare uscite, estintori e punti di raccolta anche con poca luce.', '/lezioni/segnaletica.svg'),
    ('allarme-e-sequenza', 'Chi avvisare e in che ordine, prima di provare a spegnere.', '/lezioni/allarme.svg'),
    ('usare-l-estintore', 'Come avvicinarsi, dove dirigere il getto e quando allontanarsi.', '/lezioni/usare-estintore.svg'),
    ('fumo-e-vie-di-fuga', 'Perché evitare il fumo, come comportarsi se va attraversato e come uscire.', '/lezioni/via-di-fuga.svg'),
    ('compartimentazione-e-porte', 'A cosa servono porte tagliafuoco e compartimenti, e perché non vanno bloccati.', '/lezioni/porta-tagliafuoco.svg'),
    ('idranti-naspi-e-impianti', 'Come funzionano gli impianti fissi e quando si usano idranti e naspi.', '/lezioni/idrante.svg'),
    ('dpi-soccorsi-e-piano', 'Protezioni personali, il piano di emergenza e cosa fare all''arrivo dei Vigili del Fuoco.', '/lezioni/casco-e-piano.svg'),
    ('liquidi-gas-ed-esplosioni', 'I rischi di liquidi e gas infiammabili e quando serve l''autorespiratore.', '/lezioni/gas-e-liquidi.svg')
)
insert into public.study_materials (scenario_id, version, content)
select m.scenario_id, '1.2.0', jsonb_set(jsonb_set(m.content, '{version}', '"1.2.0"'), '{lessons}', (
         select jsonb_agg(case when d.id is null then l else l || jsonb_build_object('description', d.description, 'image', d.image) end order by n)
           from jsonb_array_elements(m.content -> 'lessons') with ordinality as x(l, n)
           left join d on d.id = l ->> 'id'
       ))
  from public.study_materials m
 where m.scenario_id = 'incendio-magazzino' and m.version = '1.1.0'
on conflict do nothing;
