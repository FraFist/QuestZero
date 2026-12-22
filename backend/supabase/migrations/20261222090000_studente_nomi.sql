-- Migrazione 23: lo studente vede il nome del suo formatore e cambia il proprio nome
-- (decisioni di Francesco del 22/12/2026, docs/da-fare-studente.md). Requisiti: RF-20, RF-22, RF-31,
-- RF-42, RNF-11, RNF-19.
--
-- 1. Lo studente legge il profilo dei formatori delle sue classi e di chi scrive nelle sue bacheche,
--    così negli annunci e nella classe compare il nome vero al posto di "Il formatore". Mai i
--    profili degli altri studenti. La riga del profilo di un formatore non ha dati di studenti.
-- 2. set_my_name (migrazione 20) vale anche per lo studente: cambia solo il proprio nome e
--    cognome, mai codice, ruolo o formatore. Nome e cognome dello studente restano solo nella
--    dashboard: mai nel visore né in xAPI (RNF-19), come per la migrazione 17.

-- Vero se il profilo è di un formatore (o amministratore) di una classe dello studente che ha
-- fatto il login, o di chi ha scritto un annuncio in una sua classe. security definer: legge
-- classi e annunci senza passare dalle regole di profiles, così non si richiama da sola.
create function public.is_staff_of_my_classes(p_profile uuid)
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
       and c.trainer_id = p_profile
  ) or exists (
    select 1
      from public.class_members m
      join public.class_posts p on p.class_id = m.class_id
     where m.participant_id = (select auth.uid())
       and p.author_id = p_profile
  );
$$;

comment on function public.is_staff_of_my_classes(uuid) is
  'Studente: vero per i formatori delle sue classi e per chi scrive nelle sue bacheche (RF-31, RF-42).';

revoke execute on function public.is_staff_of_my_classes(uuid) from public, anon;
grant execute on function public.is_staff_of_my_classes(uuid) to authenticated;

create policy profiles_select_my_trainers on public.profiles
  for select to authenticated
  using (role in ('trainer', 'admin') and public.is_staff_of_my_classes(id));

-- set_my_name anche per lo studente. Per lo studente valgono i limiti della migrazione 17
-- (fino a 60 caratteri per campo) e il nome mostrato non si tocca.
create or replace function public.set_my_name(p_first_name text, p_last_name text)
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
     and p.role in ('trainer', 'admin', 'participant');
  return found;
end;
$$;

comment on function public.set_my_name(text, text) is
  'Chi ha fatto il login cambia il proprio nome e cognome (per formatore e amministratore anche display_name); nient''altro (RF-20, RF-22).';
