-- Test della migrazione 13: corsi per livello, quiz d'ingresso, incontri della classe.
-- Requisiti: RF-32, RF-33, RF-34, RF-22, RNF-11.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(23);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-00000000000a', 'admin@test.local',     'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a1@test.local',   'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a002', 'stud.a2@test.local',   'authenticated', 'authenticated');

insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000000a', 'admin',   null, null),
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null);
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'P-A001', '00000000-0000-0000-0000-0000000000a1'),
  ('00000000-0000-0000-0000-00000000a002', 'participant', 'P-A002', '00000000-0000-0000-0000-0000000000a1');

insert into public.scenarios (scenario_id, version, catalog) values
  ('scenario-test', '1.0.0', '{"scenarioId": "scenario-test", "scenarioVersion": "1.0.0", "name": "Prova",
    "objectives": [], "choices": [], "errors": [], "zones": [], "passCriteria": {}}'),
  ('altro-scenario', '1.0.0', '{"scenarioId": "altro-scenario", "scenarioVersion": "1.0.0", "name": "Altro",
    "objectives": [], "choices": [], "errors": [], "zones": [], "passCriteria": {}}');

insert into public.study_materials (scenario_id, version, content) values (
  'scenario-test', '1.0.0',
  '{"scenarioId": "scenario-test", "version": "1.0.0", "title": "Materiale di prova",
    "lessons": [
      {"id": "l1", "title": "Uno", "phase": "prima", "sections": []},
      {"id": "l2", "title": "Due", "phase": "approfondimento", "sections": []}
    ]}');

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

create function pg_temp.course(id text, lessons text, quiz text) returns jsonb language sql as $$
  select format('{"courseId": "%s", "version": "1.0.0", "title": "Corso %s", "level": 1,
                  "scenarioId": "scenario-test", "lessons": %s, "entryQuiz": %s}', id, id, lessons, quiz)::jsonb
$$;

