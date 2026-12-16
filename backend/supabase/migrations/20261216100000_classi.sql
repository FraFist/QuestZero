-- Migrazione 12: classi del formatore (RF-31).
-- Requisiti: RF-31, RF-22, RNF-11 (docs/requisiti.md).
--
-- Una classe è un gruppo di studenti di UN formatore che segue UNO scenario
-- (es. "Magazzino Rossi, gennaio"). Uno studente può stare in più classi: così chi fa più
-- corsi e il formatore con più classi vedono ogni cosa al suo posto. Iscrizioni, calendari
-- e ore di frequenza restano fuori dall'MVP.

create table public.classes (
  id          uuid primary key default gen_random_uuid(),
  trainer_id  uuid not null references public.profiles (id) on delete restrict,
  name        text not null,
  scenario_id text not null,
  created_at  timestamptz not null default now(),
  archived_at timestamptz,

  constraint classes_name_not_blank check (length(btrim(name)) between 1 and 80)
);

comment on table public.classes is
  'Classi del formatore: un nome, uno scenario, più studenti (RF-31).';
comment on column public.classes.archived_at is
  'Classe conclusa: resta per i riepiloghi ma non si propone più per nuove sessioni.';

create index classes_trainer_id_idx on public.classes (trainer_id);

-- Lo scenario deve esistere e il formatore deve essere un formatore. Formatore e scenario
-- non cambiano dopo la creazione: i dati della classe resterebbero senza senso.
create function public.check_class()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  if tg_op = 'UPDATE' and (new.trainer_id <> old.trainer_id or new.scenario_id <> old.scenario_id) then
    raise exception 'Formatore e scenario di una classe non si modificano'
      using errcode = 'check_violation';
  end if;
  if not exists (select 1 from public.scenarios s where s.scenario_id = new.scenario_id) then
    raise exception 'Scenario % non pubblicato', new.scenario_id
      using errcode = 'foreign_key_violation';
  end if;
  if not exists (select 1 from public.profiles p where p.id = new.trainer_id and p.role = 'trainer') then
    raise exception 'trainer_id deve indicare un formatore' using errcode = 'check_violation';
  end if;
  new.name := btrim(new.name);
  return new;
end;
$$;

create trigger classes_check
  before insert or update on public.classes
  for each row execute function public.check_class();

-- ---------------------------------------------------------------------------
-- Iscritti: solo studenti del formatore della classe (RF-22).
-- ---------------------------------------------------------------------------
create table public.class_members (
  class_id       uuid not null references public.classes (id) on delete cascade,
  participant_id uuid not null references public.profiles (id) on delete cascade,
  added_at       timestamptz not null default now(),
  primary key (class_id, participant_id)
);

create index class_members_participant_idx on public.class_members (participant_id);

create function public.check_class_member()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  if not exists (
    select 1 from public.classes c
    join public.profiles p on p.id = new.participant_id
    where c.id = new.class_id and p.role = 'participant' and p.trainer_id = c.trainer_id
  ) then
    raise exception 'Nella classe si iscrivono solo studenti del suo formatore'
      using errcode = 'check_violation';
  end if;
  return new;
end;
$$;

create trigger class_members_check
  before insert or update on public.class_members
  for each row execute function public.check_class_member();

-- Se l'amministratore sposta uno studente a un altro formatore (RF-22), lo studente esce
-- dalle classi del formatore precedente.
create function public.leave_classes_on_trainer_change()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  delete from public.class_members m
  using public.classes c
  where m.class_id = c.id
    and m.participant_id = new.id
    and c.trainer_id is distinct from new.trainer_id;
  return null;
end;
$$;

create trigger profiles_leave_classes
  after update of trainer_id on public.profiles
  for each row when (old.trainer_id is distinct from new.trainer_id)
  execute function public.leave_classes_on_trainer_change();

-- Vero se lo studente che fa la richiesta è iscritto alla classe.
create function public.is_my_class(p_class_id uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1 from public.class_members m
    where m.class_id = p_class_id and m.participant_id = (select auth.uid())
  );
$$;

-- Vero se la classe è del formatore che fa la richiesta.
create function public.is_class_trainer(p_class_id uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1 from public.classes c
    where c.id = p_class_id and c.trainer_id = (select auth.uid())
  );
$$;

