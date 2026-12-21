-- Migrazione 18: eliminare una classe archiviata (punto 2 di docs/da-fare.md, RF-31, RF-22).
-- Si elimina solo una classe archiviata, e solo dal suo formatore. Con la classe spariscono
-- iscrizioni e incontri (già "on delete cascade"); studenti, sessioni e tentativi restano, con le
-- sessioni senza classe. Prima una classe con sessioni non si poteva eliminare.

-- Le sessioni della classe eliminata restano, senza classe.
alter table public.sessions drop constraint sessions_class_id_fkey;
alter table public.sessions
  add constraint sessions_class_id_fkey
  foreign key (class_id) references public.classes (id) on delete set null;

-- La classe di una sessione resta fissa: l'unico cambio ammesso è il passaggio a "nessuna classe"
-- quando la classe non esiste più, cioè quello fatto dall'eliminazione qui sopra.
create or replace function public.check_session_class()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  if tg_op = 'UPDATE' then
    if new.class_id is distinct from old.class_id then
      if new.class_id is null
         and not exists (select 1 from public.classes c where c.id = old.class_id) then
        return new;
      end if;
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

-- Il formatore elimina solo le proprie classi archiviate: una classe attiva va prima archiviata.
drop policy classes_delete_own on public.classes;
create policy classes_delete_own on public.classes
  for delete to authenticated
  using (trainer_id = (select auth.uid()) and archived_at is not null);
