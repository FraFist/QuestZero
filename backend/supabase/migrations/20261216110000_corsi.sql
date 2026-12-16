-- Migrazione 13: corsi per livello, quiz d'ingresso e incontri della classe.
-- Requisiti: RF-32, RF-33, RF-34, RF-22, RNF-11, RNF-14 (docs/requisiti.md).
--
-- Un corso è un modello (es. "Addetto antincendio, livello 2"): quali lezioni del materiale
-- di studio si fanno e quando, le domande del quiz d'ingresso, i moduli VR. È un JSON come
-- scenari e materiale: un corso nuovo si aggiunge inserendo una riga (RNF-14). Per l'MVP i
-- corsi li carichiamo noi; la modifica dalla dashboard viene dopo il pilota.
-- La classe sceglie un corso (facoltativo: le classi fatte prima restano solo con lo scenario)
-- e ha uno o più incontri in aula (data e luogo). Presenze, ore e calendari restano fuori.
--
-- Forma del JSON (vedi gli esempi in seed.sql):
-- {
--   "courseId": "antincendio-livello-2", "version": "1.0.0",
--   "title": "Addetto antincendio, livello 2", "level": 2, "hours": 8,
--   "scenarioId": "incendio-magazzino",          -- materiale di studio e scenario VR
--   "description": "...",
--   "lessons": [ { "id": "come-nasce-un-incendio", "phase": "prima" | "dopo" } ],
--   "entryQuiz": [ { "id": "...", "text": "...", "options": ["...", "..."], "answer": 0,
--                    "explanation": "...", "topic": "<id di una lezione del corso>" } ],
--   "vrModules": [ { "label": "Emergenza", "description": "...", "scenarioId": "..." } ]
-- }

create table public.courses (
  course_id    text not null,
  version      text not null,
  title        text generated always as (content ->> 'title') stored,
  scenario_id  text generated always as (content ->> 'scenarioId') stored,
  content      jsonb not null,
  published_at timestamptz not null default now(),

  primary key (course_id, version),

  constraint courses_id_format check (course_id ~ '^[a-z0-9][a-z0-9-]{0,63}$'),
  constraint courses_version_format check (version ~ '^[0-9]+\.[0-9]+\.[0-9]+$'),
  constraint courses_matches_key
    check (coalesce(content ->> 'courseId' = course_id and content ->> 'version' = version, false)),
  constraint courses_shape
    check (coalesce(jsonb_typeof(content -> 'title') = 'string'
                and jsonb_typeof(content -> 'scenarioId') = 'string'
                and jsonb_typeof(content -> 'level') = 'number'
                and jsonb_typeof(content -> 'lessons') = 'array'
                and jsonb_array_length(content -> 'lessons') > 0
                and jsonb_typeof(coalesce(content -> 'entryQuiz', '[]'::jsonb)) = 'array'
                and jsonb_typeof(coalesce(content -> 'vrModules', '[]'::jsonb)) = 'array', false))
);

comment on table public.courses is
  'Corsi per livello (RF-32): lezioni, quiz d''ingresso e moduli VR. Una versione pubblicata non si modifica.';

-- Lo scenario deve esistere; ogni lezione del corso deve esistere nel materiale di studio
-- dello scenario; le domande del quiz devono essere ben fatte e parlare di una lezione del
-- corso (serve per gli argomenti deboli, RF-33).
create function public.check_course()
returns trigger
language plpgsql
set search_path = ''
as $$
declare
  material jsonb;
  item     jsonb;
  ids      text[] := '{}';
  qids     text[] := '{}';
