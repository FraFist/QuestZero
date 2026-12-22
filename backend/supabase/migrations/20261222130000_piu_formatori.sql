-- Migrazione 26: più formatori per classe (decisione di Francesco del 22/12/2026).
-- Requisiti: RF-46, RF-22, RF-31, RF-44, RNF-11.
--
-- La classe ha sempre un formatore principale (classes.trainer_id), che la crea, iscrive i propri
-- studenti, avvia le sessioni VR, la archivia e la elimina. Può aggiungere colleghi dello stesso
-- ente: gestiscono incontri e annunci e vedono i risultati di QUELLA classe, niente altro degli
-- studenti. Il formatore principale toglie un collega; un collega può anche uscire da solo.

create table public.class_trainers (
  class_id   uuid not null references public.classes (id) on delete cascade,
  trainer_id uuid not null references public.profiles (id) on delete cascade,
  added_at   timestamptz not null default now(),
  primary key (class_id, trainer_id)
);
create index class_trainers_trainer_id_idx on public.class_trainers (trainer_id);
comment on table public.class_trainers is
  'Colleghi aggiunti a una classe dal formatore principale, che resta in classes.trainer_id (RF-46).';

-- Il formatore principale. Prima della migrazione 26 lo diceva is_class_trainer.
create function public.is_class_owner(p_class_id uuid)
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
comment on function public.is_class_owner(uuid) is 'Vero per il formatore principale della classe (RF-46).';
revoke execute on function public.is_class_owner(uuid) from public, anon;
grant execute on function public.is_class_owner(uuid) to authenticated;

-- Da qui is_class_trainer vale per il principale e per i colleghi: incontri, annunci e
-- Partecipanti (che la usano già) si aprono ai colleghi senza cambiare le loro regole.
create or replace function public.is_class_trainer(p_class_id uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1 from public.classes c
    where c.id = p_class_id and c.trainer_id = (select auth.uid())
  ) or exists (
    select 1 from public.class_trainers t
    where t.class_id = p_class_id and t.trainer_id = (select auth.uid())
  );
$$;
comment on function public.is_class_trainer(uuid) is
  'Vero per il formatore principale della classe e per i colleghi aggiunti (RF-46).';

-- Un collega è un formatore dello stesso ente del principale, e non il principale stesso.
create function public.check_class_trainer()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  if not exists (
    select 1
      from public.classes c
      join public.profiles o on o.id = c.trainer_id
      join public.profiles p on p.id = new.trainer_id
     where c.id = new.class_id
       and p.role = 'trainer'
       and p.id <> o.id
       and p.organization_id = o.organization_id
  ) then
    raise exception 'Nella classe si aggiungono solo altri formatori dello stesso ente'
      using errcode = 'check_violation';
  end if;
  return new;
end;
$$;
revoke execute on function public.check_class_trainer() from public, anon, authenticated;

create trigger class_trainers_check
  before insert or update on public.class_trainers
  for each row execute function public.check_class_trainer();

-- Se un formatore cambia ente o ruolo, i legami tra formatori di enti diversi si sciolgono.
create function public.leave_shared_classes()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  delete from public.class_trainers t
  using public.classes c, public.profiles o, public.profiles p
  where t.class_id = c.id
    and o.id = c.trainer_id
    and p.id = t.trainer_id
    and (t.trainer_id = new.id or c.trainer_id = new.id)
    and (p.role <> 'trainer' or p.organization_id is distinct from o.organization_id or p.organization_id is null);
  return null;
end;
$$;
revoke execute on function public.leave_shared_classes() from public, anon, authenticated;

create trigger profiles_leave_shared_classes
  after update of organization_id, role on public.profiles
  for each row
  when (old.organization_id is distinct from new.organization_id or old.role is distinct from new.role)
  execute function public.leave_shared_classes();

alter table public.class_trainers enable row level security;
revoke all on public.class_trainers from anon, authenticated;
grant select, insert, delete on public.class_trainers to authenticated;
grant all on public.class_trainers to service_role;

create policy class_trainers_select on public.class_trainers
  for select to authenticated
  using (public.is_admin() or public.is_class_trainer(class_id));
create policy class_trainers_insert on public.class_trainers
  for insert to authenticated
  with check (public.is_class_owner(class_id));
create policy class_trainers_delete on public.class_trainers
  for delete to authenticated
  using (trainer_id = (select auth.uid()) or public.is_class_owner(class_id));

-- Iscrivere e togliere studenti resta del formatore principale: sono i suoi studenti.
alter policy class_members_insert on public.class_members with check (public.is_class_owner(class_id));
alter policy class_members_delete on public.class_members using (public.is_class_owner(class_id));

-- Il collega vede la classe. Modificarla, archiviarla ed eliminarla resta del principale.
alter policy classes_select on public.classes
  using (trainer_id = (select auth.uid()) or public.is_admin() or public.is_my_class(id) or public.is_class_trainer(id));

-- Risultati: il collega vede le sessioni della classe condivisa (e quindi tentativi ed errori),
-- non le altre sessioni degli stessi studenti. Non le modifica e non genera codici.
alter policy sessions_select on public.sessions
  using (trainer_id = (select auth.uid())
         or participant_id = (select auth.uid())
         or public.is_admin()
         or (class_id is not null and public.is_class_trainer(class_id)));

create or replace function public.can_see_session(p_session_id uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1 from public.sessions s
    where s.id = p_session_id
      and (s.trainer_id = (select auth.uid())
           or s.participant_id = (select auth.uid())
           or (s.class_id is not null and public.is_class_trainer(s.class_id)))
  ) or public.is_admin();
