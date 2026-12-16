-- Migrazione 14: enti (organizzazioni clienti) e corsi offerti da ciascun ente.
-- Requisiti: RF-36, RF-22, RF-32, RNF-11 (docs/requisiti.md).
--
-- Un ente (es. "Poliba") raggruppa i propri formatori; studenti e classi stanno nell'ente
-- del loro formatore, quindi non serve una colonna in più su studenti e classi. I contenuti
-- (scenari, materiale, corsi) sono gli stessi per tutti: l'ente sceglie quali corsi offre.
-- L'amministratore sta sopra a tutti gli enti. Un formatore senza ente resta possibile
-- (per esempio i formatori di prova): non vede limiti sui corsi.

create table public.organizations (
  id         uuid primary key default gen_random_uuid(),
  name       text not null,
  created_at timestamptz not null default now(),

  constraint organizations_name_not_blank check (length(btrim(name)) between 1 and 80)
);

comment on table public.organizations is
  'Enti clienti (RF-36): raggruppano formatori, studenti e classi; scelgono i corsi offerti.';

-- Due enti non possono avere lo stesso nome (senza distinguere maiuscole).
create unique index organizations_name_key on public.organizations (lower(btrim(name)));

create function public.normalize_organization()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
  new.name := btrim(new.name);
  return new;
end;
$$;

create trigger organizations_normalize
  before insert or update on public.organizations
  for each row execute function public.normalize_organization();

-- Corsi offerti dall'ente: un elenco di course_id tra quelli pubblicati.
create table public.organization_courses (
  organization_id uuid not null references public.organizations (id) on delete cascade,
  course_id       text not null,
  added_at        timestamptz not null default now(),
  primary key (organization_id, course_id)
);

comment on table public.organization_courses is
  'Corsi che l''ente offre (RF-36). I contenuti dei corsi sono comuni a tutti gli enti.';

create function public.check_organization_course()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  if not exists (select 1 from public.courses c where c.course_id = new.course_id) then
    raise exception 'Corso % non pubblicato', new.course_id using errcode = 'foreign_key_violation';
  end if;
  return new;
end;
$$;

create trigger organization_courses_check
  before insert or update on public.organization_courses
  for each row execute function public.check_organization_course();

-- ---------------------------------------------------------------------------
-- Ente del formatore. Solo i formatori ne hanno uno: lo studente sta nell'ente del suo
-- formatore, l'amministratore sopra a tutti.
-- ---------------------------------------------------------------------------
alter table public.profiles
  add column organization_id uuid references public.organizations (id) on delete restrict;

alter table public.profiles
  add constraint profiles_organization_only_for_trainers
    check (organization_id is null or role = 'trainer');

comment on column public.profiles.organization_id is
  'Ente del formatore (RF-36). Null per studenti (ente del formatore) e amministratori.';

create index profiles_organization_id_idx on public.profiles (organization_id);

-- Ente di chi fa la richiesta: il proprio se formatore, quello del formatore se studente.
create function public.my_organization()
returns uuid
language sql
stable
security definer
set search_path = ''
as $$
  select coalesce(p.organization_id, t.organization_id)
  from public.profiles p
  left join public.profiles t on t.id = p.trainer_id
  where p.id = (select auth.uid());
$$;

revoke execute on function public.my_organization() from public, anon;
grant execute on function public.my_organization() to authenticated, service_role;

-- ---------------------------------------------------------------------------
-- La classe usa solo un corso offerto dall'ente del formatore (se il formatore ha un ente
-- e l'ente ha scelto dei corsi).
-- ---------------------------------------------------------------------------
create function public.check_class_organization_course()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
declare
  org uuid;
begin
  if new.course_id is null or tg_op = 'UPDATE' then
    return new;
  end if;
  select p.organization_id into org from public.profiles p where p.id = new.trainer_id;
  if org is not null
     and exists (select 1 from public.organization_courses oc where oc.organization_id = org)
     and not exists (
       select 1 from public.organization_courses oc
       where oc.organization_id = org and oc.course_id = new.course_id
     ) then
    raise exception 'Il corso % non è tra quelli offerti dall''ente', new.course_id
      using errcode = 'check_violation';
  end if;
  return new;
end;
$$;

create trigger classes_organization_course_check
  before insert on public.classes
  for each row execute function public.check_class_organization_course();

-- ---------------------------------------------------------------------------
-- Regole di accesso (RNF-11)
-- ---------------------------------------------------------------------------
alter table public.organizations enable row level security;
alter table public.organization_courses enable row level security;
revoke all on table public.organizations, public.organization_courses from anon;
revoke truncate on table public.organizations, public.organization_courses from authenticated;

-- Enti: l'amministratore tutti; formatori e studenti solo il proprio. Li gestisce l'amministratore.
create policy organizations_select on public.organizations
  for select to authenticated
  using (public.is_admin() or id = public.my_organization());

create policy organizations_insert_admin on public.organizations
  for insert to authenticated
  with check (public.is_admin());

create policy organizations_update_admin on public.organizations
  for update to authenticated
  using (public.is_admin())
  with check (public.is_admin());

create policy organizations_delete_admin on public.organizations
  for delete to authenticated
  using (public.is_admin());

create policy organization_courses_select on public.organization_courses
  for select to authenticated
  using (public.is_admin() or organization_id = public.my_organization());

create policy organization_courses_insert_admin on public.organization_courses
  for insert to authenticated
  with check (public.is_admin());

create policy organization_courses_delete_admin on public.organization_courses
  for delete to authenticated
  using (public.is_admin());
