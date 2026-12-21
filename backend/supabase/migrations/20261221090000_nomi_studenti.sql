-- Migrazione 17: nome e cognome degli studenti.
-- Requisiti: RF-20, RF-22, RNF-19 (docs/requisiti.md); punti 1 e 17 di docs/da-fare.md.
--
-- Nelle pagine del formatore lo studente si riconosce dal nome, non solo dal codice. Il nome
-- resta però dentro la dashboard: visore, eventi e xAPI continuano a usare solo il codice
-- (RNF-19). Nessuna vista dei tentativi e nessuna funzione del visore legge queste colonne.
-- - Due campi, nome e cognome, entrambi pieni o entrambi vuoti. Gli studenti già registrati
--   restano senza nome: la dashboard mostra il codice finché il nome non viene aggiunto.
-- - Il nome lo scrivono il formatore dello studente e l'amministratore, con la funzione
--   set_student_name: nient'altro del profilo (codice, ruolo, formatore) cambia così.

alter table public.profiles
  add column first_name text,
  add column last_name  text;

comment on column public.profiles.first_name is
  'Nome dello studente, solo per la dashboard. Mai nel visore né in xAPI (RNF-19).';
comment on column public.profiles.last_name is
  'Cognome dello studente, solo per la dashboard. Mai nel visore né in xAPI (RNF-19).';

-- Per ora il nome in due campi è solo degli studenti: formatori e amministratori hanno
-- display_name (migrazione 10).
alter table public.profiles add constraint profiles_student_name_only_participants
  check ((first_name is null and last_name is null) or role = 'participant');

-- Nome e cognome insieme, senza spazi ai lati, né vuoti né lunghissimi.
alter table public.profiles add constraint profiles_student_name_pair
  check ((first_name is null) = (last_name is null));
alter table public.profiles add constraint profiles_student_name_format
  check (
    (first_name is null or (first_name = btrim(first_name) and char_length(first_name) between 1 and 60))
    and (last_name is null or (last_name = btrim(last_name) and char_length(last_name) between 1 and 60))
  );

-- Il formatore dello studente (o l'amministratore) scrive o toglie nome e cognome.
-- Con nome e cognome vuoti il nome si toglie. Restituisce false se lo studente non è suo.
create function public.set_student_name(p_student_id uuid, p_first_name text, p_last_name text)
returns boolean
language plpgsql
security definer
set search_path = ''
as $$
declare
  v_first text := nullif(btrim(coalesce(p_first_name, '')), '');
  v_last  text := nullif(btrim(coalesce(p_last_name, '')), '');
begin
  if (v_first is null) <> (v_last is null) then
    raise exception 'Scrivi sia il nome sia il cognome'
      using errcode = 'check_violation';
  end if;
  update public.profiles p
     set first_name = v_first, last_name = v_last
   where p.id = p_student_id
     and p.role = 'participant'
     and (p.trainer_id = (select auth.uid()) or public.is_admin());
  return found;
end;
$$;

comment on function public.set_student_name(uuid, text, text) is
  'Il formatore dello studente o l''amministratore cambia nome e cognome; nient''altro (RF-22).';

revoke execute on function public.set_student_name(uuid, text, text) from public, anon;
grant execute on function public.set_student_name(uuid, text, text) to authenticated;