$$;

-- Vero se lo studente è iscritto a una classe in cui chi ha fatto il login è un collega.
create function public.is_shared_student(p_student_id uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1
      from public.class_members m
      join public.class_trainers t on t.class_id = m.class_id
     where m.participant_id = p_student_id
       and t.trainer_id = (select auth.uid())
  );
$$;
comment on function public.is_shared_student(uuid) is
  'Vero per gli studenti delle classi in cui il formatore è stato aggiunto come collega (RF-46).';
revoke execute on function public.is_shared_student(uuid) from public, anon;
grant execute on function public.is_shared_student(uuid) to authenticated;

alter policy profiles_select on public.profiles
  using (id = (select auth.uid())
         or public.is_admin()
         or (role = 'participant' and (trainer_id = (select auth.uid()) or public.is_shared_student(id))));

-- Quiz d'ingresso: solo quello del corso della classe condivisa.
create function public.is_shared_course_student(p_student_id uuid, p_course_id text)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1
      from public.class_members m
      join public.class_trainers t on t.class_id = m.class_id
      join public.classes c on c.id = m.class_id
     where m.participant_id = p_student_id
       and c.course_id = p_course_id
       and t.trainer_id = (select auth.uid())
  );
$$;
revoke execute on function public.is_shared_course_student(uuid, text) from public, anon;
grant execute on function public.is_shared_course_student(uuid, text) to authenticated;

alter policy entry_quiz_results_select on public.entry_quiz_results
  using (participant_id = (select auth.uid())
         or public.is_admin()
         or public.is_my_student(participant_id)
         or public.is_shared_course_student(participant_id, course_id));

-- Studenti e formatori leggono il profilo dei formatori delle proprie classi e di chi ha scritto
-- nelle loro bacheche (migrazione 23): ora anche dei colleghi, e anche tra colleghi.
create or replace function public.is_staff_of_my_classes(p_profile uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  with mine as (
    select m.class_id from public.class_members m where m.participant_id = (select auth.uid())
    union
    select c.id from public.classes c where c.trainer_id = (select auth.uid())
    union
    select t.class_id from public.class_trainers t where t.trainer_id = (select auth.uid())
  )
  select exists (select 1 from mine join public.classes c on c.id = mine.class_id where c.trainer_id = p_profile)
      or exists (select 1 from mine join public.class_trainers t on t.class_id = mine.class_id where t.trainer_id = p_profile)
      or exists (select 1 from mine join public.class_posts p on p.class_id = mine.class_id where p.author_id = p_profile);
$$;
comment on function public.is_staff_of_my_classes(uuid) is
  'Studente o formatore: vero per i formatori delle proprie classi e per chi scrive nelle loro bacheche (RF-31, RF-42, RF-46).';

-- Colleghi che il formatore principale può aggiungere: solo nome, solo stesso ente.
create function public.class_trainer_candidates(p_class_id uuid)
returns table (id uuid, display_name text)
language sql
stable
security definer
set search_path = ''
as $$
  select p.id, p.display_name
    from public.classes c
    join public.profiles o on o.id = c.trainer_id
    join public.profiles p on p.organization_id = o.organization_id and p.role = 'trainer' and p.id <> o.id
   where c.id = p_class_id
     and c.trainer_id = (select auth.uid())
     and not exists (select 1 from public.class_trainers t where t.class_id = c.id and t.trainer_id = p.id)
   order by p.display_name;
$$;
comment on function public.class_trainer_candidates(uuid) is
  'Formatori dello stesso ente che il formatore principale può aggiungere alla classe (RF-46).';
revoke execute on function public.class_trainer_candidates(uuid) from public, anon;
grant execute on function public.class_trainer_candidates(uuid) to authenticated;

-- Partecipanti: anche i colleghi, con il principale per primo. L'id serve solo ai formatori
-- (aprire la scheda dello studente, togliere un collega): allo studente resta vuoto.
drop function public.class_people(uuid);
create function public.class_people(p_class_id uuid)
returns table (kind text, first_name text, last_name text, is_me boolean, bio text, contact_email text,
               organization text, person_id uuid, is_owner boolean)
language sql
stable
security definer
set search_path = ''
as $$
  with chi as (
    select public.is_class_trainer(p_class_id) or public.is_admin() as staff,
           public.is_my_class(p_class_id) as iscritto
  )
  select 'trainer'::text, null::text, p.display_name, p.id = (select auth.uid()), p.bio, p.contact_email, o.name,
         case when chi.staff then p.id end, p.id = c.trainer_id
    from chi
    join public.classes c on c.id = p_class_id
    join public.profiles p on p.id = c.trainer_id
      or exists (select 1 from public.class_trainers t where t.class_id = c.id and t.trainer_id = p.id)
    left join public.organizations o on o.id = p.organization_id
   where chi.staff or chi.iscritto
  union all
  select 'student'::text, p.first_name, p.last_name, p.id = (select auth.uid()), null::text, null::text, null::text,
         case when chi.staff then p.id end, false
    from chi
    join public.class_members m on m.class_id = p_class_id
    join public.profiles p on p.id = m.participant_id
   where chi.staff or chi.iscritto;
$$;
comment on function public.class_people(uuid) is
  'Chi c''è nella classe, per chi ne fa parte: formatori con ente e contatti che hanno scritto, studenti con solo nome e cognome (RF-44, RF-45, RF-46). Mai codici né risultati (RNF-11, RNF-19).';
revoke execute on function public.class_people(uuid) from public, anon;
grant execute on function public.class_people(uuid) to authenticated;
