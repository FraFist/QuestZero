-- Test della migrazione 23: lo studente vede il nome del suo formatore e cambia il proprio nome.
-- Requisiti: RF-20, RF-22, RF-31, RF-42, RNF-11.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(10);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000a2', 'trainer.a2@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a@test.local',    'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a002', 'stud.a2@test.local',   'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000b001', 'stud.b@test.local',    'authenticated', 'authenticated');

insert into public.profiles (id, role, participant_code, trainer_id, display_name) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null, 'Marco Riva'),
  ('00000000-0000-0000-0000-0000000000a2', 'trainer', null, null, 'Laura Conti'),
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

-- Lo studente vede il formatore della sua classe, non quello di altre classi né i compagni.
select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is((select display_name from public.profiles where id = '00000000-0000-0000-0000-0000000000a1'), 'Marco Riva',
  'RF-31: lo studente legge il nome del formatore della sua classe');
select is((select count(*)::int from public.profiles where id = '00000000-0000-0000-0000-0000000000b1'), 0,
  'RNF-11: non legge i formatori delle classi non sue');
select is((select count(*)::int from public.profiles where id = '00000000-0000-0000-0000-00000000a002'), 0,
  'RNF-11: non legge il profilo dei compagni di classe');
select is((select count(*)::int from public.profiles where id = '00000000-0000-0000-0000-0000000000a2'), 0,
  'Un altro formatore che non scrive nella sua classe resta nascosto');
select pg_temp.logout();

-- Chi scrive un annuncio nella bacheca della sua classe diventa leggibile (RF-42).
insert into public.class_posts (class_id, author_id, kind, body) values
  ('00000000-0000-0000-0000-00000000c0a1', '00000000-0000-0000-0000-0000000000a2', 'avviso', 'Ciao a tutti');
select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is((select display_name from public.profiles where id = '00000000-0000-0000-0000-0000000000a2'), 'Laura Conti',
  'RF-42: lo studente legge il nome di chi scrive nella sua bacheca');
select pg_temp.logout();

-- Lo studente cambia il proprio nome, solo il proprio, e niente altro del profilo.
select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select ok(public.set_my_name(' Giulia ', 'Bianchi'), 'RF-20: lo studente cambia il proprio nome');
select throws_ok($$ select public.set_my_name('Giulia', '') $$, '23514', null, 'Servono sia il nome sia il cognome');
select pg_temp.logout();
select is((select concat_ws('|', first_name, last_name, participant_code, trainer_id::text) from public.profiles
           where id = '00000000-0000-0000-0000-00000000a001'),
  'Giulia|Bianchi|M-A001|00000000-0000-0000-0000-0000000000a1',
  'Codice e formatore restano gli stessi');
select is((select concat_ws('|', first_name, last_name) from public.profiles where id = '00000000-0000-0000-0000-00000000a002'),
  'Luca|Verdi', 'Il nome dei compagni non cambia');

set local role anon;
select throws_ok($$ select public.is_staff_of_my_classes('00000000-0000-0000-0000-0000000000a1') $$, '42501', null,
  'Senza login la funzione non si usa');
reset role;

select * from finish();
rollback;
