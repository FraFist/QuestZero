-- Test della migrazione 25: descrizione ed email di contatto del formatore.
-- Requisiti: RF-45, RF-44, RNF-11.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(11);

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

select pg_temp.login('00a1');
select ok(public.set_my_contacts('  Formatore da dodici anni. ', 'marco@esempio.it'), 'RF-45: il formatore scrive descrizione ed email');
select is((select bio || '|' || contact_email from public.profiles where id = '00000000-0000-0000-0000-0000000000a1'), 'Formatore da dodici anni.|marco@esempio.it',
  'Si rileggono, senza spazi ai lati');
select throws_ok($$ select public.set_my_contacts('', 'non-email') $$, '23514', null, 'Un''email scritta male non si salva');
select throws_ok($$ select public.set_my_contacts(repeat('a', 281), '') $$, '23514', null, 'Descrizione fino a 280 caratteri');
select pg_temp.logout();

select pg_temp.login('a001');
select results_eq(
  $$ select last_name, bio, contact_email, organization from public.class_people('00000000-0000-0000-0000-00000000c001') order by kind desc $$,
  $$ values ('Marco Riva', 'Formatore da dodici anni.', 'marco@esempio.it', 'Ente di prova uno'), ('Bianco', null, null, null) $$,
  'RF-45: lo studente vede i contatti del suo formatore');
select ok(not public.set_my_contacts('Ciao', ''), 'Lo studente non ha contatti da scrivere');
select pg_temp.logout();
select pg_temp.login('00b1');
select is((select count(*)::int from public.profiles where id = '00000000-0000-0000-0000-0000000000a1'), 0, 'RNF-11: un formatore estraneo non li vede');
select pg_temp.logout();

select pg_temp.login('00a1');
select ok(public.set_my_contacts('', '  '), 'Si possono togliere');
select pg_temp.logout();
select ok((select bio is null and contact_email is null from public.profiles where id = '00000000-0000-0000-0000-0000000000a1'), 'e non resta niente');
select throws_ok($$ update public.profiles set contact_email = 'giulia@esempio.it' where id = '00000000-0000-0000-0000-00000000a001' $$, '23514', null,
  'RNF-19: l''email di uno studente non si può salvare nel profilo');
set local role anon;
select throws_ok($$ select public.set_my_contacts('A', '') $$, '42501', null, 'Senza login la funzione non si usa');
reset role;

select * from finish();
rollback;
