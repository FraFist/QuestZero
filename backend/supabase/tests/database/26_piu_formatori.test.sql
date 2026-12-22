-- Test della migrazione 26: più formatori per classe.
-- Requisiti: RF-46, RF-22, RF-31, RF-44, RNF-11.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(28);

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

-- Una sessione per classe dello stesso studente.
insert into public.sessions (id, trainer_id, participant_id, scenario_id, class_id) values
  ('00000000-0000-0000-0000-000000005001', '00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-00000000a001', 'incendio-magazzino', '00000000-0000-0000-0000-00000000c001'),
  ('00000000-0000-0000-0000-000000005002', '00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-00000000a001', 'incendio-magazzino', '00000000-0000-0000-0000-00000000c002');

-- Prima di essere aggiunta, la collega non vede niente.
select pg_temp.login('00a2');
select is((select count(*)::int from public.classes where id = '00000000-0000-0000-0000-00000000c001'), 0, 'RF-22: prima la classe non si vede');
select throws_ok($$ insert into public.class_trainers (class_id, trainer_id) values ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-0000000000a2') $$, '42501', null,
  'RNF-11: nessuno si aggiunge da solo');
select pg_temp.logout();

-- Il formatore principale sceglie tra i colleghi del suo ente.
select pg_temp.login('00a1');
select results_eq($$ select display_name from public.class_trainer_candidates('00000000-0000-0000-0000-00000000c001') $$, $$ values ('Laura Conti'), ('Piero Sala') $$,
  'RF-46: si propongono solo i formatori dello stesso ente');
