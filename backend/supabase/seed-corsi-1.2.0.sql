-- Corso antincendio di livello 1, versione 1.2.0 (RF-32, RF-39): il modulo "Tutorial" sui comandi nel gioco non c'è,
-- al suo posto la partita con la guida, come nei livelli 2 e 3. Il resto è uguale alla 1.1.0.
-- Aggiunge soltanto: le versioni già pubblicate restano come sono. Si può rilanciare.
insert into public.courses (course_id, version, content)
select c.course_id, '1.2.0', jsonb_set(jsonb_set(c.content, '{version}', '"1.2.0"'), '{vrModules}', (
  select jsonb_agg(case when m.modulo ->> 'label' = 'Tutorial'
    then '{"label": "Con la guida", "description": "Per chi non ha mai fatto una prova: cartelli che dicono cosa fare e perché. È un allenamento, senza esito."}'::jsonb
    else m.modulo end order by m.n)
  from jsonb_array_elements(c.content -> 'vrModules') with ordinality as m(modulo, n)))
  from public.courses c
 where c.course_id = 'antincendio-livello-1' and c.version = '1.1.0'
on conflict do nothing;
