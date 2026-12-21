-- Test della migrazione 22: immagini del banner e del profilo.
-- Requisiti: RF-31, RF-22, RNF-11.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(17);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a1@test.local',   'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a002', 'stud.a2@test.local',   'authenticated', 'authenticated');
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null);
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'I-A001', '00000000-0000-0000-0000-0000000000a1'),
  ('00000000-0000-0000-0000-00000000a002', 'participant', 'I-A002', '00000000-0000-0000-0000-0000000000a1');
insert into public.scenarios (scenario_id, version, catalog) values
  ('scenario-test', '1.0.0', '{"scenarioId": "scenario-test", "scenarioVersion": "1.0.0", "name": "Prova",
    "objectives": [], "choices": [], "errors": [], "zones": [], "passCriteria": {}}');
insert into public.classes (id, trainer_id, name, scenario_id) values
  ('00000000-0000-0000-0000-0000000c1a71', '00000000-0000-0000-0000-0000000000a1', 'Con foto', 'scenario-test');
insert into public.class_members (class_id, participant_id) values
  ('00000000-0000-0000-0000-0000000c1a71', '00000000-0000-0000-0000-00000000a001');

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

select ok((select not public from storage.buckets where id = 'copertine'), 'Lo spazio delle copertine è privato');
select is((select file_size_limit from storage.buckets where id = 'profili'), 5242880::bigint, 'Immagini del profilo fino a 5 MB');

-- Copertine: carica il formatore della classe.
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select lives_ok(
  $$ insert into storage.objects (bucket_id, name) values ('copertine', '00000000-0000-0000-0000-0000000c1a71/foto.webp') $$,
  'RF-31: il formatore carica l''immagine della sua classe'
);
select lives_ok(
  $$ update public.classes set cover_image = '00000000-0000-0000-0000-0000000c1a71/foto.webp', cover_position = 30
     where id = '00000000-0000-0000-0000-0000000c1a71' $$,
  'e la mette nel banner, spostata in alto'
);
select throws_ok(
  $$ update public.classes set cover_image = '00000000-0000-0000-0000-0000000c1a99/altra.webp'
     where id = '00000000-0000-0000-0000-0000000c1a71' $$,
  '23514', null, 'Il banner usa solo file della propria cartella'
);
select throws_ok(
  $$ update public.classes set cover_position = 101 where id = '00000000-0000-0000-0000-0000000c1a71' $$,
  '23514', null, 'Posizione da 0 a 100'
);
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
select throws_ok(
  $$ insert into storage.objects (bucket_id, name) values ('copertine', '00000000-0000-0000-0000-0000000c1a71/intruso.webp') $$,
  '42501', null, 'RF-22: un altro formatore non carica immagini nella classe'
);
select is((select count(*)::int from storage.objects where bucket_id = 'copertine'), 0,
  'RF-22: un altro formatore non vede le immagini della classe');
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is((select count(*)::int from storage.objects where bucket_id = 'copertine'), 1, 'Lo studente iscritto vede l''immagine del banner');
select throws_ok(
  $$ insert into storage.objects (bucket_id, name) values ('copertine', '00000000-0000-0000-0000-0000000c1a71/stud.webp') $$,
  '42501', null, 'Lo studente non carica immagini nel banner'
);
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-00000000a002');
select is((select count(*)::int from storage.objects where bucket_id = 'copertine'), 0, 'Chi non è iscritto non la vede');
select pg_temp.logout();

-- Profili: ognuno la propria.
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select lives_ok(
  $$ insert into storage.objects (bucket_id, name) values ('profili', '00000000-0000-0000-0000-0000000000a1/io.webp') $$,
  'Il formatore carica la propria immagine del profilo'
);
select ok(public.set_my_avatar('00000000-0000-0000-0000-0000000000a1/io.webp'), 'e la mette nel profilo');
select throws_ok(
  $$ select public.set_my_avatar('00000000-0000-0000-0000-0000000000b1/altro.webp') $$,
  '23514', null, 'Solo file della propria cartella'
);
select throws_ok(
  $$ insert into storage.objects (bucket_id, name) values ('profili', '00000000-0000-0000-0000-0000000000b1/x.webp') $$,
  '42501', null, 'RF-22: niente immagini nella cartella di un altro'
);
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
select is((select count(*)::int from storage.objects where bucket_id = 'profili'), 0, 'RF-22: un altro formatore non vede l''immagine del profilo');
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select ok(not public.set_my_avatar(null), 'Lo studente non usa questa funzione');
select pg_temp.logout();

select * from finish();
rollback;
