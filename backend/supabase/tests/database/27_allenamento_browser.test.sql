-- Test della migrazione 27: allenamento nel browser.
-- Requisiti: RF-47, RF-8, RF-22, RNF-11, RNF-14.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(8);

insert into public.organizations (id, name) values
  ('00000000-0000-0000-0000-00000000e001', 'Ente di prova uno'),
  ('00000000-0000-0000-0000-00000000e002', 'Ente di prova due');
insert into auth.users (id, email, aud, role) select id::uuid, mail, 'authenticated', 'authenticated' from (values
  ('00000000-0000-0000-0000-0000000000a1', 'a1@test.local'),
  ('00000000-0000-0000-0000-0000000000a2', 'a2@test.local'),
  ('00000000-0000-0000-0000-0000000000a3', 'a3@test.local'),
  ('00000000-0000-0000-0000-0000000000b1', 'b1@test.local'),
  ('00000000-0000-0000-0000-00000000ad01', 'ad@test.local'),
  ('00000000-0000-0000-0000-00000000a001', 's1@test.local'),
  ('00000000-0000-0000-0000-00000000a002', 's2@test.local')) v(id, mail);
insert into public.profiles (id, role, display_name, organization_id) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', 'Marco Riva', '00000000-0000-0000-0000-00000000e001'),
  ('00000000-0000-0000-0000-0000000000a2', 'trainer', 'Laura Conti', '00000000-0000-0000-0000-00000000e001'),
  ('00000000-0000-0000-0000-0000000000a3', 'trainer', 'Piero Sala', '00000000-0000-0000-0000-00000000e001'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', 'Lucia Ferri', '00000000-0000-0000-0000-00000000e002'),
  ('00000000-0000-0000-0000-00000000ad01', 'admin', 'Admin', null);
insert into public.profiles (id, role, participant_code, trainer_id, first_name, last_name) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'TT-A001', '00000000-0000-0000-0000-0000000000a1', 'Giulia', 'Bianco'),
  ('00000000-0000-0000-0000-00000000a002', 'participant', 'TT-A002', '00000000-0000-0000-0000-0000000000a1', 'Luca', 'Verdi');
insert into public.classes (id, trainer_id, name, scenario_id) values
  ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-0000000000a1', 'Condivisa', 'incendio-magazzino'),
  ('00000000-0000-0000-0000-00000000c002', '00000000-0000-0000-0000-0000000000a1', 'Solo di Marco', 'incendio-magazzino');
insert into public.class_members (class_id, participant_id) values
  ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-00000000a001'),
  ('00000000-0000-0000-0000-00000000c002', '00000000-0000-0000-0000-00000000a001'),
  ('00000000-0000-0000-0000-00000000c002', '00000000-0000-0000-0000-00000000a002');

create function pg_temp.login(user_id text) returns void language plpgsql as $$
begin
  perform set_config('role', 'authenticated', true);
  perform set_config('request.jwt.claims',
    json_build_object('sub', '00000000-0000-0000-0000-00000000' || user_id, 'role', 'authenticated')::text, true);
end;
$$;
create function pg_temp.logout() returns void language plpgsql as $$
begin
  perform set_config('role', 'postgres', true);
  perform set_config('request.jwt.claims', '', true);
end;
$$;

delete from public.browser_builds;
select is((select browser_training from public.classes where id = '00000000-0000-0000-0000-00000000c001'), false, 'RF-47: all''inizio è spento');
select pg_temp.login('00a1');
select throws_ok($$ insert into public.browser_builds (scenario_id, url) values ('incendio-magazzino', 'https://esempio.it/x') $$, '42501', null,
  'RNF-11: solo l''amministratore pubblica la versione browser');
select pg_temp.logout();
select pg_temp.login('ad01');
select lives_ok($$ insert into public.browser_builds (scenario_id, url) values ('incendio-magazzino', 'https://esempio.it/gioco') $$,
  'RNF-14: la versione browser si pubblica come dato');
select throws_ok($$ update public.browser_builds set url = 'javascript:alert(1)' $$, '23514', null, 'Solo indirizzi https');
select pg_temp.logout();

select pg_temp.login('a001');
select is((select count(*)::int from public.browser_builds), 0, 'RF-47: da spento lo studente non lo vede');
select pg_temp.logout();
select pg_temp.login('00a2');
update public.classes set browser_training = true where id = '00000000-0000-0000-0000-00000000c001';
select pg_temp.logout();
select is((select browser_training from public.classes where id = '00000000-0000-0000-0000-00000000c001'), false, 'RF-22: un altro formatore non lo accende');
select pg_temp.login('00a1');
update public.classes set browser_training = true where id = '00000000-0000-0000-0000-00000000c001';
select pg_temp.logout();
select pg_temp.login('a001');
select is((select url from public.browser_builds), 'https://esempio.it/gioco', 'RF-47: da acceso lo studente della classe lo apre');
select pg_temp.logout();
select pg_temp.login('a002');
select is((select count(*)::int from public.browser_builds), 0, 'RF-47: chi non è in quella classe no');
select pg_temp.logout();

select * from finish();
rollback;
