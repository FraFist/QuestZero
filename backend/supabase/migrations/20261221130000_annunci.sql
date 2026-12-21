-- Migrazione 21: annunci nella bacheca della classe (punto 3 di docs/da-fare.md).
-- Requisiti: RF-42 (nuovo), RF-31, RF-34, RF-22, RNF-11.
--
-- Il formatore della classe scrive tre tipi di annuncio:
-- - avviso: un messaggio;
-- - incontro: crea un vero incontro in class_meetings (RF-34), che compare anche nel Calendario
--   e nel percorso dello studente; i dati dell'incontro (giorno, ora, luogo, nota) restano lì;
-- - lezione: consiglia una lezione del materiale di studio, con un messaggio facoltativo. La
--   lezione resta facoltativa: è solo un suggerimento.
-- Gli iscritti alla classe leggono gli annunci; nessuno li modifica. Il formatore li elimina:
-- eliminando l'annuncio di un incontro si elimina anche l'incontro (decisione di Francesco,
-- 21/12/2026) e, al contrario, eliminando l'incontro dal Calendario sparisce il suo annuncio.
-- In una classe archiviata non si scrivono annunci.

-- Serve per legare l'annuncio all'incontro della stessa classe con una sola chiave esterna.
alter table public.class_meetings add constraint class_meetings_id_class_key unique (id, class_id);

create table public.class_posts (
  id         uuid primary key default gen_random_uuid(),
  class_id   uuid not null references public.classes (id) on delete cascade,
  author_id  uuid default auth.uid() references public.profiles (id) on delete set null,
  kind       text not null check (kind in ('avviso', 'incontro', 'lezione')),
  body       text,
  meeting_id uuid,
  lesson_id  text,
  created_at timestamptz not null default now(),

  constraint class_posts_meeting_same_class foreign key (meeting_id, class_id)
    references public.class_meetings (id, class_id) on delete cascade,
  constraint class_posts_body_format
    check (body is null or (body = btrim(body) and char_length(body) between 1 and 2000)),
  constraint class_posts_lesson_format
    check (lesson_id is null or char_length(lesson_id) between 1 and 100),
  constraint class_posts_kind_fields check (
    case kind
      when 'avviso'   then body is not null and meeting_id is null and lesson_id is null
      when 'incontro' then meeting_id is not null and lesson_id is null and body is null
      when 'lezione'  then lesson_id is not null and meeting_id is null
    end
  )
);

comment on table public.class_posts is
  'Annunci della bacheca di una classe (RF-42): avviso, nuovo incontro, lezione consigliata. Li scrive il formatore della classe, li leggono gli iscritti.';

create index class_posts_class_idx on public.class_posts (class_id, created_at desc);
create index class_posts_meeting_idx on public.class_posts (meeting_id) where meeting_id is not null;

alter table public.class_posts enable row level security;
revoke all on table public.class_posts from anon;
revoke truncate, update on table public.class_posts from authenticated;

create policy class_posts_select on public.class_posts
  for select to authenticated
  using (public.is_admin() or public.is_class_trainer(class_id) or public.is_my_class(class_id));

-- Scrive solo il formatore della classe, a proprio nome, e solo se la classe è attiva.
create policy class_posts_insert on public.class_posts
  for insert to authenticated
  with check (
    public.is_class_trainer(class_id)
    and author_id = (select auth.uid())
    and exists (select 1 from public.classes c where c.id = class_id and c.archived_at is null)
  );

create policy class_posts_delete on public.class_posts
  for delete to authenticated
  using (public.is_class_trainer(class_id));

-- Eliminando l'annuncio di un incontro si elimina anche l'incontro. Gira con i permessi di chi
-- elimina: le regole di class_meetings valgono comunque.
create function public.delete_post_meeting()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
  delete from public.class_meetings m where m.id = old.meeting_id;
  return old;
end;
$$;

create trigger class_posts_delete_meeting
  after delete on public.class_posts
  for each row when (old.meeting_id is not null)
  execute function public.delete_post_meeting();

-- Annuncio di un nuovo incontro: incontro e annuncio insieme, o nessuno dei due. Gira con i
-- permessi di chi chiama, quindi valgono le regole di class_meetings e di class_posts.
create function public.create_meeting_post(
  p_class_id  uuid,
  p_starts_at timestamptz,
  p_place     text,
  p_kind      text,
  p_note      text
)
returns uuid
language plpgsql
set search_path = ''
as $$
declare
  v_meeting uuid;
  v_post    uuid;
begin
  insert into public.class_meetings (class_id, starts_at, place, kind, note)
  values (p_class_id, p_starts_at, btrim(p_place), p_kind, nullif(btrim(coalesce(p_note, '')), ''))
  returning id into v_meeting;

  insert into public.class_posts (class_id, kind, meeting_id)
  values (p_class_id, 'incontro', v_meeting)
  returning id into v_post;

  return v_post;
end;
$$;

comment on function public.create_meeting_post(uuid, timestamptz, text, text, text) is
  'Crea un incontro (RF-34) e il suo annuncio nella bacheca (RF-42), insieme.';

revoke execute on function public.create_meeting_post(uuid, timestamptz, text, text, text) from public, anon;
grant execute on function public.create_meeting_post(uuid, timestamptz, text, text, text) to authenticated;
