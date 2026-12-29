-- Test della migrazione 31: partita guidata.
-- Requisiti: RF-48, RF-49, RF-50, RF-18, RF-22; contratto docs/eventi-xapi.md 0.12.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(27);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000a2', 'trainer.b@test.local', 'authenticated', 'authenticated');
insert into public.profiles (id, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer'),
  ('00000000-0000-0000-0000-0000000000a2', 'trainer');

insert into public.scenarios (scenario_id, version, catalog) values ('prova-guida', '1.0.0', '{
  "scenarioId": "prova-guida", "scenarioVersion": "1.0.0", "name": "Prova",
  "objectives": [{"id": "corrente", "label": "Togliere la corrente"}], "choices": [],
  "errors": [{"code": "grave", "label": "Errore grave", "critical": true}],
  "zones": [{"id": "fumo", "label": "Zona con fumo"}], "passCriteria": {}}'::jsonb);

create function pg_temp.login(p_user uuid) returns void language sql as $$
  select set_config('request.jwt.claims', json_build_object('sub', p_user, 'role', 'authenticated')::text, true);
$$;

-- --- Scelta del formatore (RF-49) ---------------------------------------------------------
set local role authenticated;
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select lives_ok($$ insert into public.sessions (id, participant_id, trainer_id, scenario_id, guided) values
  ('00000000-0000-0000-0000-0000000000c1', null, '00000000-0000-0000-0000-0000000000a1', 'prova-guida', true) $$,
  'RF-49: il formatore crea una sessione con la guida');
insert into public.sessions (id, participant_id, trainer_id, scenario_id) values
  ('00000000-0000-0000-0000-0000000000c2', null, '00000000-0000-0000-0000-0000000000a1', 'prova-guida');
select is((select guided from public.sessions where id = '00000000-0000-0000-0000-0000000000c2'), false,
  'RF-49: senza scelta si comincia da soli');
select throws_ok($$ update public.sessions set guided = false where id = '00000000-0000-0000-0000-0000000000c1' $$,
  '42501', null, 'RF-49: la scelta non si cambia dopo');
create temp table codici as
  select 'c1' as s, pairing_code from public.create_pairing_code('00000000-0000-0000-0000-0000000000c1')
  union all select 'c2', pairing_code from public.create_pairing_code('00000000-0000-0000-0000-0000000000c2');
grant select on codici to service_role;
reset role;
select set_config('request.jwt.claims', '', true);
set local role service_role;
select is(public.pair_device((select pairing_code from codici where s = 'c1')) -> 'guided', 'true'::jsonb,
  'RF-49: pair dice al visore di cominciare con la guida');
select is(public.pair_device((select pairing_code from codici where s = 'c2')) -> 'guided', 'false'::jsonb,
  'RF-49: pair dice false, non omette il campo');

-- --- Eventi -------------------------------------------------------------------------------
create function pg_temp.ev(p_n integer, p_attempt integer, p_type text, p_payload jsonb) returns jsonb language sql as $$
  select jsonb_build_object('event', jsonb_build_object(
    'schemaVersion', 1, 'eventId', ('00000000-0000-4000-8000-' || lpad(p_n::text, 12, '0')),
    'sessionId', '00000000-0000-0000-0000-0000000000c1',
    'attemptId', ('00000000-0000-4000-9000-' || lpad(p_attempt::text, 12, '0')), 'seq', p_n, 'type', p_type,
    'timestamp', '2026-12-29T08:00:00.000Z', 'scenarioId', 'prova-guida', 'scenarioVersion', '1.0.0',
    'payload', p_payload));
$$;
create function pg_temp.fine(p_extra jsonb) returns jsonb language sql as $$
  select '{"reason": "completed", "outcome": null, "pointsTotal": 0, "level": 0, "objectivesCompleted": 1,
    "objectivesTotal": 1, "indicators": {"errors": 0, "completionTimeMs": 1000, "sequenceRespected": true, "criticalErrors": 0}}'::jsonb || p_extra;
$$;
create function pg_temp.manda(variadic p_eventi jsonb[]) returns jsonb language sql as $$
  select public.ingest_events('00000000-0000-0000-0000-0000000000c1', to_jsonb(p_eventi));
$$;
create function pg_temp.t(p_n integer) returns public.attempts language sql as $$
  select a from public.attempts a where a.session_id = '00000000-0000-0000-0000-0000000000c1' and a.attempt_number = p_n;
$$;

select is(jsonb_array_length(pg_temp.manda(
    pg_temp.ev(1, 1, 'scenario.started', '{"attemptNumber": 1, "guided": true}'),
    pg_temp.ev(2, 1, 'help.given', '{"objectiveId": "corrente", "kind": "simpler-text", "helpsTotal": 1}'),
    pg_temp.ev(3, 1, 'help.given', '{"objectiveId": "corrente", "kind": "stopped", "errorCode": "grave", "helpsTotal": 2}')
  ) -> 'accepted'), 3, 'RF-50: inizio e aiuti salvati');
select is((pg_temp.t(1)).guided, true, 'RF-50: il tentativo è guidato');
select is((pg_temp.t(1)).helps_total, 2, 'RF-50: gli aiuti si contano dal vivo');
select is(pg_temp.manda(pg_temp.ev(3, 1, 'help.given', '{"objectiveId": "corrente", "kind": "stopped", "errorCode": "grave", "helpsTotal": 2}'))
  -> 'rejected', '[]'::jsonb, 'RNF-9: un aiuto mandato due volte va bene');
