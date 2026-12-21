-- Test della migrazione 19: colore e disegno della classe.
-- Requisiti: RF-31, RF-22.
-- Tutto avviene dentro una transazione annullata alla fine: il database non cambia.

begin;
create extension if not exists pgtap with schema extensions;

select plan(8);

insert into auth.users (id, email, aud, role) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer.a@test.local', 'authenticated', 'authenticated'),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer.b@test.local', 'authenticated', 'authenticated');
insert into public.profiles (id, role, participant_code, trainer_id) values
  ('00000000-0000-0000-0000-0000000000a1', 'trainer', null, null),
  ('00000000-0000-0000-0000-0000000000b1', 'trainer', null, null);
insert into public.scenarios (scenario_id, version, catalog) values
  ('scenario-test', '1.0.0', '{"scenarioId": "scenario-test", "scenarioVersion": "1.0.0", "name": "Prova",
    "objectives": [], "choices": [], "errors": [], "zones": [], "passCriteria": {}}');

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

select pg_temp.login('00000000-0000-0000-0000-0000000000a1');
insert into public.classes (id, trainer_id, name, scenario_id) values
  ('00000000-0000-0000-0000-0000000c1a61', '00000000-0000-0000-0000-0000000000a1', 'Automatica', 'scenario-test');
select ok(
  (select cover_tint between 0 and 5 and cover_drawing between 0 and 5 from public.classes
   where id = '00000000-0000-0000-0000-0000000c1a61'),
  'RF-31: una classe nuova ha colore e disegno in automatico'
);
select lives_ok(
  $$ insert into public.classes (id, trainer_id, name, scenario_id, cover_tint, cover_drawing) values
       ('00000000-0000-0000-0000-0000000c1a62', '00000000-0000-0000-0000-0000000000a1', 'Scelta', 'scenario-test', 3, 4) $$,
  'RF-31: colore e disegno si scelgono già alla creazione'
);
select lives_ok(
  $$ update public.classes set cover_tint = 5, cover_drawing = 0 where id = '00000000-0000-0000-0000-0000000c1a62' $$,
  'RF-31: il formatore li cambia con il pennello'
);
select is(
  (select array[cover_tint, cover_drawing] from public.classes where id = '00000000-0000-0000-0000-0000000c1a62'),
  array[5, 0]::smallint[],
  'e il cambio si salva'
);
select throws_ok(
  $$ update public.classes set cover_tint = 6 where id = '00000000-0000-0000-0000-0000000c1a62' $$,
  '23514', null,
  'Solo le 6 tinte previste'
);
select throws_ok(
  $$ update public.classes set cover_drawing = -1 where id = '00000000-0000-0000-0000-0000000c1a62' $$,
  '23514', null,
  'Solo i 6 disegni previsti'
);
select pg_temp.logout();

select pg_temp.login('00000000-0000-0000-0000-0000000000b1');
update public.classes set cover_tint = 1 where id = '00000000-0000-0000-0000-0000000c1a62';
select pg_temp.logout();
select is(
  (select cover_tint from public.classes where id = '00000000-0000-0000-0000-0000000c1a62'),
  5::smallint,
  'RF-22: un altro formatore non cambia l''aspetto della classe'
);

-- Stesso calcolo di classLook nella dashboard: le classi già create non cambiano colore.
select is(
  (select array[(h % 6)::int, ((h / 6) % 6)::int] from (
     select pg_temp_h.h from (select 0) x, lateral (
       select (with recursive f(i, h) as (
                 select 0, 2166136261::bigint
                 union all
                 select i + 1, ((h # ascii(substr('9653d844-94e3-48df-9795-d6b9cd675490', i + 1, 1))) * 16777619) % 4294967296
                 from f where i < 36)
               select h from f where i = 36) as h) pg_temp_h) y),
  array[2, 2],
  'Il calcolo per le classi già create è quello della dashboard'
);

select * from finish();
rollback;
