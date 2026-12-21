-- Test della migrazione 12: classi del formatore.
-- Requisiti: RF-31, RF-22, RNF-11.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(18);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-00000000000a', 'admin@test.local',     'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a1@test.local',   'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a002', 'stud.a2@test.local',   'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000b001', 'stud.b1@test.local',   'authenticated', 'authenticated');

insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000000a', 'admin',   null, null),
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null);
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'P-A001', '00000000-0000-0000-0000-0000000000a1'),
  ('00000000-0000-0000-0000-00000000a002', 'participant', 'P-A002', '00000000-0000-0000-0000-0000000000a1'),
  ('00000000-0000-0000-0000-00000000b001', 'participant', 'P-B001', '00000000-0000-0000-0000-0000000000b1');

insert into public.scenarios (scenario_id, version, catalog) values
  ('scenario-test', '1.0.0', '{"scenarioId": "scenario-test", "scenarioVersion": "1.0.0", "name": "Prova",
    "objectives": [], "choices": [], "errors": [], "zones": [], "passCriteria": {}}'),
  ('altro-scenario', '1.0.0', '{"scenarioId": "altro-scenario", "scenarioVersion": "1.0.0", "name": "Altro",
    "objectives": [], "choices": [], "errors": [], "zones": [], "passCriteria": {}}');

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

-- ---------------------------------------------------------------------------
-- Il formatore crea la classe e iscrive i propri studenti (RF-31)
-- ---------------------------------------------------------------------------
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');

select lives_ok(
  $$ insert into public.classes (id, trainer_id, name, scenario_id)
     values ('00000000-0000-0000-0000-0000000c1a55', '00000000-0000-0000-0000-0000000000a1',
             '  Magazzino Rossi, gennaio ', 'scenario-test') $$,
  'RF-31: il formatore crea una classe con nome e scenario'
);
select is(
  (select name from public.classes where id = '00000000-0000-0000-0000-0000000c1a55'),
  'Magazzino Rossi, gennaio',
  'Il nome si salva senza spazi ai bordi'
);
select throws_ok(
  $$ insert into public.classes (trainer_id, name, scenario_id)
     values ('00000000-0000-0000-0000-0000000000a1', 'X', 'non-esiste') $$,
  '23503', null,
  'La classe deve avere uno scenario pubblicato'
);
select throws_ok(
  $$ insert into public.classes (trainer_id, name, scenario_id)
     values ('00000000-0000-0000-0000-0000000000b1', 'Di un altro', 'scenario-test') $$,
  '42501', null,
  'RF-22: un formatore non crea classi a nome di un altro'
);
select lives_ok(
  $$ insert into public.class_members (class_id, participant_id) values
       ('00000000-0000-0000-0000-0000000c1a55', '00000000-0000-0000-0000-00000000a001') $$,
  'RF-31: il formatore iscrive un proprio studente'
);
select throws_ok(
  $$ insert into public.class_members (class_id, participant_id) values
       ('00000000-0000-0000-0000-0000000c1a55', '00000000-0000-0000-0000-00000000b001') $$,
  '23514', null,
  'RF-22: non si iscrive lo studente di un altro formatore'
);
select throws_ok(
  $$ update public.classes set scenario_id = 'altro-scenario' where id = '00000000-0000-0000-0000-0000000c1a55' $$,
  '23514', null,
  'Lo scenario di una classe non cambia'
);
select lives_ok(
  $$ insert into public.classes (id, trainer_id, name, scenario_id)
     values ('00000000-0000-0000-0000-0000000c1a56', '00000000-0000-0000-0000-0000000000a1', 'Seconda', 'altro-scenario');
     insert into public.class_members (class_id, participant_id) values
       ('00000000-0000-0000-0000-0000000c1a56', '00000000-0000-0000-0000-00000000a001') $$,
  'RF-31: uno studente può stare in più classi'
);

-- Sessione legata alla classe
select lives_ok(
  $$ insert into public.sessions (participant_id, trainer_id, scenario_id, class_id) values
       ('00000000-0000-0000-0000-00000000a001', '00000000-0000-0000-0000-0000000000a1', 'scenario-test',
        '00000000-0000-0000-0000-0000000c1a55') $$,
  'RF-31: sessione legata alla classe dello studente'
);
select throws_ok(
  $$ insert into public.sessions (participant_id, trainer_id, scenario_id, class_id) values
       ('00000000-0000-0000-0000-00000000a002', '00000000-0000-0000-0000-0000000000a1', 'scenario-test',
        '00000000-0000-0000-0000-0000000c1a55') $$,
  '23514', null,
  'Lo studente deve essere iscritto alla classe della sessione'
);
select throws_ok(
  $$ insert into public.sessions (participant_id, trainer_id, scenario_id, class_id) values
       ('00000000-0000-0000-0000-00000000a001', '00000000-0000-0000-0000-0000000000a1', 'altro-scenario',
        '00000000-0000-0000-0000-0000000c1a55') $$,
  '23514', null,
  'Lo scenario della sessione deve essere quello della classe'
);
-- Una classe attiva non si elimina: prima si archivia (migrazione 18, test in 18_elimina_classi).
delete from public.classes where id = '00000000-0000-0000-0000-0000000c1a55';
select is(
  (select count(*)::integer from public.classes where id = '00000000-0000-0000-0000-0000000c1a55'),
  1,
  'Una classe attiva non si elimina (prima si archivia)'
);
select pg_temp.logout();

-- ---------------------------------------------------------------------------
-- Chi vede cosa (RF-22, RNF-11)
-- ---------------------------------------------------------------------------
select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
select is((select count(*)::integer from public.classes), 0, 'RF-22: un formatore non vede le classi di un altro');
select is(
  (select count(*)::integer from public.class_members),
  0,
  'RF-22: né i loro iscritti'
);
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is((select count(*)::integer from public.classes), 2, 'RF-31: lo studente vede le classi in cui è iscritto');
select throws_ok(
  $$ insert into public.class_members (class_id, participant_id) values
       ('00000000-0000-0000-0000-0000000c1a55', '00000000-0000-0000-0000-00000000a002') $$,
  '42501', null,
  'RNF-11: lo studente non iscrive nessuno'
);
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-00000000a002');
select is((select count(*)::integer from public.classes), 0, 'Uno studente non iscritto non vede la classe');
select pg_temp.logout();

-- Lo studente passa a un altro formatore: esce dalle classi del precedente (RF-22).
update public.profiles set trainer_id = '00000000-0000-0000-0000-0000000000b1'
  where id = '00000000-0000-0000-0000-00000000a001';
select is(
  (select count(*)::integer from public.class_members where participant_id = '00000000-0000-0000-0000-00000000a001'),
  0,
  'RF-22: cambiando formatore lo studente esce dalle classi del precedente'
);

select * from finish();
rollback;