revoke execute on function public.is_my_class(uuid), public.is_class_trainer(uuid) from public, anon;
grant execute on function public.is_my_class(uuid), public.is_class_trainer(uuid) to authenticated, service_role;

-- ---------------------------------------------------------------------------
-- Regole di accesso (RNF-11, RF-22)
-- ---------------------------------------------------------------------------
alter table public.classes enable row level security;
alter table public.class_members enable row level security;
revoke all on table public.classes, public.class_members from anon;
revoke truncate on table public.classes, public.class_members from authenticated;

-- Classi: il formatore le proprie, lo studente quelle in cui è iscritto, l'amministratore tutte.
create policy classes_select on public.classes
  for select to authenticated
  using (trainer_id = (select auth.uid()) or public.is_admin() or public.is_my_class(id));

create policy classes_insert_own on public.classes
  for insert to authenticated
  with check (trainer_id = (select auth.uid()) and public.is_trainer());

create policy classes_update_own on public.classes
  for update to authenticated
  using (trainer_id = (select auth.uid()))
  with check (trainer_id = (select auth.uid()));

-- Si cancella solo una classe senza sessioni (le sessioni restano legate alla classe).
create policy classes_delete_own on public.classes
  for delete to authenticated
  using (trainer_id = (select auth.uid()));

-- Iscritti: li vede chi vede la classe; li cambia solo il formatore della classe.
create policy class_members_select on public.class_members
  for select to authenticated
  using (participant_id = (select auth.uid()) or public.is_admin() or public.is_class_trainer(class_id));

create policy class_members_insert on public.class_members
  for insert to authenticated
  with check (public.is_class_trainer(class_id));

create policy class_members_delete on public.class_members
  for delete to authenticated
  using (public.is_class_trainer(class_id));

-- ---------------------------------------------------------------------------
-- Sessione legata a una classe (facoltativa): stessa classe del formatore, stesso scenario,
-- studente iscritto. Non si cambia dopo la creazione.
-- ---------------------------------------------------------------------------
alter table public.sessions
  add column class_id uuid references public.classes (id) on delete restrict;

create index sessions_class_id_idx on public.sessions (class_id);

-- Il formatore sceglie la classe quando crea la sessione (le colonne inseribili sono elencate).
grant insert (class_id) on table public.sessions to authenticated;

comment on column public.sessions.class_id is
  'Classe della sessione (RF-31), facoltativa. Le sessioni create prima delle classi non ne hanno.';

create function public.check_session_class()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  if tg_op = 'UPDATE' then
    if new.class_id is distinct from old.class_id then
      raise exception 'La classe di una sessione non si modifica' using errcode = 'check_violation';
    end if;
    return new;
  end if;
  if new.class_id is null then
    return new;
  end if;
  if not exists (
    select 1 from public.classes c
    join public.class_members m on m.class_id = c.id
    where c.id = new.class_id
      and c.trainer_id = new.trainer_id
      and c.scenario_id = new.scenario_id
      and m.participant_id = new.participant_id
  ) then
    raise exception 'La classe deve essere del formatore, con lo stesso scenario e con lo studente iscritto'
      using errcode = 'check_violation';
  end if;
  return new;
end;
$$;

create trigger sessions_check_class
  before insert or update of class_id on public.sessions
  for each row execute function public.check_session_class();

-- attempt_overview con la classe, per filtrare risultati e riepilogo (RF-31, RF-30).
create or replace view public.attempt_overview
with (security_invoker = true)
as
select
  a.id                   as attempt_id,
  a.session_id,
  s.participant_id,
  s.trainer_id,
  p.participant_code,
  a.attempt_number,
  a.scenario_id,
  a.scenario_version,
  coalesce(sc.name, scl.name) as scenario_name,
  a.started_at,
  a.ended_at,
  a.end_reason,
  a.outcome,
  a.errors_total,
  a.points_total,
  a.level,
  a.completion_time_ms,
  a.sequence_respected,
  a.objectives_completed,
  a.objectives_total,
  s.class_id
from public.attempts a
join public.sessions s on s.id = a.session_id
left join public.profiles p on p.id = s.participant_id
left join public.scenarios sc
  on sc.scenario_id = a.scenario_id and sc.version = a.scenario_version
left join public.scenarios_latest scl on scl.scenario_id = a.scenario_id;
