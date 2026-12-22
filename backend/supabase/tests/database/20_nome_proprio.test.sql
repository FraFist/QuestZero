-- Test della migrazione 20: formatori e amministratori cambiano il proprio nome.
-- Requisiti: RF-22, RNF-11.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(11);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-00000000000a', 'admin@test.local',     'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a@test.local',    'authenticated', 'authenticated');

insert into public.profiles (id, role, participant_code, trainer_id, display_name) values
  ('00000000-0000-0000-0000-00000000000a', 'admin',   null, null, 'Admin'),
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null, 'Marco Riva'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null, 'Lucia Ferri');
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'M-A001', '00000000-0000-0000-0000-0000000000a1');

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

create function pg_temp.names(who uuid) returns text language sql as $$
  select concat_ws('|', first_name, last_name, display_name) from public.profiles where id = who;
$$;

-- Il formatore cambia il proprio nome: si aggiornano nome, cognome e il nome mostrato.
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select ok(public.set_my_name('  Marco ', 'Rivolta'), 'RF-22: il formatore cambia il proprio nome');
select pg_temp.logout();
select is(pg_temp.names('00000000-0000-0000-0000-0000000000a1'), 'Marco|Rivolta|Marco Rivolta',
  'Spazi tolti e nome mostrato allineato');
select is(pg_temp.names('00000000-0000-0000-0000-0000000000b1'), 'Lucia Ferri',
  'RF-22: il nome degli altri formatori non cambia');

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
select throws_ok($$ select public.set_my_name('Marco', '  ') $$, '23514', null,
  'Servono sia il nome sia il cognome');
select throws_ok($$ select public.set_my_name(repeat('a', 50), repeat('b', 40)) $$, '23514', null,
  'Nome e cognome insieme al massimo 80 caratteri');
select pg_temp.logout();

-- Anche l'amministratore cambia il proprio nome.
select pg_temp.login('00000000-0000-0000-0000-00000000000a');
select ok(public.set_my_name('Anna', 'Neri'), 'RF-22: l''amministratore cambia il proprio nome');
select pg_temp.logout();
select is(pg_temp.names('00000000-0000-0000-0000-00000000000a'), 'Anna|Neri|Anna Neri',
  'Il nome dell''amministratore è allineato');

-- Dalla migrazione 23 anche lo studente cambia il proprio nome; il nome mostrato non si tocca.
select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select ok(public.set_my_name('Mario', 'Rossi'), 'RF-20: lo studente cambia il proprio nome (migrazione 23)');
select pg_temp.logout();
select ok(
  (select first_name = 'Mario' and display_name is null from public.profiles where id = '00000000-0000-0000-0000-00000000a001'),
  'e il suo nome mostrato resta vuoto'
);

-- Se l'amministratore cambia solo il nome mostrato, nome e cognome si svuotano.
update public.profiles set display_name = 'M. Rivolta' where id = '00000000-0000-0000-0000-0000000000a1';
select is(pg_temp.names('00000000-0000-0000-0000-0000000000a1'), 'M. Rivolta',
  'Un nome mostrato cambiato a parte svuota nome e cognome');

set local role anon;
select throws_ok($$ select public.set_my_name('A', 'B') $$, '42501', null, 'Senza login la funzione non si usa');
reset role;

select * from finish();
rollback;
