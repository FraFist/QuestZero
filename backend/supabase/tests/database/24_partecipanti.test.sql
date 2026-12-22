-- Test della migrazione 24: lo studente vede i nomi di chi è nella sua classe, niente altro.
-- Requisiti: RF-31, RNF-11, RNF-19.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(7);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a@test.local',    'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a002', 'stud.a2@test.local',   'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000b001', 'stud.b@test.local',    'authenticated', 'authenticated');

insert into public.profiles (id, role, participant_code, trainer_id, display_name) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null, 'Marco Riva'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null, 'Lucia Ferri');
insert into public.profiles (id, role, participant_code, trainer_id, first_name, last_name) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'M-A001', '00000000-0000-0000-0000-0000000000a1', 'Giulia', 'Bianco'),
  ('00000000-0000-0000-0000-00000000a002', 'participant', 'M-A002', '00000000-0000-0000-0000-0000000000a1', 'Luca', 'Verdi'),
  ('00000000-0000-0000-0000-00000000b001', 'participant', 'M-B001', '00000000-0000-0000-0000-0000000000b1', 'Sara', 'Neri');

insert into public.classes (id, trainer_id, name, scenario_id) values
  ('00000000-0000-0000-0000-00000000c0a1', '00000000-0000-0000-0000-0000000000a1', 'Classe A', 'incendio-magazzino'),
  ('00000000-0000-0000-0000-00000000c0b1', '00000000-0000-0000-0000-0000000000b1', 'Classe B', 'incendio-magazzino');
insert into public.class_members (class_id, participant_id) values
  ('00000000-0000-0000-0000-00000000c0a1', '00000000-0000-0000-0000-00000000a001'),
  ('00000000-0000-0000-0000-00000000c0a1', '00000000-0000-0000-0000-00000000a002'),
  ('00000000-0000-0000-0000-00000000c0b1', '00000000-0000-0000-0000-00000000b001');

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

select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select results_eq(
  $$ select kind, coalesce(first_name, ''), last_name, is_me from public.class_people('00000000-0000-0000-0000-00000000c0a1') order by kind desc, last_name $$,
  $$ values ('trainer', '', 'Marco Riva', false), ('student', 'Giulia', 'Bianco', true), ('student', 'Luca', 'Verdi', false) $$,
  'RF-31: lo studente vede il formatore e i compagni della sua classe, e si riconosce'
);
select is((select count(*)::int from public.class_people('00000000-0000-0000-0000-00000000c0b1')), 0,
  'RNF-11: non vede chi è in una classe non sua');
select is((select count(*)::int from public.profiles where id = '00000000-0000-0000-0000-00000000a002'), 0,
  'RNF-11: il profilo del compagno (con il codice) resta chiuso');
select pg_temp.logout();

-- La funzione restituisce solo tipo, nome, cognome e "sei tu": niente codici né risultati.
select is(
  (select array_to_string(proargnames, ',') from pg_proc where proname = 'class_people'),
  'p_class_id,kind,first_name,last_name,is_me,bio,contact_email,organization,person_id,is_owner',
  'RNF-19: solo nomi, mai il codice né i risultati'
);

-- Il formatore della classe vede lo stesso elenco; un altro formatore no.
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select is((select count(*)::int from public.class_people('00000000-0000-0000-0000-00000000c0a1')), 3,
  'Il formatore vede chi c''è nella sua classe');
select pg_temp.logout();
select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
select is((select count(*)::int from public.class_people('00000000-0000-0000-0000-00000000c0a1')), 0,
  'RNF-11: un altro formatore non vede la classe');
select pg_temp.logout();

set local role anon;
select throws_ok($$ select * from public.class_people('00000000-0000-0000-0000-00000000c0a1') $$, '42501', null,
  'Senza login la funzione non si usa');
reset role;

select * from finish();
rollback;
