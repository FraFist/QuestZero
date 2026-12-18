-- Test della migrazione 14: enti e corsi offerti.
-- Requisiti: RF-36, RF-22, RNF-11.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.
-- Usa i corsi del seed (antincendio-livello-1/2/3, scenario incendio-magazzino).

begin;
create extension if not exists pgtap with schema extensions;

select plan(15);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-00000000000a', 'admin@test.local',     'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-00000000a001', 'stud.a1@test.local',   'authenticated', 'authenticated');

insert into public.organizations (id, name) values
  ('00000000-0000-0000-0000-0000000000e1', '  Ente Prova '),
  ('00000000-0000-0000-0000-0000000000e2', 'Altro ente');
insert into public.organization_courses (organization_id, course_id) values
  ('00000000-0000-0000-0000-0000000000e1', 'antincendio-livello-1'),
  ('00000000-0000-0000-0000-0000000000e1', 'antincendio-livello-2');

insert into public.profiles (id, role, participant_code, trainer_id, organization_id) values
  ('00000000-0000-0000-0000-00000000000a', 'admin',   null, null, null),
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null, '00000000-0000-0000-0000-0000000000e1'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null, null);
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-00000000a001', 'participant', 'P-A001', '00000000-0000-0000-0000-0000000000a1');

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

-- ---------------------------------------------------------------------------
-- Dati e vincoli
-- ---------------------------------------------------------------------------
select is((select name from public.organizations where id = '00000000-0000-0000-0000-0000000000e1'),
  'Ente Prova', 'RF-36: il nome dell''ente è ripulito dagli spazi');

select throws_ok($$ insert into public.organizations (name) values ('ENTE PROVA') $$,
  '23505', null, 'RF-36: due enti non hanno lo stesso nome');

select throws_ok($$ insert into public.organization_courses (organization_id, course_id)
  values ('00000000-0000-0000-0000-0000000000e2', 'corso-inesistente') $$,
  '23503', null, 'RF-36: l''ente offre solo corsi pubblicati');

select throws_ok($$ update public.profiles set organization_id = '00000000-0000-0000-0000-0000000000e1'
  where id = '00000000-0000-0000-0000-00000000a001' $$,
  '23514', null, 'RF-36: solo i formatori hanno un ente (lo studente segue il formatore)');

-- ---------------------------------------------------------------------------
-- Il formatore crea classi solo con i corsi del suo ente
-- ---------------------------------------------------------------------------
select pg_temp.login('00000000-0000-0000-0000-0000000000a1');

select lives_ok($$ insert into public.classes (trainer_id, name, scenario_id, course_id)
  values ('00000000-0000-0000-0000-0000000000a1', 'Classe ok', 'incendio-magazzino', 'antincendio-livello-2') $$,
  'RF-36: classe con un corso offerto dall''ente');

select throws_ok($$ insert into public.classes (trainer_id, name, scenario_id, course_id)
  values ('00000000-0000-0000-0000-0000000000a1', 'Classe no', 'incendio-magazzino', 'antincendio-livello-3') $$,
  '23514', null, 'RF-36: niente classe con un corso che l''ente non offre');

select is((select count(*)::int from public.organizations), 1,
  'RNF-11: il formatore vede solo il proprio ente');
select is((select count(*)::int from public.organization_courses), 2,
  'RNF-11: il formatore vede i corsi del proprio ente');
select is(public.my_organization(), '00000000-0000-0000-0000-0000000000e1'::uuid,
  'RF-36: ente del formatore');

select throws_ok($$ insert into public.organizations (name) values ('Ente del formatore') $$,
  '42501', null, 'RNF-11: il formatore non crea enti');

-- Formatore senza ente: nessun limite sui corsi.
select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
select lives_ok($$ insert into public.classes (trainer_id, name, scenario_id, course_id)
  values ('00000000-0000-0000-0000-0000000000b1', 'Classe libera', 'incendio-magazzino', 'antincendio-livello-3') $$,
  'RF-36: il formatore senza ente usa tutti i corsi');
select is((select count(*)::int from public.organizations), 0,
  'RNF-11: il formatore senza ente non vede enti');

-- Lo studente vede l'ente del suo formatore.
select pg_temp.login('00000000-0000-0000-0000-00000000a001');
select is((select name from public.organizations), 'Ente Prova',
  'RF-36: lo studente sta nell''ente del suo formatore');

-- ---------------------------------------------------------------------------
-- L'amministratore vede e gestisce tutti gli enti
-- ---------------------------------------------------------------------------
select pg_temp.login('00000000-0000-0000-0000-00000000000a');
select is((select count(*)::int from public.organizations
                  where id in ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000e2')), 2, 'RF-36: l''amministratore vede tutti gli enti');

select lives_ok($$
  insert into public.organization_courses (organization_id, course_id)
    values ('00000000-0000-0000-0000-0000000000e2', 'antincendio-livello-3');
  update public.profiles set organization_id = '00000000-0000-0000-0000-0000000000e2'
    where id = '00000000-0000-0000-0000-0000000000b1';
$$, 'RF-36: l''amministratore sceglie i corsi dell''ente e sposta un formatore');

select pg_temp.logout();

select * from finish();
rollback;
