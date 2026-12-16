-- Migrazione 11: area di studio del partecipante (formazione ibrida).
-- Requisiti: RF-24, RF-25, RF-26, RNF-11, RNF-14 (docs/requisiti.md).
--
-- Il materiale di studio di uno scenario (lezioni e domande di autoverifica) è un JSON,
-- come il catalogo: un nuovo scenario porta il suo materiale inserendo una riga, senza
-- modificare backend o dashboard (RNF-14). Ha una versione propria, separata da quella
-- dello scenario: si può correggere una lezione senza ripubblicare lo scenario.
--
-- Forma del JSON (vedi l'esempio in seed.sql):
-- {
--   "scenarioId": "incendio-magazzino", "version": "1.0.0", "title": "...",
--   "lessons": [ {
--     "id": "classi-di-fuoco", "title": "...", "phase": "prima" | "approfondimento",
--     "minutes": 5,
--     "sections": [ { "heading": "...", "text": "..." } ],
--     "errorCodes": ["..."],   -- errori del catalogo che la lezione aiuta a ripassare (RF-25)
--     "zoneIds": ["..."],      -- zone del catalogo, come sopra
--     "questions": [ { "id": "...", "text": "...", "options": ["...", "..."],
--                      "answer": 0, "explanation": "..." } ]
--   } ]
-- }
-- Le domande sono di autoverifica (supporto allo studio, non un test certificato): la
-- risposta giusta è nel JSON e la correzione la fa la dashboard.

create table public.study_materials (
  scenario_id  text not null,
  version      text not null,
  title        text generated always as (content ->> 'title') stored,
  content      jsonb not null,
  published_at timestamptz not null default now(),

  primary key (scenario_id, version),

  constraint study_materials_id_format
    check (scenario_id ~ '^[a-z0-9][a-z0-9-]{0,63}$'),
  constraint study_materials_version_format
    check (version ~ '^[0-9]+\.[0-9]+\.[0-9]+$'),
  -- Come per i cataloghi: un campo mancante dà NULL, quindi tutto in coalesce(..., false).
  constraint study_materials_matches_key
    check (coalesce(content ->> 'scenarioId' = scenario_id
                and content ->> 'version' = version, false)),
  constraint study_materials_shape
    check (coalesce(jsonb_typeof(content -> 'title') = 'string'
                and jsonb_typeof(content -> 'lessons') = 'array'
                and jsonb_array_length(content -> 'lessons') > 0, false))
);

comment on table public.study_materials is
  'Lezioni e domande di autoverifica di uno scenario (RF-24). Una versione pubblicata non si modifica.';

-- Ogni lezione deve avere id, titolo, fase e testo; ogni domanda almeno due opzioni e una
-- risposta che esiste. Il controllo è qui perché un errore nel JSON romperebbe la pagina.
create function public.check_study_materials()
returns trigger
language plpgsql
set search_path = ''
as $$
declare
  lesson   jsonb;
  question jsonb;
  ids      text[] := '{}';
begin
  for lesson in select * from jsonb_array_elements(new.content -> 'lessons') loop
    if jsonb_typeof(lesson -> 'id') is distinct from 'string'
       or jsonb_typeof(lesson -> 'title') is distinct from 'string'
       or coalesce(lesson ->> 'phase', '') not in ('prima', 'approfondimento')
       or jsonb_typeof(lesson -> 'sections') is distinct from 'array'
       or jsonb_typeof(coalesce(lesson -> 'questions', '[]'::jsonb)) <> 'array' then
      raise exception 'Lezione non valida nel materiale %: %', new.scenario_id, lesson
        using errcode = 'check_violation';
    end if;
    if (lesson ->> 'id') = any (ids) then
      raise exception 'Lezione ripetuta: %', lesson ->> 'id' using errcode = 'check_violation';
    end if;
    ids := ids || (lesson ->> 'id');

    for question in
      select * from jsonb_array_elements(coalesce(lesson -> 'questions', '[]'::jsonb))
    loop
      if jsonb_typeof(question -> 'text') is distinct from 'string'
         or jsonb_typeof(question -> 'options') is distinct from 'array'
         or jsonb_array_length(question -> 'options') < 2
         or jsonb_typeof(question -> 'answer') is distinct from 'number'
         or (question ->> 'answer')::numeric not between 0
              and jsonb_array_length(question -> 'options') - 1 then
        raise exception 'Domanda non valida nella lezione %: %', lesson ->> 'id', question
          using errcode = 'check_violation';
      end if;
    end loop;
  end loop;
  return new;
end;
$$;

create trigger study_materials_check
  before insert on public.study_materials
  for each row execute function public.check_study_materials();

-- Immutabile come gli scenari: i progressi passati restano leggibili (stessa regola di RNF-15).
create function public.prevent_study_materials_update()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
  raise exception 'Il materiale % versione % è già pubblicato: pubblica una nuova versione',
    old.scenario_id, old.version
    using errcode = 'restrict_violation';
end;
$$;

create trigger study_materials_immutable
  before update on public.study_materials
  for each row execute function public.prevent_study_materials_update();

alter table public.study_materials enable row level security;
revoke all on table public.study_materials from anon;

-- Tutti gli utenti autenticati leggono il materiale: è lo stesso per tutti.
create policy study_materials_select on public.study_materials
  for select to authenticated
  using (true);

create policy study_materials_insert_admin on public.study_materials
  for insert to authenticated
  with check (public.is_admin());

-- Ultima versione del materiale di ogni scenario (security_invoker: valgono le regole RLS).
create view public.study_materials_latest
with (security_invoker = true)
as
select distinct on (m.scenario_id)
  m.scenario_id, m.version, m.title, m.content, m.published_at
from public.study_materials m
order by m.scenario_id, m.published_at desc;

revoke all on table public.study_materials_latest from anon;

-- ---------------------------------------------------------------------------
-- Avanzamento nello studio (RF-24, RF-26): una riga per partecipante e lezione.
-- Ripetere una lezione aggiorna la riga (vale l'ultimo risultato).
-- ---------------------------------------------------------------------------
create table public.study_progress (
  participant_id   uuid not null references public.profiles (id) on delete cascade,
  scenario_id      text not null,
  lesson_id        text not null,
  material_version text not null,
  correct_answers  integer not null check (correct_answers >= 0),
  total_questions  integer not null check (total_questions >= 0),
  completed_at     timestamptz not null default now(),

  primary key (participant_id, scenario_id, lesson_id),
  foreign key (scenario_id, material_version)
    references public.study_materials (scenario_id, version),
  constraint study_progress_answers_le_total check (correct_answers <= total_questions)
);

comment on table public.study_progress is
  'Lezioni completate da ogni partecipante, con le risposte giuste dell''ultima volta (RF-24, RF-26).';

create index study_progress_material_idx on public.study_progress (scenario_id, material_version);

-- La lezione deve esistere in quella versione del materiale e il numero di domande deve
-- coincidere: così il formatore non vede percentuali senza senso.
create function public.check_study_progress()
returns trigger
language plpgsql
set search_path = ''
as $$
declare
  lesson jsonb;
begin
  select l.value into lesson
  from public.study_materials m,
       jsonb_array_elements(m.content -> 'lessons') l
  where m.scenario_id = new.scenario_id
    and m.version = new.material_version
    and l.value ->> 'id' = new.lesson_id;

  if lesson is null then
    raise exception 'La lezione % non esiste nel materiale % %',
      new.lesson_id, new.scenario_id, new.material_version
      using errcode = 'foreign_key_violation';
  end if;
  if new.total_questions <> jsonb_array_length(coalesce(lesson -> 'questions', '[]'::jsonb)) then
    raise exception 'La lezione % ha % domande, non %', new.lesson_id,
      jsonb_array_length(coalesce(lesson -> 'questions', '[]'::jsonb)), new.total_questions
      using errcode = 'check_violation';
  end if;
  new.completed_at := now();
  return new;
end;
$$;

create trigger study_progress_check
  before insert or update on public.study_progress
  for each row execute function public.check_study_progress();

alter table public.study_progress enable row level security;
revoke all on table public.study_progress from anon;
revoke delete, truncate on table public.study_progress from authenticated;

-- Lo studente vede il proprio avanzamento, il formatore quello dei propri studenti (RF-26),
-- l'amministratore tutto (RF-22).
create policy study_progress_select on public.study_progress
  for select to authenticated
  using (
    participant_id = (select auth.uid())
    or public.is_admin()
    or public.is_my_student(participant_id)
  );

-- Solo il partecipante registra il proprio avanzamento.
create policy study_progress_insert_own on public.study_progress
  for insert to authenticated
  with check (
    participant_id = (select auth.uid())
    and public.app_role() = 'participant'
  );

create policy study_progress_update_own on public.study_progress
  for update to authenticated
  using (participant_id = (select auth.uid()))
  with check (
    participant_id = (select auth.uid())
    and public.app_role() = 'participant'
  );