begin
  if not exists (select 1 from public.scenarios s where s.scenario_id = new.content ->> 'scenarioId') then
    raise exception 'Scenario % non pubblicato', new.content ->> 'scenarioId'
      using errcode = 'foreign_key_violation';
  end if;
  select m.content into material
  from public.study_materials m
  where m.scenario_id = new.content ->> 'scenarioId'
  order by m.published_at desc
  limit 1;
  if material is null then
    raise exception 'Lo scenario % non ha materiale di studio', new.content ->> 'scenarioId'
      using errcode = 'foreign_key_violation';
  end if;

  for item in select * from jsonb_array_elements(new.content -> 'lessons') loop
    if coalesce(item ->> 'phase', '') not in ('prima', 'dopo')
       or not exists (
         select 1 from jsonb_array_elements(material -> 'lessons') l where l.value ->> 'id' = item ->> 'id'
       ) then
      raise exception 'Lezione non valida nel corso %: %', new.course_id, item
        using errcode = 'check_violation';
    end if;
    if (item ->> 'id') = any (ids) then
      raise exception 'Lezione ripetuta nel corso: %', item ->> 'id' using errcode = 'check_violation';
    end if;
    ids := ids || (item ->> 'id');
  end loop;

  for item in select * from jsonb_array_elements(coalesce(new.content -> 'entryQuiz', '[]'::jsonb)) loop
    if jsonb_typeof(item -> 'id') is distinct from 'string'
       or jsonb_typeof(item -> 'text') is distinct from 'string'
       or jsonb_typeof(item -> 'options') is distinct from 'array'
       or jsonb_array_length(item -> 'options') < 2
       or jsonb_typeof(item -> 'answer') is distinct from 'number'
       or (item ->> 'answer')::numeric not between 0 and jsonb_array_length(item -> 'options') - 1
       or not ((item ->> 'topic') = any (ids))
       or (item ->> 'id') = any (qids) then
      raise exception 'Domanda del quiz d''ingresso non valida nel corso %: %', new.course_id, item
        using errcode = 'check_violation';
    end if;
    qids := qids || (item ->> 'id');
  end loop;
  return new;
end;
$$;

create trigger courses_check
  before insert on public.courses
  for each row execute function public.check_course();

create function public.prevent_courses_update()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
  raise exception 'Il corso % versione % è già pubblicato: pubblica una nuova versione',
    old.course_id, old.version
    using errcode = 'restrict_violation';
end;
$$;

create trigger courses_immutable
  before update on public.courses
  for each row execute function public.prevent_courses_update();

alter table public.courses enable row level security;
revoke all on table public.courses from anon;

create policy courses_select on public.courses
  for select to authenticated
  using (true);

create policy courses_insert_admin on public.courses
  for insert to authenticated
  with check (public.is_admin());

create view public.courses_latest
with (security_invoker = true)
as
select distinct on (c.course_id)
  c.course_id, c.version, c.title, c.scenario_id, c.content, c.published_at
from public.courses c
order by c.course_id, c.published_at desc;

revoke all on table public.courses_latest from anon;

-- ---------------------------------------------------------------------------
-- La classe segue un corso (RF-32). Facoltativo; se c'è, lo scenario della classe è quello
-- del corso. Come lo scenario, il corso non si cambia dopo la creazione.
-- ---------------------------------------------------------------------------
alter table public.classes add column course_id text;

comment on column public.classes.course_id is
  'Corso della classe (RF-32), facoltativo. Le classi create prima dei corsi hanno solo lo scenario.';

create function public.check_class_course()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
declare
  course_scenario text;
begin
  if tg_op = 'UPDATE' and new.course_id is distinct from old.course_id then
    raise exception 'Il corso di una classe non si modifica' using errcode = 'check_violation';
  end if;
  if new.course_id is not null then
    select c.scenario_id into course_scenario
    from public.courses c
    where c.course_id = new.course_id
    order by c.published_at desc
    limit 1;
    if course_scenario is null then
      raise exception 'Corso % non pubblicato', new.course_id using errcode = 'foreign_key_violation';
    end if;
    if course_scenario <> new.scenario_id then
      raise exception 'Lo scenario della classe deve essere quello del corso (%)', course_scenario
        using errcode = 'check_violation';
    end if;
  end if;
  return new;
end;
$$;

create trigger classes_course_check
  before insert or update on public.classes
  for each row execute function public.check_class_course();

-- ---------------------------------------------------------------------------
-- Quiz d'ingresso (RF-33): fatto a casa, prima del corso, per vedere cosa si sa già.
-- Una riga per studente e corso; rifarlo aggiorna la riga. Le risposte giuste le conta il
-- database, così il formatore vede numeri affidabili per gli argomenti deboli.
-- ---------------------------------------------------------------------------
create table public.entry_quiz_results (
  participant_id  uuid not null references public.profiles (id) on delete cascade,
  course_id       text not null,
  course_version  text not null,
  answers         jsonb not null,
  correct_answers integer not null default 0 check (correct_answers >= 0),
  total_questions integer not null default 0 check (total_questions >= 0),
  completed_at    timestamptz not null default now(),

  primary key (participant_id, course_id),
  foreign key (course_id, course_version) references public.courses (course_id, version),
  constraint entry_quiz_answers_array check (jsonb_typeof(answers) = 'array')
);

