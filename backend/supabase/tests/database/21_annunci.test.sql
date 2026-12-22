-- Test delle migrazioni 21 e 28: annunci nella bacheca della classe.
-- Requisiti: RF-42, RF-41, RF-34, RF-22, RNF-11.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(22);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a1@test.local',   'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a002', 'stud.a2@test.local',   'authenticated', 'authenticated');
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null);
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'Q-A001', '00000000-0000-0000-0000-0000000000a1'),
  ('00000000-0000-0000-0000-00000000a002', 'participant', 'Q-A002', '00000000-0000-0000-0000-0000000000a1');
insert into public.scenarios (scenario_id, version, catalog) values
  ('scenario-test', '1.0.0', '{"scenarioId": "scenario-test", "scenarioVersion": "1.0.0", "name": "Prova",
    "objectives": [], "choices": [], "errors": [], "zones": [], "passCriteria": {}}');
insert into public.classes (id, trainer_id, name, scenario_id, archived_at) values
  ('00000000-0000-0000-0000-0000000c1a51', '00000000-0000-0000-0000-0000000000a1', 'Attiva', 'scenario-test', null),
  ('00000000-0000-0000-0000-0000000c1a52', '00000000-0000-0000-0000-0000000000a1', 'Archiviata', 'scenario-test', now());
insert into public.class_members (class_id, participant_id) values
  ('00000000-0000-0000-0000-0000000c1a51', '00000000-0000-0000-0000-00000000a001');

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

-- Il formatore della classe scrive.
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select lives_ok(
  $$ insert into public.class_posts (id, class_id, kind, body) values
       ('00000000-0000-0000-0000-00000000f001', '00000000-0000-0000-0000-0000000c1a51', 'avviso', 'Portate scarpe chiuse.') $$,
  'RF-42: il formatore pubblica un avviso nella sua classe'
);
select is((select author_id from public.class_posts where id = '00000000-0000-0000-0000-00000000f001'),
  '00000000-0000-0000-0000-0000000000a1'::uuid, 'L''autore è chi scrive');
select lives_ok(
  $$ insert into public.class_posts (id, class_id, kind, lesson_id) values
       ('00000000-0000-0000-0000-00000000f002', '00000000-0000-0000-0000-0000000c1a51', 'lezione', 'scegliere-estintore') $$,
  'RF-42: consiglia una lezione, anche senza messaggio'
);
select throws_ok(
  $$ insert into public.class_posts (class_id, kind) values ('00000000-0000-0000-0000-0000000c1a51', 'avviso') $$,
  '23514', null, 'Un avviso ha sempre un messaggio'
);
select throws_ok(
  $$ insert into public.class_posts (class_id, kind, body) values ('00000000-0000-0000-0000-0000000c1a51', 'avviso', ' Ciao') $$,
  '23514', null, 'Niente spazi ai lati del messaggio'
);
select throws_ok(
  $$ insert into public.class_posts (class_id, kind, body) values ('00000000-0000-0000-0000-0000000c1a52', 'avviso', 'Ciao') $$,
  '42501', null, 'In una classe archiviata non si scrivono annunci'
);

-- Nuovo incontro: incontro vero più annuncio.
select ok(
  public.create_meeting_post('00000000-0000-0000-0000-0000000c1a51', now() + interval '2 days', ' Aula 2 ', 'pratica', 'Portate il tesserino') is not null,
  'RF-42, RF-34: l''annuncio di un incontro crea anche l''incontro'
);
select is(
  (select m.place || '|' || m.note from public.class_posts p join public.class_meetings m on m.id = p.meeting_id
   where p.class_id = '00000000-0000-0000-0000-0000000c1a51' and p.kind = 'incontro'),
  'Aula 2|Portate il tesserino', 'L''incontro ha luogo e nota, senza spazi ai lati'
);
select throws_ok(
  $$ select public.create_meeting_post('00000000-0000-0000-0000-0000000c1a52', now() + interval '2 days', 'Aula 2', 'pratica', null) $$,
  '42501', null, 'Nella classe archiviata niente annuncio e niente incontro'
);
select pg_temp.logout();
select is((select count(*)::int from public.class_meetings where class_id = '00000000-0000-0000-0000-0000000c1a52'), 0,
  'Se l''annuncio non si salva, non resta nemmeno l''incontro');

