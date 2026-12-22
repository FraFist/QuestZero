-- Migrazione 27: interruttore dell'allenamento nel browser (decisione di Francesco del 21 e
-- 22/12/2026). Requisiti: RF-47, RF-8, RNF-14.
--
-- - browser_builds: dove si apre la versione browser di uno scenario. È un dato: quando chi lavora
--   su Unity la pubblica, l'amministratore aggiunge una riga e non cambia né backend né dashboard.
--   Finché la riga non c'è, nessuno vede né l'interruttore né l'allenamento.
-- - classes.browser_training: acceso o spento per tutta la classe, all'inizio spento. Lo cambia il
--   formatore principale (regola classes_update_own).
-- L'allenamento non è una prova: qui non si salva nessun esito.

create table public.browser_builds (
  scenario_id  text primary key,
  url          text not null,
  published_at timestamptz not null default now(),
  constraint browser_builds_scenario_format check (scenario_id ~ '^[a-z0-9][a-z0-9-]{0,63}$'),
  constraint browser_builds_url_https check (url ~ '^https://[^[:space:]]+$' and char_length(url) <= 500)
);
comment on table public.browser_builds is
  'Indirizzo della versione browser di ogni scenario, per l''allenamento da casa (RF-47).';

alter table public.browser_builds enable row level security;
revoke all on public.browser_builds from anon, authenticated;
grant select, insert, update, delete on public.browser_builds to authenticated;
grant all on public.browser_builds to service_role;

alter table public.classes add column browser_training boolean not null default false;
comment on column public.classes.browser_training is
  'Allenamento nel browser acceso per gli studenti della classe (RF-47). Non è una prova e non cambia l''esito (RF-8).';

-- Lo studente legge l'indirizzo solo se una sua classe non archiviata ha l'allenamento acceso.
create function public.can_train_in_browser(p_scenario_id text)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1
      from public.class_members m
      join public.classes c on c.id = m.class_id
     where m.participant_id = (select auth.uid())
       and c.scenario_id = p_scenario_id
       and c.browser_training
       and c.archived_at is null
  );
$$;
revoke execute on function public.can_train_in_browser(text) from public, anon;
grant execute on function public.can_train_in_browser(text) to authenticated;

create policy browser_builds_select on public.browser_builds
  for select to authenticated
  using (public.is_admin() or public.is_trainer() or public.can_train_in_browser(scenario_id));
create policy browser_builds_insert_admin on public.browser_builds
  for insert to authenticated with check (public.is_admin());
create policy browser_builds_update_admin on public.browser_builds
  for update to authenticated using (public.is_admin()) with check (public.is_admin());
create policy browser_builds_delete_admin on public.browser_builds
  for delete to authenticated using (public.is_admin());
