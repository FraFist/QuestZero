-- Migrazione 24: scheda Partecipanti della classe dello studente (decisione di Francesco del
-- 22/12/2026, docs/da-fare-studente.md). Requisiti: RF-31, RNF-11, RNF-19.
--
-- Lo studente vede chi c'è nella sua classe: il formatore e i compagni, solo con nome e cognome.
-- Mai il codice (identifica lo studente nel visore e nei risultati) e mai i risultati dei compagni.
-- Per questo non si apre la tabella profiles ai compagni: una funzione restituisce solo i nomi.

create function public.class_people(p_class_id uuid)
returns table (kind text, first_name text, last_name text, is_me boolean)
language sql
stable
security definer
set search_path = ''
as $$
  select 'trainer'::text, null::text, p.display_name, p.id = (select auth.uid())
    from public.classes c
    join public.profiles p on p.id = c.trainer_id
   where c.id = p_class_id
     and (public.is_my_class(p_class_id) or public.is_class_trainer(p_class_id) or public.is_admin())
  union all
  select 'student'::text, p.first_name, p.last_name, p.id = (select auth.uid())
    from public.class_members m
    join public.profiles p on p.id = m.participant_id
   where m.class_id = p_class_id
     and (public.is_my_class(p_class_id) or public.is_class_trainer(p_class_id) or public.is_admin());
$$;

comment on function public.class_people(uuid) is
  'Chi c''è nella classe: formatore e studenti, solo nome e cognome, per chi ne fa parte (RF-31). Mai codici né risultati (RNF-11, RNF-19).';

revoke execute on function public.class_people(uuid) from public, anon;
grant execute on function public.class_people(uuid) to authenticated;
