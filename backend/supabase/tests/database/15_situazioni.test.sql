-- Test della migrazione 15: situazione scelta dal formatore, variante scelta dal visore.
-- Requisiti: RF-37, RF-39, RNF-14; contratto docs/eventi-xapi.md 0.9 ("Avvio sul visore",
-- scenario.started, "situations" nel catalogo).
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(23);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a@test.local',    'authenticated', 'authenticated');
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null);
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'P-A001', '00000000-0000-0000-0000-0000000000a1');

-- Il test non dipende dai dati di seed.sql.
delete from public.privacy_acceptances;
delete from public.privacy_notices;
delete from public.study_progress;
delete from public.scenarios;
insert into public.privacy_notices (version, content) values ('2026-12-01', 'Informativa di prova');

create function pg_temp.catalogo(p_id text, p_variants jsonb) returns jsonb language sql as $$
  select jsonb_build_object('scenarioId', p_id, 'scenarioVersion', '1.0.0',
    'name', 'Scenario ' || p_id, 'objectives', '[]'::jsonb, 'choices', '[]'::jsonb,
    'errors', '[]'::jsonb, 'zones', '[]'::jsonb, 'passCriteria', '{}'::jsonb)
    || case when p_variants is null then '{}'::jsonb else jsonb_build_object('situations', p_variants) end;
$$;

