-- Corsi antincendio di livello 2 e 3, versione 1.1.0 (RF-32, RF-39): "Nel visore, in aula" elenca solo ciò che c'è.
-- Via i moduli "in arrivo" e le difficoltà: il gioco è lo stesso per tutti i livelli, con i cinque incendi.
-- Senza "situations" il corso non limita gli incendi: il formatore li può scegliere tutti.
-- Aggiunge soltanto: le versioni già pubblicate restano come sono. Si può rilanciare.
insert into public.courses (course_id, version, content)
select c.course_id, '1.1.0', c.content || $json${
  "version": "1.1.0",
  "vrModules": [
    {
      "label": "Con la guida",
      "description": "Per chi non ha mai fatto una prova: cartelli che dicono cosa fare e perché. È un allenamento, senza esito."
    },
    {
      "label": "Emergenza",
      "scenarioId": "incendio-magazzino",
      "description": "Giro di controllo, poi un principio d'incendio in magazzino: allarme, chiamata, scelta tra intervenire ed evacuare, uso del mezzo giusto, uscita e appello."
    }
  ]
}$json$::jsonb
  from public.courses c
 where c.course_id in ('antincendio-livello-2', 'antincendio-livello-3') and c.version = '1.0.0'
on conflict do nothing;
