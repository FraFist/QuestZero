-- Test della migrazione 18: eliminare una classe archiviata.
-- Requisiti: RF-31, RF-22, RNF-11.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(11);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a1@test.local',   'authenticated', 'authenticated');

insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null);
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'E-A001', '00000000-0000-0000-0000-0000000000a1');

insert into public.scenarios (scenario_id, version, catalog) values
  ('scenario-test', '1.0.0', '{"scenarioId": "scenario-test", "scenarioVersion": "1.0.0", "name": "Prova",
    "objectives": [], "choices": [], "errors": [], "zones": [], "passCriteria": {}}');

-- c1: archiviata, con iscritto, incontro, sessione e tentativo. c2: attiva. c3: archiviata, vuota.
insert into public.classes (id, trainer_id, name, scenario_id, archived_at) values
  ('00000000-0000-0000-0000-0000000c1a51', '00000000-0000-0000-0000-0000000000a1', 'Archiviata', 'scenario-test', now()),
  ('00000000-0000-0000-0000-0000000c1a52', '00000000-0000-0000-0000-0000000000a1', 'Attiva', 'scenario-test', null),
  ('00000000-0000-0000-0000-0000000c1a53', '00000000-0000-0000-0000-0000000000a1', 'Vuota', 'scenario-test', now());
insert into public.class_members (class_id, participant_id) values
  ('00000000-0000-0000-0000-0000000c1a51', '00000000-0000-0000-0000-00000000a001'),
  ('00000000-0000-0000-0000-0000000c1a52', '00000000-0000-0000-0000-00000000a001');
insert into public.class_meetings (class_id, starts_at, place, kind) values
  ('00000000-0000-0000-0000-0000000c1a51', '2027-01-15 09:00+01', 'Aula 2', 'corso');
insert into public.sessions (id, participant_id, trainer_id, scenario_id, class_id) values
  ('00000000-0000-0000-0000-000000005e51', '00000000-0000-0000-0000-00000000a001', '00000000-0000-0000-0000-0000000000a1',
   'scenario-test', '00000000-0000-0000-0000-0000000c1a51'),
  ('00000000-0000-0000-0000-000000005e52', '00000000-0000-0000-0000-00000000a001', '00000000-0000-0000-0000-0000000000a1',
   'scenario-test', '00000000-0000-0000-0000-0000000c1a52');
insert into public.attempts (id, session_id, attempt_number, scenario_id, scenario_version, started_at)
values ('00000000-0000-0000-0000-00000000a751', '00000000-0000-0000-0000-000000005e51', 1, 'scenario-test', '1.0.0', now());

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

-- Prova a eliminare una classe con l'utente attuale: quante righe ha tolto.
create function pg_temp.elimina(class_id uuid) returns integer language plpgsql as $$
declare n integer;
begin
  delete from public.classes where id = class_id;
  get diagnostics n = row_count;
  return n;
end;
$$;

-- ---------------------------------------------------------------------------
-- Chi può eliminare cosa (RF-22)
-- ---------------------------------------------------------------------------
select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
select is(pg_temp.elimina('00000000-0000-0000-0000-0000000c1a51'), 0, 'RF-22: un formatore non elimina la classe di un altro');
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is(pg_temp.elimina('00000000-0000-0000-0000-0000000c1a51'), 0, 'RF-22: uno studente non elimina una classe');
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select is(pg_temp.elimina('00000000-0000-0000-0000-0000000c1a52'), 0, 'RF-31: una classe attiva non si elimina, prima si archivia');
select is(pg_temp.elimina('00000000-0000-0000-0000-0000000c1a51'), 1, 'RF-31: il formatore elimina una sua classe archiviata con sessioni');
select is(pg_temp.elimina('00000000-0000-0000-0000-0000000c1a53'), 1, 'RF-31: e una sua classe archiviata vuota');

-- ---------------------------------------------------------------------------
-- Cosa resta (punto 2 di docs/da-fare.md)
-- ---------------------------------------------------------------------------
select is(
  (select class_id from public.sessions where id = '00000000-0000-0000-0000-000000005e51'),
  null,
  'La sessione della classe eliminata resta, senza classe'
);
select is(
  (select count(*)::integer from public.attempt_overview where attempt_id = '00000000-0000-0000-0000-00000000a751' and class_id is null),
  1,
  'Il tentativo resta nei risultati del formatore, senza classe'
);
select is(
  (select count(*)::integer from public.class_members where class_id = '00000000-0000-0000-0000-0000000c1a51'),
  0,
  'Le iscrizioni della classe eliminata spariscono'
);
select pg_temp.logout();

select is(
  (select count(*)::integer from public.class_meetings where class_id = '00000000-0000-0000-0000-0000000c1a51'),
  0,
  'Anche i suoi incontri'
);

-- La classe di una sessione resta comunque fissa.
select throws_ok(
  $$ update public.sessions set class_id = null where id = '00000000-0000-0000-0000-000000005e52' $$,
  '23514', null,
  'Una sessione non si toglie a mano dalla sua classe'
);
select throws_ok(
  $$ update public.sessions set class_id = '00000000-0000-0000-0000-0000000c1a52' where id = '00000000-0000-0000-0000-000000005e51' $$,
  '23514', null,
  'Una sessione rimasta senza classe non si sposta in un''altra'
);

select * from finish();
rollback;
