-- Test della migrazione 11: area di studio del partecipante.
-- Requisiti: RF-24, RF-26, RNF-11, RNF-14.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(17);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-00000000000a', 'admin@test.local',     'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a@test.local',    'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000b001', 'stud.b@test.local',    'authenticated', 'authenticated');

insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000000a', 'admin',   null, null),
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null);
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'P-A001', '00000000-0000-0000-0000-0000000000a1'),
  ('00000000-0000-0000-0000-00000000b001', 'participant', 'P-B001', '00000000-0000-0000-0000-0000000000b1');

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

-- Materiale di prova, indipendente dal seed.
insert into public.study_materials (scenario_id, version, content) values (
  'scenario-test', '1.0.0',
  '{"scenarioId": "scenario-test", "version": "1.0.0", "title": "Materiale di prova",
    "lessons": [
      {"id": "l1", "title": "Lezione 1", "phase": "prima", "sections": [{"heading": "H", "text": "T"}],
       "errorCodes": ["errore-x"],
       "questions": [
         {"id": "d1", "text": "Domanda?", "options": ["a", "b"], "answer": 1, "explanation": "Perché."},
         {"id": "d2", "text": "Domanda 2?", "options": ["a", "b", "c"], "answer": 0}
       ]},
      {"id": "l2", "title": "Lezione 2", "phase": "approfondimento", "sections": []}
    ]}'::jsonb
);

-- ---------------------------------------------------------------------------
-- Forma del materiale (RF-24, RNF-14)
-- ---------------------------------------------------------------------------
select is(
  (select title from public.study_materials_latest where scenario_id = 'scenario-test'),
  'Materiale di prova',
  'RF-24: il materiale si pubblica inserendo una riga e si legge dalla vista dell''ultima versione'
);

select throws_ok(
  $$ insert into public.study_materials (scenario_id, version, content) values ('scenario-test', '1.0.1',
     '{"scenarioId": "scenario-test", "version": "1.0.1", "title": "X",
       "lessons": [{"id": "l1", "title": "L", "phase": "prima", "sections": [],
                    "questions": [{"text": "?", "options": ["a", "b"], "answer": 2}]}]}') $$,
  '23514', null,
  'Una domanda con una risposta che non esiste è rifiutata'
);

select throws_ok(
  $$ insert into public.study_materials (scenario_id, version, content) values ('scenario-test', '1.0.2',
     '{"scenarioId": "scenario-test", "version": "1.0.2", "title": "X",
       "lessons": [{"id": "l1", "title": "L", "phase": "durante", "sections": []}]}') $$,
  '23514', null,
  'Una lezione con una fase sconosciuta è rifiutata'
);

select throws_ok(
  $$ insert into public.study_materials (scenario_id, version, content) values ('scenario-test', '1.0.3',
     '{"scenarioId": "scenario-test", "version": "1.0.3", "title": "X",
       "lessons": [{"id": "l1", "title": "L", "phase": "prima", "sections": []},
                   {"id": "l1", "title": "M", "phase": "prima", "sections": []}]}') $$,
  '23514', null,
  'Due lezioni con lo stesso id sono rifiutate'
);

select throws_ok(
  $$ insert into public.study_materials (scenario_id, version, content) values ('scenario-test', '1.0.4',
     '{"scenarioId": "altro", "version": "1.0.4", "title": "X", "lessons": []}') $$,
  '23514', null,
  'Il JSON deve dire di essere quello scenario e avere almeno una lezione'
);

select throws_ok(
  $$ update public.study_materials set content = content where scenario_id = 'scenario-test' $$,
  '23001', null,
  'Un materiale pubblicato non si modifica'
);

-- ---------------------------------------------------------------------------
-- Chi pubblica (RNF-11)
-- ---------------------------------------------------------------------------
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select throws_ok(
  $$ insert into public.study_materials (scenario_id, version, content) values ('scenario-test', '2.0.0',
     '{"scenarioId": "scenario-test", "version": "2.0.0", "title": "X",
       "lessons": [{"id": "l1", "title": "L", "phase": "prima", "sections": []}]}') $$,
  '42501', null,
  'RNF-11: il formatore non pubblica materiale di studio'
);
select pg_temp.logout();