select lives_ok($$ insert into public.class_trainers (class_id, trainer_id) values ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-0000000000a2') $$, 'RF-46: aggiunge la collega');
select throws_ok($$ insert into public.class_trainers (class_id, trainer_id) values ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-0000000000b1') $$, '23514', null,
  'RF-46: un formatore di un altro ente non si aggiunge');
select throws_ok($$ insert into public.class_trainers (class_id, trainer_id) values ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-0000000000a1') $$, '23514', null,
  'Il principale non si aggiunge due volte');
select pg_temp.logout();

-- Cosa fa la collega nella classe condivisa.
select pg_temp.login('00a2');
select is((select count(*)::int from public.classes where id in ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-00000000c002')), 1, 'RF-46: vede solo la classe condivisa');
select lives_ok($$ insert into public.class_meetings (class_id, starts_at, place, kind) values ('00000000-0000-0000-0000-00000000c001', now() + interval '1 day', 'Aula 1', 'teoria') $$,
  'RF-46: aggiunge un incontro');
select lives_ok($$ insert into public.class_posts (class_id, kind, body) values ('00000000-0000-0000-0000-00000000c001', 'avviso', 'Ciao a tutti') $$, 'RF-46: scrive un annuncio');
select throws_ok($$ insert into public.class_posts (class_id, kind, body) values ('00000000-0000-0000-0000-00000000c002', 'avviso', 'No') $$, '42501', null,
  'RNF-11: non scrive nelle altre classi');
select results_eq($$ select id from public.sessions where id in ('00000000-0000-0000-0000-000000005001', '00000000-0000-0000-0000-000000005002') $$, $$ values ('00000000-0000-0000-0000-000000005001'::uuid) $$,
  'RF-46, RF-22: vede i risultati della classe condivisa, non le altre sessioni dello studente');
select ok(public.can_see_session('00000000-0000-0000-0000-000000005001') and not public.can_see_session('00000000-0000-0000-0000-000000005002'), 'Lo stesso per tentativi ed eventi');
select is((select string_agg(participant_code, ',') from public.profiles where id in ('00000000-0000-0000-0000-00000000a001', '00000000-0000-0000-0000-00000000a002')), 'TT-A001',
  'RF-22: vede solo gli studenti della classe condivisa');
select is((select display_name from public.profiles where id = '00000000-0000-0000-0000-0000000000a1'), 'Marco Riva', 'Legge il nome del formatore principale');

-- Cosa non fa.
update public.classes set archived_at = now() where id = '00000000-0000-0000-0000-00000000c001';
update public.sessions set status = 'closed' where id = '00000000-0000-0000-0000-000000005001';
delete from public.class_members where class_id = '00000000-0000-0000-0000-00000000c001';
delete from public.classes where id = '00000000-0000-0000-0000-00000000c001';
select throws_ok($$ insert into public.class_members (class_id, participant_id) values ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-00000000a002') $$, '42501', null,
  'La collega non iscrive studenti');
select throws_ok($$ insert into public.class_trainers (class_id, trainer_id) values ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-0000000000a3') $$, '42501', null,
  'La collega non aggiunge altri formatori');
select throws_ok($$ select * from public.create_pairing_code('00000000-0000-0000-0000-000000005001') $$, 'QZ404', null, 'La collega non genera codici per il visore');
select ok(not public.set_student_name('00000000-0000-0000-0000-00000000a001', 'X', 'Y'), 'La collega non cambia il nome dello studente');
select is((select count(*)::int from public.class_trainer_candidates('00000000-0000-0000-0000-00000000c001')), 0, 'e non vede l''elenco dei colleghi da aggiungere');
select pg_temp.logout();
select ok((select archived_at is null from public.classes where id = '00000000-0000-0000-0000-00000000c001'), 'RF-46: la collega non archivia né elimina la classe');
select is((select status::text from public.sessions where id = '00000000-0000-0000-0000-000000005001'), 'waiting', 'non chiude le sessioni');
select is((select count(*)::int from public.class_members where class_id = '00000000-0000-0000-0000-00000000c001'), 1, 'e non toglie studenti');

-- Lo studente vede entrambi, senza identificativi.
select pg_temp.login('a001');
select results_eq($$ select last_name, is_owner, person_id from public.class_people('00000000-0000-0000-0000-00000000c001') where kind = 'trainer' order by is_owner desc $$,
  $$ values ('Marco Riva', true, null::uuid), ('Laura Conti', false, null::uuid) $$, 'RF-44: lo studente vede tutti i formatori della classe');
select is((select display_name from public.profiles where id = '00000000-0000-0000-0000-0000000000a2'), 'Laura Conti', 'e il nome della collega negli annunci');
select is((select count(*)::int from public.class_trainers), 0, 'ma non legge la tabella dei legami');
select pg_temp.logout();

-- Chi cambia ente esce dalle classi condivise.
update public.profiles set organization_id = '00000000-0000-0000-0000-00000000e002' where id = '00000000-0000-0000-0000-0000000000a2';
select is((select count(*)::int from public.class_trainers where class_id = '00000000-0000-0000-0000-00000000c001'), 0, 'RF-36: cambiando ente si esce dalla classe');
update public.profiles set organization_id = '00000000-0000-0000-0000-00000000e001' where id = '00000000-0000-0000-0000-0000000000a2';
insert into public.class_trainers (class_id, trainer_id) values ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-0000000000a2');
select pg_temp.login('00a2');
delete from public.class_trainers where class_id = '00000000-0000-0000-0000-00000000c001';
select is((select count(*)::int from public.classes where id = '00000000-0000-0000-0000-00000000c001'), 0, 'La collega può uscire da sola e non vede più la classe');
select pg_temp.logout();
insert into public.class_trainers (class_id, trainer_id) values ('00000000-0000-0000-0000-00000000c001', '00000000-0000-0000-0000-0000000000a2');
select pg_temp.login('00a1');
delete from public.class_trainers where class_id = '00000000-0000-0000-0000-00000000c001';
select pg_temp.logout();
select is((select count(*)::int from public.class_trainers where class_id = '00000000-0000-0000-0000-00000000c001'), 0, 'Il principale toglie la collega');

select * from finish();
rollback;
