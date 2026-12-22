-- Migrazione 25: descrizione ed email di contatto del formatore (decisione di Francesco del
-- 22/12/2026). Requisiti: RF-45, RF-44, RNF-11.
--
-- Il formatore scrive, se vuole, una breve descrizione e un'email per farsi contattare. Le vedono
-- lui, l'amministratore e chi è nelle sue classi. L'email è diversa da quella con cui si entra:
-- quella resta nel sistema di autenticazione e qui non si copia mai da sola.

alter table public.profiles
  add column bio text,
  add column contact_email text;

alter table public.profiles
  add constraint profiles_contacts_only_staff
    check ((bio is null and contact_email is null) or role <> 'participant'),
  add constraint profiles_bio_format
    check (bio is null or (bio = btrim(bio) and char_length(bio) between 1 and 280)),
  add constraint profiles_contact_email_format
    check (contact_email is null
           or (contact_email ~ '^[^@[:space:]]+@[^@[:space:]]+\.[^@[:space:]]+$' and char_length(contact_email) <= 254));

comment on column public.profiles.bio is 'Breve descrizione del formatore, facoltativa, letta da chi è nelle sue classi (RF-45).';
comment on column public.profiles.contact_email is
  'Email di contatto scritta dal formatore, facoltativa (RF-45). Non è quella di accesso.';

-- Il formatore cambia solo i propri contatti; un testo vuoto li toglie.
create function public.set_my_contacts(p_bio text, p_contact_email text)
returns boolean
language plpgsql
security definer
set search_path = ''
as $$
begin
  update public.profiles p
     set bio = nullif(btrim(coalesce(p_bio, '')), ''),
         contact_email = nullif(btrim(coalesce(p_contact_email, '')), '')
   where p.id = (select auth.uid())
     and p.role = 'trainer';
  return found;
end;
$$;

comment on function public.set_my_contacts(text, text) is
  'Il formatore scrive o toglie la propria descrizione e la propria email di contatto; nient''altro (RF-45).';
revoke execute on function public.set_my_contacts(text, text) from public, anon;
grant execute on function public.set_my_contacts(text, text) to authenticated;

-- La scheda Partecipanti (migrazione 24) mostra anche i contatti dei formatori.
drop function public.class_people(uuid);
create function public.class_people(p_class_id uuid)
returns table (kind text, first_name text, last_name text, is_me boolean, bio text, contact_email text, organization text)
language sql
stable
security definer
set search_path = ''
as $$
  select 'trainer'::text, null::text, p.display_name, p.id = (select auth.uid()), p.bio, p.contact_email, o.name
    from public.classes c
    join public.profiles p on p.id = c.trainer_id
    left join public.organizations o on o.id = p.organization_id
   where c.id = p_class_id
     and (public.is_my_class(p_class_id) or public.is_class_trainer(p_class_id) or public.is_admin())
  union all
  select 'student'::text, p.first_name, p.last_name, p.id = (select auth.uid()), null::text, null::text, null::text
    from public.class_members m
    join public.profiles p on p.id = m.participant_id
   where m.class_id = p_class_id
     and (public.is_my_class(p_class_id) or public.is_class_trainer(p_class_id) or public.is_admin());
$$;

comment on function public.class_people(uuid) is
  'Chi c''è nella classe, per chi ne fa parte: formatori con ente e contatti che hanno scritto, studenti con solo nome e cognome (RF-44, RF-45). Mai codici né risultati (RNF-11, RNF-19).';
revoke execute on function public.class_people(uuid) from public, anon;
grant execute on function public.class_people(uuid) to authenticated;