-- ---------------------------------------------------------------------------
-- Avanzamento dello studente (RF-24)
-- ---------------------------------------------------------------------------
select pg_temp.login('00000000-0000-0000-0000-00000000a001');

select lives_ok(
  $$ insert into public.study_progress
       (participant_id, scenario_id, lesson_id, material_version, correct_answers, total_questions)
     values ('00000000-0000-0000-0000-00000000a001', 'scenario-test', 'l1', '1.0.0', 1, 2) $$,
  'RF-24: lo studente registra una lezione completata'
);

select lives_ok(
  $$ insert into public.study_progress
       (participant_id, scenario_id, lesson_id, material_version, correct_answers, total_questions)
     values ('00000000-0000-0000-0000-00000000a001', 'scenario-test', 'l1', '1.0.0', 2, 2)
     on conflict (participant_id, scenario_id, lesson_id)
     do update set correct_answers = excluded.correct_answers,
                   total_questions = excluded.total_questions,
                   material_version = excluded.material_version $$,
  'RF-24: ripetere la lezione aggiorna il risultato'
);

select is(
  (select correct_answers from public.study_progress
   where participant_id = '00000000-0000-0000-0000-00000000a001' and lesson_id = 'l1'),
  2,
  'RF-24: vale l''ultimo risultato'
);

select throws_ok(
  $$ insert into public.study_progress
       (participant_id, scenario_id, lesson_id, material_version, correct_answers, total_questions)
     values ('00000000-0000-0000-0000-00000000a001', 'scenario-test', 'l9', '1.0.0', 0, 0) $$,
  '23503', null,
  'Una lezione che non esiste non si registra'
);

select throws_ok(
  $$ insert into public.study_progress
       (participant_id, scenario_id, lesson_id, material_version, correct_answers, total_questions)
     values ('00000000-0000-0000-0000-00000000a001', 'scenario-test', 'l2', '1.0.0', 0, 3) $$,
  '23514', null,
  'Il numero di domande deve coincidere con quello della lezione'
);

select throws_ok(
  $$ insert into public.study_progress
       (participant_id, scenario_id, lesson_id, material_version, correct_answers, total_questions)
     values ('00000000-0000-0000-0000-00000000b001', 'scenario-test', 'l2', '1.0.0', 0, 0) $$,
  '42501', null,
  'RNF-11: uno studente non registra l''avanzamento di un altro'
);
select pg_temp.logout();

-- Lo studente B completa la lezione 2 (scrittura di sistema, per il test di lettura).
insert into public.study_progress
  (participant_id, scenario_id, lesson_id, material_version, correct_answers, total_questions)
values ('00000000-0000-0000-0000-00000000b001', 'scenario-test', 'l2', '1.0.0', 0, 0);

-- ---------------------------------------------------------------------------
-- Chi vede l'avanzamento (RF-26, RF-22)
-- ---------------------------------------------------------------------------
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select is(
  (select array_agg(participant_id::text) from public.study_progress),
  array['00000000-0000-0000-0000-00000000a001'],
  'RF-26: il formatore vede solo l''avanzamento dei propri studenti'
);
select throws_ok(
  $$ insert into public.study_progress
       (participant_id, scenario_id, lesson_id, material_version, correct_answers, total_questions)
     values ('00000000-0000-0000-0000-00000000a001', 'scenario-test', 'l2', '1.0.0', 0, 0) $$,
  '42501', null,
  'RNF-11: il formatore non scrive l''avanzamento al posto dello studente'
);
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is(
  (select count(*)::integer from public.study_progress),
  1,
  'RF-24: lo studente vede solo il proprio avanzamento'
);
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-00000000000a');
select is(
  (select count(*)::integer from public.study_progress),
  2,
  'RF-22: l''amministratore vede l''avanzamento di tutti'
);
select pg_temp.logout();

select * from finish();
rollback;