-- ---------------------------------------------------------------------------
-- Catalogo: "situations" facoltativo, con forma controllata
-- ---------------------------------------------------------------------------
select lives_ok(
  $$ insert into public.scenarios (scenario_id, version, catalog) values
     ('scenario-prova', '1.0.0', pg_temp.catalogo('scenario-prova',
       '[{"id": "ciabatta-imballaggi", "label": "Ciabatta sovraccarica"},
         {"id": "quadro-elettrico", "label": "Quadro elettrico in fiamme", "description": "x"}]')) $$,
  'RF-37: un catalogo con le situazioni si pubblica'
);
select lives_ok(
  $$ insert into public.scenarios (scenario_id, version, catalog) values
     ('senza-situazioni', '1.0.0', pg_temp.catalogo('senza-situazioni', null)) $$,
  'RNF-14: un catalogo senza situazioni resta valido'
);
select throws_ok(
  $$ insert into public.scenarios (scenario_id, version, catalog) values
     ('sbagliato', '1.0.0', pg_temp.catalogo('sbagliato', '[{"id": "Presa Elettrica", "label": "x"}]')) $$,
  '23514', null,
  'RF-37: un id di situazione fuori formato è rifiutato'
);
select throws_ok(
  $$ insert into public.scenarios (scenario_id, version, catalog) values
     ('doppio', '1.0.0', pg_temp.catalogo('doppio',
       '[{"id": "presa", "label": "a"}, {"id": "presa", "label": "b"}]')) $$,
  '23514', null,
  'RF-37: due situazioni con lo stesso id sono rifiutate'
);
select throws_ok(
  $$ insert into public.scenarios (scenario_id, version, catalog) values
     ('senza-etichetta', '1.0.0', pg_temp.catalogo('senza-etichetta', '[{"id": "presa"}]')) $$,
  '23514', null,
  'RF-37: una situazione senza etichetta è rifiutata'
);

-- ---------------------------------------------------------------------------
-- Sessione: il formatore sceglie la situazione
-- ---------------------------------------------------------------------------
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
select lives_ok(
  $$ insert into public.sessions (id, participant_id, trainer_id, scenario_id, situation_id)
     values ('00000000-0000-0000-0000-000000005001', '00000000-0000-0000-0000-00000000a001',
             '00000000-0000-0000-0000-0000000000a1', 'scenario-prova', 'ciabatta-imballaggi') $$,
  'RF-37: il formatore crea una sessione con una situazione precisa'
);
select lives_ok(
  $$ insert into public.sessions (id, participant_id, trainer_id, scenario_id)
     values ('00000000-0000-0000-0000-000000005002', '00000000-0000-0000-0000-00000000a001',
             '00000000-0000-0000-0000-0000000000a1', 'scenario-prova') $$,
  'RF-37: il formatore crea una sessione "Casuale"'
);
select ok(
  (select situation_random and situation_id in ('ciabatta-imballaggi', 'quadro-elettrico')
   from public.sessions where id = '00000000-0000-0000-0000-000000005002'),
  'RF-37: con "Casuale" il database estrae subito una situazione del catalogo'
);
select ok(
  (select not situation_random from public.sessions where id = '00000000-0000-0000-0000-000000005001'),
  'RF-37: una situazione scelta a mano non è segnata come casuale'
);
select throws_ok(
  $$ insert into public.sessions (participant_id, trainer_id, scenario_id, situation_id)
     values ('00000000-0000-0000-0000-00000000a001', '00000000-0000-0000-0000-0000000000a1',
             'scenario-prova', 'bancale-in-fiamme') $$,
  '23503', null,
  'RF-37: una situazione che non è nel catalogo è rifiutata'
);
select throws_ok(
  $$ insert into public.sessions (participant_id, trainer_id, scenario_id, situation_id)
     values ('00000000-0000-0000-0000-00000000a001', '00000000-0000-0000-0000-0000000000a1',
             'senza-situazioni', 'ciabatta-imballaggi') $$,
  '23503', null,
  'RF-37: la situazione deve essere dello stesso scenario'
);
select throws_ok(
  $$ update public.sessions set situation_id = 'quadro-elettrico'
     where id = '00000000-0000-0000-0000-000000005001' $$,
  '42501', null,
  'RF-37: il formatore non cambia la situazione dopo la creazione'
);
insert into appunti select 'codice1', pairing_code
  from public.create_pairing_code('00000000-0000-0000-0000-000000005001');
insert into appunti select 'codice2', pairing_code
  from public.create_pairing_code('00000000-0000-0000-0000-000000005002');
select pg_temp.logout();

select throws_ok(
  $$ update public.sessions set situation_id = 'quadro-elettrico'
     where id = '00000000-0000-0000-0000-000000005001' $$,
  '23514', null,
  'RF-37: la situazione non si cambia nemmeno dal backend'
);

-- ---------------------------------------------------------------------------
-- Abbinamento: il visore riceve la situazione e la numerazione già usata
-- ---------------------------------------------------------------------------
insert into appunti select 'risposta1', public.pair_device(valore)::text from appunti where nome = 'codice1';
insert into appunti select 'risposta2', public.pair_device(valore)::text from appunti where nome = 'codice2';

select is(
  (select valore::jsonb ->> 'situationId' from appunti where nome = 'risposta1'),
  'ciabatta-imballaggi',
  'RF-37: il visore riceve la situazione scelta'
);
select is(
  (select valore::jsonb ->> 'situationId' from appunti where nome = 'risposta2'),
  (select situation_id from public.sessions where id = '00000000-0000-0000-0000-000000005002'),
  'RF-37: con "Casuale" il visore riceve la situazione estratta'
);
select is(
  (select array[(valore::jsonb ->> 'lastSeq')::int, (valore::jsonb ->> 'lastAttemptNumber')::int]
   from appunti where nome = 'risposta1'),
  array[0, 0],
  'sessione nuova: lastSeq e lastAttemptNumber valgono 0'
);

-- Il visore gioca un tentativo nella variante "banco-2" e manda 2 eventi.
select public.ingest_events('00000000-0000-0000-0000-000000005001', jsonb_build_array(
  jsonb_build_object('event', jsonb_build_object(
    'schemaVersion', 1, 'eventId', '00000000-0000-0000-0000-0000000e0001',
    'sessionId', '00000000-0000-0000-0000-000000005001',
    'attemptId', '00000000-0000-0000-0000-00000000a7a1', 'seq', 1, 'type', 'scenario.started',
    'timestamp', '2026-12-18T10:00:00Z', 'scenarioId', 'scenario-prova', 'scenarioVersion', '1.0.0',
    'payload', '{"attemptNumber": 1, "situationId": "ciabatta-imballaggi", "variantId": "banco-2"}'::jsonb)),
  jsonb_build_object('event', jsonb_build_object(
    'schemaVersion', 1, 'eventId', '00000000-0000-0000-0000-0000000e0002',
    'sessionId', '00000000-0000-0000-0000-000000005001',
    'attemptId', '00000000-0000-0000-0000-00000000a7a1', 'seq', 2, 'type', 'choice.made',
    'timestamp', '2026-12-18T10:00:10Z', 'scenarioId', 'scenario-prova', 'scenarioVersion', '1.0.0',
    'payload', '{"choiceId": "c", "optionId": "o", "correct": true, "pointsAwarded": 5, "pointsTotal": 5}'::jsonb))));

select is(
  (select array[situation_id, variant_id] from public.attempts
   where id = '00000000-0000-0000-0000-00000000a7a1'),
  array['ciabatta-imballaggi', 'banco-2'],
  'RF-37: il tentativo registra situazione e variante giocate'
);

-- Il formatore genera un nuovo codice e la sessione continua su un altro visore.
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
insert into appunti select 'codice3', pairing_code
  from public.create_pairing_code('00000000-0000-0000-0000-000000005001');
select pg_temp.logout();
insert into appunti select 'risposta3', public.pair_device(valore)::text from appunti where nome = 'codice3';

select is(
  (select array[(valore::jsonb ->> 'lastSeq')::int, (valore::jsonb ->> 'lastAttemptNumber')::int]
   from appunti where nome = 'risposta3'),
  array[2, 1],
  'nuovo abbinamento: il visore riparte dall''ultimo seq e dall''ultimo tentativo salvati'
);

-- ---------------------------------------------------------------------------
-- Corso della classe: situazioni previste dai moduli VR (RF-39)
-- ---------------------------------------------------------------------------
delete from public.courses;
insert into public.study_materials (scenario_id, version, content) values (
  'scenario-prova', '1.0.0',
  '{"scenarioId": "scenario-prova", "version": "1.0.0", "title": "Materiale di prova",
    "lessons": [{"id": "l1", "title": "Uno", "phase": "prima", "sections": []}]}');
insert into public.courses (course_id, version, content) values ('corso-prova', '1.0.0', jsonb_build_object(
  'courseId', 'corso-prova', 'version', '1.0.0', 'title', 'Corso di prova', 'level', 1,
  'scenarioId', 'scenario-prova', 'lessons', '[{"id": "l1", "phase": "prima"}]'::jsonb,
  'vrModules', '[{"label": "Tutorial"},
                 {"label": "Emergenza", "scenarioId": "scenario-prova", "situations": ["quadro-elettrico"]}]'::jsonb));
insert into public.courses (course_id, version, content) values ('corso-libero', '1.0.0', jsonb_build_object(
  'courseId', 'corso-libero', 'version', '1.0.0', 'title', 'Corso senza limiti', 'level', 2,
  'scenarioId', 'scenario-prova', 'lessons', '[{"id": "l1", "phase": "prima"}]'::jsonb,
  'vrModules', '[{"label": "Emergenza", "scenarioId": "scenario-prova"}]'::jsonb));

select is(
  public.course_situations('corso-prova', 'scenario-prova'),
  array['quadro-elettrico'],
  'RF-39: il corso dice quali situazioni prevede il suo modulo VR'
);
select is(
  public.course_situations('corso-libero', 'scenario-prova'),
  null,
  'RF-39: un corso che non elenca situazioni non le limita'
);

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
insert into public.classes (id, trainer_id, name, scenario_id, course_id) values
  ('00000000-0000-0000-0000-00000000c1a5', '00000000-0000-0000-0000-0000000000a1', 'Classe limitata', 'scenario-prova', 'corso-prova'),
  ('00000000-0000-0000-0000-00000000c1a6', '00000000-0000-0000-0000-0000000000a1', 'Classe libera', 'scenario-prova', 'corso-libero');
select pg_temp.logout();
insert into public.class_members (class_id, participant_id) values
  ('00000000-0000-0000-0000-00000000c1a5', '00000000-0000-0000-0000-00000000a001'),
  ('00000000-0000-0000-0000-00000000c1a6', '00000000-0000-0000-0000-00000000a001');
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');

-- 10 sessioni "Casuale" nella classe: devono uscire tutte con la sola situazione del corso.
insert into public.sessions (participant_id, trainer_id, scenario_id, class_id)
select '00000000-0000-0000-0000-00000000a001', '00000000-0000-0000-0000-0000000000a1',
       'scenario-prova', '00000000-0000-0000-0000-00000000c1a5'
from generate_series(1, 10);
select is(
  (select array_agg(distinct situation_id) from public.sessions
   where class_id = '00000000-0000-0000-0000-00000000c1a5'),
  array['quadro-elettrico'],
  'RF-39: "Casuale" estrae solo tra le situazioni del corso della classe'
);
select throws_ok(
  $$ insert into public.sessions (participant_id, trainer_id, scenario_id, class_id, situation_id)
     values ('00000000-0000-0000-0000-00000000a001', '00000000-0000-0000-0000-0000000000a1',
             'scenario-prova', '00000000-0000-0000-0000-00000000c1a5', 'ciabatta-imballaggi') $$,
  '23514', null,
  'RF-39: una situazione che il corso della classe non prevede è rifiutata'
);
select lives_ok(
  $$ insert into public.sessions (participant_id, trainer_id, scenario_id, class_id, situation_id)
     values ('00000000-0000-0000-0000-00000000a001', '00000000-0000-0000-0000-0000000000a1',
             'scenario-prova', '00000000-0000-0000-0000-00000000c1a6', 'ciabatta-imballaggi') $$,
  'RF-39: con un corso che non limita, ogni situazione del catalogo è ammessa'
);
select pg_temp.logout();

select * from finish();
rollback;
