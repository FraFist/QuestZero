-- Test della migrazione 30: errori critici e situazione giocata nei risultati.
-- Requisiti: RF-13, RF-14, RF-17, RF-37; contratto docs/eventi-xapi.md (scenario.ended, catalogo).
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(13);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated');
insert into public.profiles (id, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer');

-- Due versioni: nella seconda "porta-aperta" diventa critico.
insert into public.scenarios (scenario_id, version, catalog, published_at)
select 'prova-critici', v, jsonb_build_object('scenarioId', 'prova-critici', 'scenarioVersion', v,
  'name', 'Prova', 'objectives', '[]'::jsonb, 'choices', '[]'::jsonb,
  'errors', jsonb_build_array(
    jsonb_build_object('code', 'grave', 'label', 'Errore grave', 'critical', true),
    jsonb_build_object('code', 'porta-aperta', 'label', 'Porta aperta', 'critical', v = '2.0.0'),
    jsonb_build_object('code', 'lieve', 'label', 'Errore lieve')),
  'zones', '[{"id": "zona-fiamme", "label": "Fiamme", "critical": true}]'::jsonb,
  'situations', '[{"id": "fuoco-uno", "label": "Fuoco uno"}]'::jsonb,
  'passCriteria', '{}'::jsonb), t
from (values ('1.0.0', now() - interval '1 day'), ('2.0.0', now())) x(v, t);

insert into public.sessions (id, participant_id, trainer_id, scenario_id, situation_id) values
  ('00000000-0000-0000-0000-0000000000c1', null, '00000000-0000-0000-0000-0000000000a1', 'prova-critici', 'fuoco-uno');

create function pg_temp.ev(p_n integer, p_attempt integer, p_type text, p_payload jsonb) returns jsonb language sql as $$
  select jsonb_build_object('event', jsonb_build_object(
    'schemaVersion', 1, 'eventId', ('00000000-0000-4000-8000-' || lpad(p_n::text, 12, '0')),
    'sessionId', '00000000-0000-0000-0000-0000000000c1',
    'attemptId', ('00000000-0000-4000-9000-' || lpad(p_attempt::text, 12, '0')), 'seq', p_n, 'type', p_type,
    'timestamp', '2026-12-29T08:00:00.000Z', 'scenarioId', 'prova-critici', 'scenarioVersion', '1.0.0',
    'payload', p_payload));
$$;
create function pg_temp.fine(p_extra jsonb) returns jsonb language sql as $$
  select jsonb_build_object('reason', 'completed', 'outcome', 'failed', 'pointsTotal', 0, 'level', 0,
    'objectivesCompleted', 0, 'objectivesTotal', 1,
    'indicators', '{"errors": 4, "completionTimeMs": 1000, "sequenceRespected": true}'::jsonb || p_extra);
$$;

select is(
  jsonb_array_length(public.ingest_events('00000000-0000-0000-0000-0000000000c1', jsonb_build_array(
    pg_temp.ev(1, 1, 'scenario.started', '{"attemptNumber": 1, "situationId": "fuoco-uno"}'),
    pg_temp.ev(2, 1, 'error.committed', '{"errorCode": "grave", "errorsTotal": 1}'),
    pg_temp.ev(3, 1, 'error.committed', '{"errorCode": "porta-aperta", "errorsTotal": 2}'),
    pg_temp.ev(4, 1, 'error.committed', '{"errorCode": "mai-visto", "errorsTotal": 3}'),
    pg_temp.ev(5, 1, 'safety_distance.violated', '{"zoneId": "zona-fiamme", "errorsTotal": 4}'),
    pg_temp.ev(6, 1, 'scenario.ended', pg_temp.fine('{"criticalErrors": 2}')),
    pg_temp.ev(7, 2, 'scenario.started', '{"attemptNumber": 2}'),
    pg_temp.ev(9, 2, 'error.committed', '{"errorCode": "nuovo", "critical": true, "errorsTotal": 1}'),
    pg_temp.ev(8, 2, 'scenario.ended', pg_temp.fine('{}')))) -> 'accepted'),
  9, 'RF-12: tutti gli eventi sono salvati');

select is((select critical_errors from public.attempts where attempt_number = 1 and session_id = '00000000-0000-0000-0000-0000000000c1'),
  2, 'RF-13: il numero di errori critici è quello mandato dal visore');
select is((select critical_errors from public.attempts where attempt_number = 2 and session_id = '00000000-0000-0000-0000-0000000000c1'),
  null, 'RF-13: un visore che non lo manda resta valido (null)');
select is((select outcome from public.attempts where attempt_number = 2 and session_id = '00000000-0000-0000-0000-0000000000c1'),
  'failed', 'RF-14: l''esito resta quello del visore');

select is((select critical from public.attempt_errors where code = 'grave'), true, 'RF-17: errore critico dal catalogo');
select is((select critical from public.attempt_errors where code = 'porta-aperta'), false,
  'RF-17: vale la versione del catalogo giocata, non l''ultima');
select is((select critical from public.attempt_errors where code = 'mai-visto'), false, 'RNF-14: codice sconosciuto non critico');
select is((select critical from public.attempt_errors where code = 'zona-fiamme'), true, 'RF-17: anche una zona può essere critica');
select is((select critical from public.attempt_errors where code = 'nuovo'), true, 'RF-14: vale anche "critical" mandato dal visore');
select is(public.catalog_critical('prova-critici', null, 'errors', 'porta-aperta'), true,
  'senza versione vale il catalogo più recente');
select is(public.catalog_critical('prova-critici', '1.0.0', 'errors', 'lieve'), false, 'senza "critical" non è critico');

select is((select situation_label from public.attempt_overview where session_id = '00000000-0000-0000-0000-0000000000c1' and attempt_number = 1),
  'Fuoco uno', 'RF-37: il risultato dice quale incendio');
select is((select situation_id from public.attempt_overview where session_id = '00000000-0000-0000-0000-0000000000c1' and attempt_number = 2),
  'fuoco-uno', 'RF-37: senza situationId nell''evento vale quella della sessione');

select * from finish();
rollback;