-- ---------------------------------------------------------------------------
-- Corsi (RF-32): li pubblica l'amministratore, con lezioni che esistono
-- ---------------------------------------------------------------------------
select pg_temp.login('00000000-0000-0000-0000-00000000000a');
select lives_ok(
  format($$ insert into public.courses (course_id, version, content) values ('corso-a', '1.0.0', %L) $$,
    pg_temp.course('corso-a', '[{"id": "l1", "phase": "prima"}, {"id": "l2", "phase": "dopo"}]',
      '[{"id": "q1", "text": "?", "options": ["a", "b"], "answer": 1, "topic": "l1"},
        {"id": "q2", "text": "?", "options": ["a", "b", "c"], "answer": 0, "topic": "l2"}]')),
  'RF-32: l''amministratore pubblica un corso con lezioni e quiz d''ingresso'
);
select throws_ok(
  format($$ insert into public.courses (course_id, version, content) values ('corso-x', '1.0.0', %L) $$,
    pg_temp.course('corso-x', '[{"id": "non-esiste", "phase": "prima"}]', '[]')),
  '23514', null,
  'Una lezione del corso deve esistere nel materiale dello scenario'
);
select throws_ok(
  format($$ insert into public.courses (course_id, version, content) values ('corso-y', '1.0.0', %L) $$,
    pg_temp.course('corso-y', '[{"id": "l1", "phase": "prima"}]',
      '[{"id": "q1", "text": "?", "options": ["a", "b"], "answer": 0, "topic": "l2"}]')),
  '23514', null,
  'RF-33: ogni domanda del quiz parla di una lezione del corso'
);
-- Anche chi ha tutti i permessi (postgres) non modifica un corso già pubblicato.
select pg_temp.logout();
select throws_ok(
  $$ update public.courses set published_at = now() where course_id = 'corso-a' $$,
  '23001', null,
  'Un corso pubblicato non si modifica'
);

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select throws_ok(
  format($$ insert into public.courses (course_id, version, content) values ('corso-z', '1.0.0', %L) $$,
    pg_temp.course('corso-z', '[{"id": "l1", "phase": "prima"}]', '[]')),
  '42501', null,
  'Il formatore non pubblica corsi'
);
select is((select count(*)::int from public.courses_latest where course_id = 'corso-a'), 1,
  'Il formatore legge i corsi pubblicati');

-- ---------------------------------------------------------------------------
-- La classe sceglie il corso (RF-32)
-- ---------------------------------------------------------------------------
select lives_ok(
  $$ insert into public.classes (id, trainer_id, name, scenario_id, course_id)
     values ('00000000-0000-0000-0000-0000000c1a55', '00000000-0000-0000-0000-0000000000a1',
             'Livello 1, gennaio', 'scenario-test', 'corso-a') $$,
  'RF-32: il formatore crea una classe di un corso'
);
select throws_ok(
  $$ insert into public.classes (trainer_id, name, scenario_id, course_id)
     values ('00000000-0000-0000-0000-0000000000a1', 'X', 'altro-scenario', 'corso-a') $$,
  '23514', null,
  'Lo scenario della classe è quello del corso'
);
select throws_ok(
  $$ insert into public.classes (trainer_id, name, scenario_id, course_id)
     values ('00000000-0000-0000-0000-0000000000a1', 'X', 'scenario-test', 'non-esiste') $$,
  '23503', null,
  'Il corso deve essere pubblicato'
);
select throws_ok(
  $$ update public.classes set course_id = null where id = '00000000-0000-0000-0000-0000000c1a55' $$,
  '23514', null,
  'Il corso di una classe non si cambia'
);
insert into public.class_members (class_id, participant_id) values
  ('00000000-0000-0000-0000-0000000c1a55', '00000000-0000-0000-0000-00000000a001');

-- ---------------------------------------------------------------------------
-- Incontri (RF-34): li gestisce il formatore della classe, li vedono gli iscritti
-- ---------------------------------------------------------------------------
select lives_ok(
  $$ insert into public.class_meetings (class_id, starts_at, place, kind)
     values ('00000000-0000-0000-0000-0000000c1a55', '2027-01-15 09:00+01', 'Aula 2, sede ente', 'corso') $$,
  'RF-34: il formatore aggiunge un incontro con data e luogo'
);
select throws_ok(
  $$ insert into public.class_meetings (class_id, starts_at, place)
     values ('00000000-0000-0000-0000-0000000c1a55', now(), '   ') $$,
  '23514', null,
  'L''incontro ha un luogo'
);

select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
select throws_ok(
  $$ insert into public.class_meetings (class_id, starts_at, place)
     values ('00000000-0000-0000-0000-0000000c1a55', now(), 'Altrove') $$,
  '42501', null,
  'RF-22: un altro formatore non aggiunge incontri alla classe'
);
select is((select count(*)::int from public.class_meetings), 0, 'RF-22: né li vede');
-- Calendario del formatore: un altro formatore non modifica né elimina gli incontri (RF-22).
update public.class_meetings set place = 'Altrove';
delete from public.class_meetings;

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select is(
  (select place from public.class_meetings),
  'Aula 2, sede ente',
  'RF-22: un altro formatore non modifica né elimina gli incontri della classe'
);
select lives_ok(
  $$ update public.class_meetings set place = 'Aula 3, sede ente', starts_at = '2027-01-16 10:00+01', note = 'Scarpe chiuse' $$,
  'RF-34: il formatore della classe modifica l''incontro dal calendario'
);
select is((select place from public.class_meetings), 'Aula 3, sede ente', 'RF-34: la modifica è salvata');

select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is((select count(*)::int from public.class_meetings), 1, 'RF-34: lo studente iscritto vede l''incontro');
select pg_temp.login('00000000-0000-0000-0000-00000000a002');
select is((select count(*)::int from public.class_meetings), 0, 'Uno studente non iscritto non lo vede');

-- ---------------------------------------------------------------------------
-- Quiz d'ingresso (RF-33): le risposte giuste le conta il database
-- ---------------------------------------------------------------------------
select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select lives_ok(
  $$ insert into public.entry_quiz_results (participant_id, course_id, course_version, answers, correct_answers)
     values ('00000000-0000-0000-0000-00000000a001', 'corso-a', '1.0.0', '[1, 2]', 99) $$,
  'RF-33: lo studente salva le risposte del quiz d''ingresso'
);
select results_eq(
  $$ select correct_answers, total_questions from public.entry_quiz_results $$,
  $$ values (1, 2) $$,
  'RF-33: le risposte giuste le calcola il database, non il browser'
);
select throws_ok(
  $$ update public.entry_quiz_results set answers = '[1]' $$,
  '23514', null,
  'Una risposta per ogni domanda'
);

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select is((select count(*)::int from public.entry_quiz_results), 1,
  'RF-33: il formatore vede il quiz dei propri studenti');

select pg_temp.logout();
select * from finish();
rollback;