comment on table public.entry_quiz_results is
  'Risposte al quiz d''ingresso di un corso (RF-33): una per domanda, nell''ordine del corso.';

create function public.check_entry_quiz()
returns trigger
language plpgsql
set search_path = ''
as $$
declare
  quiz jsonb;
  i    integer;
  ok   integer := 0;
begin
  select coalesce(c.content -> 'entryQuiz', '[]'::jsonb) into quiz
  from public.courses c
  where c.course_id = new.course_id and c.version = new.course_version;

  if quiz is null or jsonb_array_length(quiz) = 0 then
    raise exception 'Il corso % non ha un quiz d''ingresso', new.course_id using errcode = 'check_violation';
  end if;
  if jsonb_array_length(new.answers) <> jsonb_array_length(quiz) then
    raise exception 'Il quiz ha % domande, non %', jsonb_array_length(quiz), jsonb_array_length(new.answers)
      using errcode = 'check_violation';
  end if;
  for i in 0 .. jsonb_array_length(quiz) - 1 loop
    if jsonb_typeof(new.answers -> i) is distinct from 'number' then
      raise exception 'Risposta % non valida', i using errcode = 'check_violation';
    end if;
    if (new.answers ->> i)::numeric = (quiz -> i ->> 'answer')::numeric then
      ok := ok + 1;
    end if;
  end loop;
  new.correct_answers := ok;
  new.total_questions := jsonb_array_length(quiz);
  new.completed_at := now();
  return new;
end;
$$;

create trigger entry_quiz_results_check
  before insert or update on public.entry_quiz_results
  for each row execute function public.check_entry_quiz();

alter table public.entry_quiz_results enable row level security;
revoke all on table public.entry_quiz_results from anon;
revoke delete, truncate on table public.entry_quiz_results from authenticated;

create policy entry_quiz_results_select on public.entry_quiz_results
  for select to authenticated
  using (
    participant_id = (select auth.uid())
    or public.is_admin()
    or public.is_my_student(participant_id)
  );

create policy entry_quiz_results_insert_own on public.entry_quiz_results
  for insert to authenticated
  with check (participant_id = (select auth.uid()) and public.app_role() = 'participant');

create policy entry_quiz_results_update_own on public.entry_quiz_results
  for update to authenticated
  using (participant_id = (select auth.uid()))
  with check (participant_id = (select auth.uid()) and public.app_role() = 'participant');

-- ---------------------------------------------------------------------------
-- Incontri della classe (RF-34): quando e dove si va in aula. Solo data, luogo e tipo:
-- presenze e ore le tiene l'ente, fuori dall'MVP.
-- ---------------------------------------------------------------------------
create table public.class_meetings (
  id         uuid primary key default gen_random_uuid(),
  class_id   uuid not null references public.classes (id) on delete cascade,
  starts_at  timestamptz not null,
  place      text not null,
  kind       text not null default 'corso'
             check (kind in ('corso', 'teoria', 'pratica', 'simulazioni', 'esame')),
  note       text,
  created_at timestamptz not null default now(),

  constraint class_meetings_place_not_blank check (length(btrim(place)) between 1 and 120),
  constraint class_meetings_note_length check (note is null or length(note) <= 200)
);

comment on table public.class_meetings is
  'Incontri in aula di una classe (RF-34): data, luogo e tipo. Niente presenze né ore.';

create index class_meetings_class_idx on public.class_meetings (class_id, starts_at);

alter table public.class_meetings enable row level security;
revoke all on table public.class_meetings from anon;
revoke truncate on table public.class_meetings from authenticated;

create policy class_meetings_select on public.class_meetings
  for select to authenticated
  using (public.is_admin() or public.is_class_trainer(class_id) or public.is_my_class(class_id));

create policy class_meetings_insert on public.class_meetings
  for insert to authenticated
  with check (public.is_class_trainer(class_id));

create policy class_meetings_update on public.class_meetings
  for update to authenticated
  using (public.is_class_trainer(class_id))
  with check (public.is_class_trainer(class_id));

create policy class_meetings_delete on public.class_meetings
  for delete to authenticated
  using (public.is_class_trainer(class_id));
