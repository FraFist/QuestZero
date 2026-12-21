-- Migrazione 20: formatori e amministratori cambiano il proprio nome (punto 6 di docs/da-fare.md).
-- Requisiti: RF-22, RNF-11.
--
-- Come per gli studenti (migrazione 17), il nome è in due campi, nome e cognome. Per chi non è
-- studente display_name resta il nome mostrato ovunque e si tiene allineato da solo:
-- - chi cambia nome e cognome (set_my_name) aggiorna anche display_name;
-- - se l'amministratore cambia solo display_name dalla sua pagina, nome e cognome si svuotano,
--   così non restano due nomi diversi.
-- Con set_my_name ognuno cambia solo il proprio nome: mai ruolo, ente, formatore o codice.

alter table public.profiles drop constraint profiles_student_name_only_participants;

comment on column public.profiles.first_name is
  'Nome. Studenti: solo per la dashboard, mai nel visore né in xAPI (RNF-19). Formatori e amministratori: insieme a last_name forma display_name.';
comment on column public.profiles.last_name is
  'Cognome. Studenti: solo per la dashboard, mai nel visore né in xAPI (RNF-19). Formatori e amministratori: insieme a first_name forma display_name.';

create function public.sync_staff_name()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
  if new.role = 'participant' then
    return new;
  end if;
  if new.first_name is distinct from old.first_name or new.last_name is distinct from old.last_name then
    new.display_name := case when new.first_name is null then null else new.first_name || ' ' || new.last_name end;
  elsif new.display_name is distinct from old.display_name then
    new.first_name := null;
    new.last_name  := null;
  end if;
  return new;
end;
$$;

create trigger profiles_sync_staff_name
  before update of first_name, last_name, display_name on public.profiles
  for each row execute function public.sync_staff_name();

-- Il formatore o l'amministratore che ha fatto il login cambia il proprio nome e cognome.
-- Restituisce false per chi non è formatore né amministratore.
create function public.set_my_name(p_first_name text, p_last_name text)
returns boolean
language plpgsql
security definer
set search_path = ''
as $$
declare
  v_first text := nullif(btrim(coalesce(p_first_name, '')), '');
  v_last  text := nullif(btrim(coalesce(p_last_name, '')), '');
begin
  if v_first is null or v_last is null then
    raise exception 'Scrivi sia il nome sia il cognome'
      using errcode = 'check_violation';
  end if;
  -- display_name (migrazione 10) arriva al massimo a 80 caratteri.
  if char_length(v_first) + char_length(v_last) + 1 > 80 then
    raise exception 'Nome e cognome sono troppo lunghi'
      using errcode = 'check_violation';
  end if;
  update public.profiles p
     set first_name = v_first, last_name = v_last
   where p.id = (select auth.uid())
     and p.role in ('trainer', 'admin');
  return found;
end;
$$;

comment on function public.set_my_name(text, text) is
  'Formatore o amministratore: cambia il proprio nome e cognome (e display_name); nient''altro (RF-22).';

revoke execute on function public.set_my_name(text, text) from public, anon;
grant execute on function public.set_my_name(text, text) to authenticated;
