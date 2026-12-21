-- Migrazione 19: colore e disegno della classe (punto 4 di docs/da-fare.md, RF-31).
-- Ogni classe ha una tinta e un disegno della copertina, scelti fra 6 e 6 (DESIGN.md, "Tinte
-- delle classi"). Si assegnano in automatico alla creazione e il formatore li cambia con il
-- pennello; li modifica solo lui, con la regola classes_update_own che c'è già (RF-22).

alter table public.classes
  add column cover_tint    smallint,
  add column cover_drawing smallint;

comment on column public.classes.cover_tint is
  'Tinta della copertina, 0-5: Blu, Arancione, Verde, Giallo, Rosa, Notte (dashboard/src/lib/tinte.ts).';
comment on column public.classes.cover_drawing is
  'Disegno della copertina, 0-5: Casco, Furgone, Scatole, Cono, Muletto, Fabbrica (dashboard/src/lib/tinte.ts).';

-- Le classi già create tengono l'aspetto che la dashboard ricavava dal loro id (FNV-1a, come
-- classLook in dashboard/src/lib/tinte.ts): nessuna classe cambia colore.
create function pg_temp.fnv1a(p_text text) returns bigint
language plpgsql immutable as $$
declare
  h bigint := 2166136261;
  i integer;
begin
  for i in 1 .. length(p_text) loop
    h := (h # ascii(substr(p_text, i, 1))) * 16777619 % 4294967296;
  end loop;
  return h;
end;
$$;

update public.classes
set cover_tint    = (pg_temp.fnv1a(id::text) % 6)::smallint,
    cover_drawing = ((pg_temp.fnv1a(id::text) / 6) % 6)::smallint;

-- Le classi nuove partono da un aspetto a caso, se la dashboard non ne sceglie uno.
alter table public.classes
  alter column cover_tint    set default floor(random() * 6)::smallint,
  alter column cover_drawing set default floor(random() * 6)::smallint,
  alter column cover_tint    set not null,
  alter column cover_drawing set not null,
  add constraint classes_cover_tint_range    check (cover_tint between 0 and 5),
  add constraint classes_cover_drawing_range check (cover_drawing between 0 and 5);