select is(jsonb_array_length(pg_temp.manda(
    pg_temp.ev(4, 1, 'help.given', '{"objectiveId": "corrente", "kind": "explained", "errorCode": "fumo", "helpsTotal": 3}'),
    pg_temp.ev(5, 1, 'help.given', '{"objectiveId": "corrente", "kind": "stopped", "errorCode": "fuori-catalogo", "helpsTotal": 4}'),
    pg_temp.ev(6, 1, 'scenario.ended', pg_temp.fine('{"helps": 4}'))) -> 'accepted'), 3, 'RF-50: fine guidata accettata');
select is((pg_temp.t(1)).end_reason, 'completed', 'RF-50: completata');
select is((pg_temp.t(1)).outcome, null, 'RF-50: senza esito');
select is((pg_temp.t(1)).helps_total, 4, 'RF-50: aiuti totali');

-- "Prova da solo" nella stessa sessione, poi una guidata interrotta senza "helps".
select is(pg_temp.manda(
    pg_temp.ev(7, 2, 'scenario.started', '{"attemptNumber": 2}'),
    pg_temp.ev(8, 2, 'error.committed', '{"errorCode": "grave", "errorsTotal": 1}'),
    pg_temp.ev(9, 2, 'scenario.ended', pg_temp.fine('{"outcome": "failed"}')),
    pg_temp.ev(10, 3, 'scenario.started', '{"attemptNumber": 3, "guided": true}'),
    pg_temp.ev(11, 3, 'help.given', '{"objectiveId": "corrente", "kind": "done-for-you", "helpsTotal": 1}'),
    pg_temp.ev(12, 3, 'scenario.ended', pg_temp.fine('{"reason": "aborted_by_participant"}'))) -> 'rejected',
  '[]'::jsonb, 'RF-48: nella stessa sessione tentativi guidati e no');
select is((pg_temp.t(2)).guided, false, 'RF-48: senza "guided" il tentativo non è guidato');
select is((pg_temp.t(2)).outcome, 'failed', 'RF-14: il tentativo da solo ha il suo esito');
select is((pg_temp.t(3)).helps_total, 1, 'RF-50: senza "helps" resta il conto dal vivo');

-- --- Dati fuori contratto -----------------------------------------------------------------
select is(jsonb_array_length(pg_temp.manda(
    pg_temp.ev(13, 4, 'scenario.started', '{"attemptNumber": 4}'),
    pg_temp.ev(14, 4, 'help.given', '{"objectiveId": "corrente", "kind": "explained", "helpsTotal": 1}'),
    pg_temp.ev(15, 4, 'scenario.ended', pg_temp.fine('{}')),
    pg_temp.ev(16, 5, 'scenario.started', '{"attemptNumber": 5, "guided": true}'),
    pg_temp.ev(17, 5, 'scenario.ended', pg_temp.fine('{"outcome": "passed"}'))) -> 'rejected'), 3,
  'RF-14: rifiutati aiuto e fine senza esito in un tentativo normale, ed esito in uno guidato');
-- Un errore mandato per sbaglio in un tentativo guidato non entra tra i più frequenti.
select is(pg_temp.manda(pg_temp.ev(18, 5, 'error.committed', '{"errorCode": "grave", "errorsTotal": 1}')) -> 'rejected',
  '[]'::jsonb, 'RNF-9: l''evento si salva comunque');
reset role;

-- --- Letture della dashboard ----------------------------------------------------------------
set local role authenticated;
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select results_eq($$ select guided, helps_total from public.attempt_overview where attempt_number in (1, 2) order by attempt_number $$,
  $$ values (true, 4), (false, 0) $$, 'RF-50: la vista dice se è guidato e quanti aiuti');
select results_eq($$ select kind, objective_label, error_label from public.attempt_helps
    where attempt_id = '00000000-0000-4000-9000-000000000001' order by seq $$,
  $$ values ('simpler-text', 'Togliere la corrente', null), ('stopped', 'Togliere la corrente', 'Errore grave'),
            ('explained', 'Togliere la corrente', 'Zona con fumo'), ('stopped', 'Togliere la corrente', null) $$,
  'RF-50, RNF-14: passi e sbagli con le etichette del catalogo');
select results_eq($$ select code, occurrences from public.frequent_errors('prova-guida') $$,
  $$ values ('grave', 1) $$, 'RF-18, RF-50: gli errori più frequenti contano solo le prove da soli');
select is((select count(*)::integer from public.attempt_errors where attempt_id = '00000000-0000-4000-9000-000000000001'), 0,
  'RF-50: gli aiuti non sono errori');
select pg_temp.login('00000000-0000-0000-0000-0000000000a2');
select is((select count(*)::integer from public.attempt_helps), 0, 'RF-22: un altro formatore non vede gli aiuti');
reset role;
select ok(not has_table_privilege('anon', 'public.attempt_helps', 'select'), 'RF-22: chi non ha fatto l''accesso non legge gli aiuti');

-- --- Vincoli della tabella --------------------------------------------------------------------
select throws_ok($$ update public.attempts set helps_total = 2 where attempt_number = 2 $$, '23514', null,
  'RF-50: aiuti solo nei tentativi guidati');
select throws_ok($$ insert into public.events (event_id, session_id, seq, type, schema_version, occurred_at, scenario_id, scenario_version)
  values (gen_random_uuid(), '00000000-0000-0000-0000-0000000000c1', 99, 'help.asked', 1, now(), 'prova-guida', '1.0.0') $$,
  '23514', null, 'RF-12: un tipo di evento sconosciuto resta rifiutato');

select * from finish();
rollback;
