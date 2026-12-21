-- Test della migrazione 17: nome e cognome degli studenti.
-- Requisiti: RF-20, RF-22, RNF-19.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(16);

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
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'N-A001', '00000000-0000-0000-0000-0000000000a1'),
  ('00000000-0000-0000-0000-00000000b001', 'participant', 'N-B001', '00000000-0000-0000-0000-0000000000b1');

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

create function pg_temp.name_of(student uuid) returns text language sql as $$
  select coalesce(first_name || ' ' || last_name, '(nessuno)') from public.profiles where id = student;
$$;

select has_column('public', 'profiles', 'first_name', 'RF-20: gli studenti possono avere un nome');
select has_column('public', 'profiles', 'last_name', 'RF-20: gli studenti possono avere un cognome');

-- Regole sui dati.
select throws_ok(
  $$ update public.profiles set first_name = 'Anna' where id = '00000000-0000-0000-0000-00000000a001' $$,
  '23514', null, 'Nome e cognome vanno insieme'
);
select throws_ok(
  $$ update public.profiles set first_name = ' Anna', last_name = 'Neri' where id = '00000000-0000-0000-0000-00000000a001' $$,
  '23514', null, 'Niente spazi ai lati del nome'
);
-- Dalla migrazione 20 anche formatori e amministratori hanno nome e cognome (test 20).
select throws_ok(
  $$ update public.profiles set first_name = 'Anna', last_name = null where id = '00000000-0000-0000-0000-0000000000a1' $$,
  '23514', null, 'Anche per il formatore nome e cognome vanno insieme'
);

-- Il formatore scrive il nome del proprio studente, con gli spazi tolti.
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select is(public.set_student_name('00000000-0000-0000-0000-00000000a001', '  Anna ', ' Neri'), true,
  'RF-22: il formatore scrive il nome del proprio studente');
select is(
  (select first_name || ' ' || last_name from public.profiles where id = '00000000-0000-0000-0000-00000000a001'),
  'Anna Neri', 'RF-22: il formatore rilegge il nome del proprio studente');

-- Ma non quello di uno studente di un altro formatore.
select is(public.set_student_name('00000000-0000-0000-0000-00000000b001', 'Luca', 'Verdi'), false,
  'RF-22: il formatore non scrive il nome di uno studente non suo');
select throws_ok(
  $$ select public.set_student_name('00000000-0000-0000-0000-00000000a001', 'Anna', '') $$,
  '23514', null, 'Serve sia il nome sia il cognome'
);

-- Il formatore non cambia altro del profilo, nemmeno con un update diretto (RLS: 0 righe).
update public.profiles set participant_code = 'CAMBIATO' where id = '00000000-0000-0000-0000-00000000a001';
update public.profiles set first_name = 'X', last_name = 'Y' where id = '00000000-0000-0000-0000-00000000a001';
select pg_temp.logout();
select is(
  (select participant_code || ' ' || pg_temp.name_of(id) from public.profiles where id = '00000000-0000-0000-0000-00000000a001'),
  'N-A001 Anna Neri', 'RF-22: codice e nome non cambiano con un update diretto del formatore');
select is(pg_temp.name_of('00000000-0000-0000-0000-00000000b001'), '(nessuno)',
  'Lo studente dell''altro formatore resta senza nome');

-- Lo studente non cambia il proprio nome.
select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is(public.set_student_name('00000000-0000-0000-0000-00000000a001', 'Pippo', 'Pluto'), false,
  'Lo studente non cambia il proprio nome');
select pg_temp.logout();

-- L'altro formatore non legge il nome di uno studente non suo.
select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
select is((select count(*)::int from public.profiles where first_name is not null), 0,
  'RF-22: un formatore non vede il nome degli studenti di un altro');
select pg_temp.logout();

-- L'amministratore scrive e toglie il nome di qualunque studente.
select pg_temp.login('00000000-0000-0000-0000-00000000000a');
select is(public.set_student_name('00000000-0000-0000-0000-00000000b001', 'Luca', 'Verdi'), true,
  'L''amministratore scrive il nome di uno studente');
select public.set_student_name('00000000-0000-0000-0000-00000000a001', '', '');
select pg_temp.logout();
select is(pg_temp.name_of('00000000-0000-0000-0000-00000000a001'), '(nessuno)',
  'Con nome e cognome vuoti il nome si toglie');

-- Il nome non entra nelle viste dei tentativi (da cui partono anche CSV e xAPI, RNF-19).
select ok(
  not exists (select 1 from information_schema.columns
              where table_schema = 'public' and table_name = 'attempt_overview'
                and column_name in ('first_name', 'last_name', 'display_name')),
  'RNF-19: nome e cognome non sono nella vista dei tentativi'
);

select * from finish();
rollback;