-- Chi legge.
select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is((select count(*)::int from public.class_posts), 3, 'RF-42: lo studente iscritto legge gli annunci della classe');
select throws_ok(
  $$ insert into public.class_posts (class_id, kind, body) values ('00000000-0000-0000-0000-0000000c1a51', 'avviso', 'Ciao') $$,
  '42501', null, 'Lo studente non scrive annunci'
);
delete from public.class_posts;
select pg_temp.logout();
select is((select count(*)::int from public.class_posts where class_id = '00000000-0000-0000-0000-0000000c1a51'), 3, 'Lo studente non elimina annunci');

select pg_temp.login('00000000-0000-0000-0000-00000000a002');
select is((select count(*)::int from public.class_posts), 0, 'RF-22: chi non è iscritto non legge gli annunci');
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
select is((select count(*)::int from public.class_posts), 0, 'RF-22: un altro formatore non legge gli annunci');
select throws_ok(
  $$ insert into public.class_posts (class_id, kind, body) values ('00000000-0000-0000-0000-0000000c1a51', 'avviso', 'Ciao') $$,
  '42501', null, 'RF-22: un altro formatore non scrive nella classe'
);
select pg_temp.logout();

-- Eliminare.
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
delete from public.class_posts where kind = 'incontro';
select pg_temp.logout();
select is((select count(*)::int from public.class_meetings where class_id = '00000000-0000-0000-0000-0000000c1a51'), 0,
  'Eliminando l''annuncio di un incontro si elimina anche l''incontro');

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select public.create_meeting_post('00000000-0000-0000-0000-0000000c1a51', now() + interval '3 days', 'Aula 3', 'teoria', null);
delete from public.class_meetings where class_id = '00000000-0000-0000-0000-0000000c1a51';
select pg_temp.logout();
select is((select count(*)::int from public.class_posts where kind = 'incontro'), 0,
  'Eliminando l''incontro dal Calendario sparisce il suo annuncio');

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select throws_ok(
  $$ update public.class_posts set body = 'Cambiato' where id = '00000000-0000-0000-0000-00000000f001' $$,
  '42501', null, 'Gli annunci non si modificano'
);

-- Migrazione 28: l'annuncio segue l'incontro spostato in un'altra classe (P-18).
select pg_temp.logout();
insert into public.classes (id, trainer_id, name, scenario_id) values
  ('00000000-0000-0000-0000-0000000c1a53', '00000000-0000-0000-0000-0000000000a1', 'Seconda', 'scenario-test'),
  ('00000000-0000-0000-0000-0000000c1b51', '00000000-0000-0000-0000-0000000000b1', 'Di un altro', 'scenario-test');
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select public.create_meeting_post('00000000-0000-0000-0000-0000000c1a51', now() + interval '3 days', 'Aula 5', 'teoria', null);
select lives_ok(
  $$ update public.class_meetings set class_id = '00000000-0000-0000-0000-0000000c1a53' where place = 'Aula 5' $$,
  'RF-41: un incontro con un annuncio si sposta in un''altra classe'
);
select is(
  (select p.class_id from public.class_posts p join public.class_meetings m on m.id = p.meeting_id where m.place = 'Aula 5'),
  '00000000-0000-0000-0000-0000000c1a53'::uuid, 'RF-42: l''annuncio segue l''incontro nella nuova classe');
select throws_ok(
  $$ update public.class_meetings set class_id = '00000000-0000-0000-0000-0000000c1b51' where place = 'Aula 5' $$,
  '42501', null, 'RF-22: non si sposta nella classe di un altro formatore'
);
select pg_temp.logout();

select * from finish();
rollback;
