-- Test della migrazione 16: sessione con ospite senza account.
-- Requisiti: RF-38, RF-22, RNF-19; contratto docs/eventi-xapi.md 0.9 ("Ospite").
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(10);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a@test.local',    'authenticated', 'authenticated');
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null);
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'P-A001', '00000000-0000-0000-0000-0000000000a1');

-- Il test non dipende dai dati di seed.sql.
delete from public.privacy_acceptances;
delete from public.privacy_notices;
delete from public.study_progress;
delete from public.scenarios;
insert into public.privacy_notices (version, content) values ('2026-12-01', 'Informativa di prova');
insert into public.scenarios (scenario_id, version, catalog) values
  ('scenario-prova', '1.0.0', jsonb_build_object('scenarioId', 'scenario-prova', 'scenarioVersion', '1.0.0',
    'name', 'Scenario di prova', 'objectives', '[]'::jsonb, 'choices', '[]'::jsonb,
    'errors', '[]'::jsonb, 'zones', '[]'::jsonb, 'passCriteria', '{}'::jsonb));

create function pg_temp.login(user_id uuid) returns void language plpgsql as $$
begin
  perform set_config('role', 'authenticated', true);
  perform set_config('request.jwt.claims',
    json_build_object('sub', user_id, 'role', 'authenticated')::text, true);
end;
$$;
create function pg_temp.logout() returns void language plpgsql as $$
begin
  perform set_config('role', 'postgres', true);
  perform set_config('request.jwt.claims', '', true);
end;
$$;

create temporary table appunti (nome text primary key, valore text);
grant all on appunti to authenticated;

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
insert into public.classes (id, trainer_id, name, scenario_id)
  values ('00000000-0000-0000-0000-00000000c1a5', '00000000-0000-0000-0000-0000000000a1',
          'Classe A', 'scenario-prova');
select lives_ok(
  $$ insert into public.sessions (id, participant_id, trainer_id, scenario_id)
     values ('00000000-0000-0000-0000-000000006001', null,
             '00000000-0000-0000-0000-0000000000a1', 'scenario-prova') $$,
  'RF-38: il formatore crea una sessione per un ospite, senza studente'
);
select throws_ok(
  $$ insert into public.sessions (participant_id, trainer_id, scenario_id, class_id)
     values (null, '00000000-0000-0000-0000-0000000000a1', 'scenario-prova',
             '00000000-0000-0000-0000-00000000c1a5') $$,
  '23514', null,
  'RF-38: un ospite non entra in una classe (niente risultati né riepiloghi)'
);
insert into appunti select 'codice', pairing_code
  from public.create_pairing_code('00000000-0000-0000-0000-000000006001');
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
select throws_ok(
  $$ insert into public.sessions (participant_id, trainer_id, scenario_id)
     values (null, '00000000-0000-0000-0000-0000000000a1', 'scenario-prova') $$,
  '42501', null,
  'RF-22: un formatore non crea sessioni ospite a nome di un altro'
);
select is(
  (select count(*)::int from public.sessions where id = '00000000-0000-0000-0000-000000006001'),
  0,
  'RF-22: un altro formatore non vede la sessione dell''ospite'
);
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is(
  (select count(*)::int from public.sessions where id = '00000000-0000-0000-0000-000000006001'),
  0,
  'RF-38: uno studente non vede la sessione dell''ospite'
);
select pg_temp.logout();

insert into appunti select 'risposta', public.pair_device(valore)::text from appunti where nome = 'codice';
select is(
  (select (valore::jsonb ->> 'privacyRequired')::boolean from appunti where nome = 'risposta'),
  true,
  'RF-38: all''ospite il visore mostra sempre l''informativa'
);

insert into appunti select 'esito', public.ingest_events('00000000-0000-0000-0000-000000006001', jsonb_build_array(
  jsonb_build_object('event', jsonb_build_object(
    'schemaVersion', 1, 'eventId', '00000000-0000-0000-0000-0000000e6001',
    'sessionId', '00000000-0000-0000-0000-000000006001',
    'attemptId', null, 'seq', 1, 'type', 'privacy.accepted',
    'timestamp', '2026-12-18T10:00:00Z', 'scenarioId', 'scenario-prova', 'scenarioVersion', '1.0.0',
    'payload', '{"privacyNoticeVersion": "2026-12-01"}'::jsonb)),
  jsonb_build_object('event', jsonb_build_object(
    'schemaVersion', 1, 'eventId', '00000000-0000-0000-0000-0000000e6002',
    'sessionId', '00000000-0000-0000-0000-000000006001',
    'attemptId', '00000000-0000-0000-0000-00000000a7b1', 'seq', 2, 'type', 'scenario.started',
    'timestamp', '2026-12-18T10:00:05Z', 'scenarioId', 'scenario-prova', 'scenarioVersion', '1.0.0',
    'payload', '{"attemptNumber": 1}'::jsonb))))::text;

select is(
  (select jsonb_array_length(valore::jsonb -> 'accepted') from appunti where nome = 'esito'),
  2,
  'RF-38: gli eventi dell''ospite sono salvati'
);
select is(
  (select count(*)::int from public.privacy_acceptances),
  0,
  'RF-38: l''accettazione dell''informativa dell''ospite non si salva'
);
select is(
  (select count(*)::int from public.attempts where session_id = '00000000-0000-0000-0000-000000006001'),
  1,
  'RF-38: il tentativo dell''ospite è registrato e visibile al formatore'
);

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select lives_ok(
  $$ update public.sessions set status = 'closed' where id = '00000000-0000-0000-0000-000000006001' $$,
  'RF-38: il formatore chiude la sessione dell''ospite'
);
select pg_temp.logout();

select * from finish();
rollback;
