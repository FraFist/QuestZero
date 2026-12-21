-- Migrazione 22: immagine propria nel banner della classe e immagine del profilo (punti 5 e 7 di
-- docs/da-fare.md). Requisiti: RF-31, RF-22, RNF-11.
--
-- Due spazi file privati di Supabase Storage, solo JPG, PNG e WebP:
-- - copertine: <id della classe>/<file>, fino a 10 MB. Le carica e le toglie il formatore della
--   classe; le vede chi vede la classe (il formatore, gli iscritti, l'amministratore).
-- - profili: <id della persona>/<file>, fino a 5 MB. Ognuno carica e toglie solo la propria;
--   la vede la persona stessa e l'amministratore.
-- La dashboard rimpicciolisce l'immagine prima di caricarla e la mostra con link firmati, che
-- scadono. I file si cancellano dalla dashboard (Storage non permette di cancellarli in SQL):
-- quando si cambia o si toglie l'immagine e prima di eliminare una classe.

insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types) values
  ('copertine', 'copertine', false, 10485760, array['image/jpeg', 'image/png', 'image/webp']),
  ('profili',   'profili',   false, 5242880,  array['image/jpeg', 'image/png', 'image/webp'])
on conflict (id) do nothing;

-- Classe: percorso del file e posizione verticale (0 in alto, 100 in basso).
alter table public.classes
  add column cover_image    text,
  add column cover_position smallint not null default 50;
alter table public.classes add constraint classes_cover_image_path
  check (cover_image is null or (starts_with(cover_image, id::text || '/') and char_length(cover_image) <= 200));
alter table public.classes add constraint classes_cover_position_range
  check (cover_position between 0 and 100);

comment on column public.classes.cover_image is
  'Immagine propria del banner nello spazio file copertine (<id classe>/<file>); null = colore e disegno.';
comment on column public.classes.cover_position is
  'Posizione verticale dell''immagine del banner, da 0 (in alto) a 100 (in basso).';

-- Profilo: percorso dell'immagine nello spazio file profili.
alter table public.profiles add column avatar_path text;
alter table public.profiles add constraint profiles_avatar_path
  check (avatar_path is null or (starts_with(avatar_path, id::text || '/') and char_length(avatar_path) <= 200));

comment on column public.profiles.avatar_path is
  'Immagine del profilo nello spazio file profili (<id>/<file>); null = iniziali.';

-- Regole dei file delle copertine. Chi vede la classe lo decidono le regole di classes (RLS).
-- objects.name è il nome del file: senza il nome della tabella sarebbe il nome della classe.
create policy copertine_select on storage.objects
  for select to authenticated
  using (
    bucket_id = 'copertine'
    and exists (select 1 from public.classes c where c.id::text = (storage.foldername(objects.name))[1])
  );

create policy copertine_insert on storage.objects
  for insert to authenticated
  with check (
    bucket_id = 'copertine'
    and exists (
      select 1 from public.classes c
      where c.id::text = (storage.foldername(objects.name))[1] and c.trainer_id = (select auth.uid())
    )
  );

create policy copertine_delete on storage.objects
  for delete to authenticated
  using (
    bucket_id = 'copertine'
    and exists (
      select 1 from public.classes c
      where c.id::text = (storage.foldername(objects.name))[1] and c.trainer_id = (select auth.uid())
    )
  );

-- Regole dei file dei profili.
create policy profili_select on storage.objects
  for select to authenticated
  using (
    bucket_id = 'profili'
    and ((storage.foldername(name))[1] = (select auth.uid())::text or public.is_admin())
  );

create policy profili_insert on storage.objects
  for insert to authenticated
  with check (bucket_id = 'profili' and (storage.foldername(name))[1] = (select auth.uid())::text);

create policy profili_delete on storage.objects
  for delete to authenticated
  using (bucket_id = 'profili' and (storage.foldername(name))[1] = (select auth.uid())::text);

-- Formatore o amministratore: mette o toglie la propria immagine del profilo. Nient'altro del
-- profilo cambia così (RF-22).
create function public.set_my_avatar(p_path text)
returns boolean
language plpgsql
security definer
set search_path = ''
as $$
begin
  update public.profiles p
     set avatar_path = nullif(btrim(coalesce(p_path, '')), '')
   where p.id = (select auth.uid())
     and p.role in ('trainer', 'admin');
  return found;
end;
$$;

comment on function public.set_my_avatar(text) is
  'Formatore o amministratore: mette o toglie la propria immagine del profilo; nient''altro (RF-22).';

revoke execute on function public.set_my_avatar(text) from public, anon;
grant execute on function public.set_my_avatar(text) to authenticated;
