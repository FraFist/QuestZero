-- Migrazione 15: situazione scelta dal formatore, variante scelta dal visore (RF-37).
-- Requisiti: RF-37, RNF-14 (docs/requisiti.md); contratto: docs/eventi-xapi.md 0.9
-- ("Situazione" e "Variante" in Concetti, "Avvio sul visore", scenario.started, catalogo).
--
-- Situazione = cosa prende fuoco nel magazzino (es. "ciabatta-imballaggi"). L'elenco sta nel
-- catalogo dello scenario (campo facoltativo "situations"): una situazione nuova si pubblica
-- con una nuova versione del catalogo, senza toccare backend o dashboard (RNF-14).
-- Il magazzino resta UNO scenario: classi, materiale di studio e riepiloghi non cambiano.
--
-- Il formatore sceglie la situazione quando crea la sessione; se non ne sceglie una
-- ("Casuale") la estrae qui il database, subito, e il formatore vede quale è uscita.
-- Il visore la riceve da "pair". A ogni tentativo il visore sceglie anche una variante
-- (es. quale banco) e manda situazione e variante in scenario.started: si salvano nel tentativo.
--
-- La classe può limitare le situazioni proponibili (classes.situation_ids, RF-39): in quel caso
-- il formatore sceglie solo tra quelle e "Casuale" estrae solo tra quelle.
--
-- Inoltre "pair" restituisce l'ultimo seq e l'ultimo numero di tentativo già salvati, così la
-- numerazione non riparte da 1 quando la sessione continua su un altro visore.

-- ---------------------------------------------------------------------------
-- Catalogo: forma di "situations" (facoltativo)
-- ---------------------------------------------------------------------------
-- true se "situations" manca, oppure è un elenco di { "id": "<formato id>", "label": "<testo>" }
-- con id tutti diversi. Immutabile: si può usare in un CHECK.
create function public.catalog_situations_valid(p_catalog jsonb)
returns boolean
language plpgsql
immutable
set search_path = ''
as $$
declare
  v_list jsonb := p_catalog -> 'situations';
  v_item jsonb;
  v_ids  text[] := '{}';
begin
  if v_list is null or v_list = 'null'::jsonb then
    return true;
  end if;
  if jsonb_typeof(v_list) <> 'array' then
    return false;
  end if;
  for v_item in select * from jsonb_array_elements(v_list) loop
    if jsonb_typeof(v_item) <> 'object'
       or jsonb_typeof(v_item -> 'id') is distinct from 'string'
       or jsonb_typeof(v_item -> 'label') is distinct from 'string'
       or not (v_item ->> 'id') ~ '^[a-z0-9][a-z0-9-]{0,63}$'
       or (v_item ->> 'id') = any (v_ids) then
      return false;
    end if;
    v_ids := v_ids || (v_item ->> 'id');
  end loop;
  return true;
end;
$$;

alter table public.scenarios
  add constraint scenarios_catalog_situations
  check (coalesce(public.catalog_situations_valid(catalog), false));

-- ---------------------------------------------------------------------------
-- Sessione: situazione scelta dal formatore o estratta per "Casuale"
-- ---------------------------------------------------------------------------
alter table public.sessions
  add column situation_id text
    constraint sessions_situation_id_format check (situation_id ~ '^[a-z0-9][a-z0-9-]{0,63}$'),
  add column situation_random boolean not null default false;

comment on column public.sessions.situation_id is
  'Situazione della sessione (RF-37), id da "situations" del catalogo; null solo se lo scenario non ne ha.';
comment on column public.sessions.situation_random is
  'true se il formatore ha scelto "Casuale" e la situazione l''ha estratta il database.';

-- Il formatore sceglie la situazione quando crea la sessione (le colonne inseribili sono elencate).
grant insert (situation_id) on table public.sessions to authenticated;

-- ---------------------------------------------------------------------------
-- Classe: situazioni abilitate (RF-39)
-- ---------------------------------------------------------------------------
alter table public.classes
  add column situation_ids text[]
    constraint classes_situation_ids_valid check (
      situation_ids is null
      or (cardinality(situation_ids) between 1 and 50
          and array_to_string(situation_ids, ',') ~ '^[a-z0-9][a-z0-9-]{0,63}(,[a-z0-9][a-z0-9-]{0,63})*$')
    );

comment on column public.classes.situation_ids is
  'Situazioni abilitate per la classe (RF-39): solo queste in Nuova sessione e in "Casuale". null = tutte.';

-- Ogni situazione abilitata deve stare nel catalogo dello scenario della classe (in una versione
-- qualunque). Si può cambiare l'elenco: vale per le sessioni create dopo.
create function public.check_class_situations()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
declare
  v_id text;
begin
  if new.situation_ids is null then
    return new;
  end if;
  select array_agg(distinct x) into new.situation_ids from unnest(new.situation_ids) x;
  foreach v_id in array new.situation_ids loop
    if not exists (
      select 1
      from public.scenarios s,
           jsonb_array_elements(case jsonb_typeof(s.catalog -> 'situations')
                                  when 'array' then s.catalog -> 'situations'
                                  else '[]'::jsonb end) x
      where s.scenario_id = new.scenario_id
        and x ->> 'id' = v_id
    ) then
      raise exception 'Situazione % non presente nel catalogo dello scenario %', v_id, new.scenario_id
        using errcode = 'foreign_key_violation';
    end if;
  end loop;
  return new;
end;
$$;

create trigger classes_check_situations
  before insert or update of situation_ids on public.classes
  for each row execute function public.check_class_situations();

-- Alla creazione: una situazione scelta deve stare nel catalogo dello scenario (in una versione
-- qualunque) e, se la classe le limita, tra quelle della classe; senza scelta se ne estrae una
-- dalla versione più recente, tra quelle abilitate. Poi non si cambia: il visore l'ha già
-- ricevuta con l'abbinamento.
create function public.check_session_situation()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
declare
  v_allowed text[];
begin
  if tg_op = 'UPDATE' then
    if new.situation_id is distinct from old.situation_id
       or new.situation_random is distinct from old.situation_random then
      raise exception 'La situazione di una sessione non si modifica'
        using errcode = 'check_violation';
    end if;
    return new;
  end if;

  if new.class_id is not null then
    select c.situation_ids into v_allowed from public.classes c where c.id = new.class_id;
  end if;

  if new.situation_id is null then
    -- "Casuale": estrazione tra le situazioni della versione più recente del catalogo.
    select x ->> 'id' into new.situation_id
    from (
      select s.catalog
      from public.scenarios s
      where s.scenario_id = new.scenario_id
      order by s.published_at desc
      limit 1
    ) c,
    jsonb_array_elements(case jsonb_typeof(c.catalog -> 'situations')
                           when 'array' then c.catalog -> 'situations'
                           else '[]'::jsonb end) x
    where v_allowed is null or (x ->> 'id') = any (v_allowed)
    order by random()
    limit 1;
    new.situation_random := new.situation_id is not null;
    return new;
  end if;

  new.situation_random := false;
  if v_allowed is not null and not (new.situation_id = any (v_allowed)) then
    raise exception 'Situazione % non abilitata per la classe', new.situation_id
      using errcode = 'check_violation';
  end if;
  if not exists (
    select 1
    from public.scenarios s,
         jsonb_array_elements(case jsonb_typeof(s.catalog -> 'situations')
                                when 'array' then s.catalog -> 'situations'
                                else '[]'::jsonb end) x
    where s.scenario_id = new.scenario_id
      and x ->> 'id' = new.situation_id
  ) then
    raise exception 'Situazione % non presente nel catalogo dello scenario %',
      new.situation_id, new.scenario_id
      using errcode = 'foreign_key_violation';
  end if;
  return new;
end;
$$;

create trigger sessions_check_situation
  before insert or update on public.sessions
  for each row execute function public.check_session_situation();

-- ---------------------------------------------------------------------------
-- Tentativo: situazione e variante giocate (dall'evento scenario.started)
-- ---------------------------------------------------------------------------
alter table public.attempts
  add column situation_id text,
  add column variant_id text;

comment on column public.attempts.situation_id is
  'Situazione giocata (RF-37), da payload.situationId di scenario.started.';
comment on column public.attempts.variant_id is
  'Variante estratta dal visore per il tentativo (RF-37), da payload.variantId di scenario.started.';

-- ingest_events salva l'evento scenario.started e subito dopo crea il tentativo: qui si
-- copiano situazione e variante dall'evento, senza riscrivere ingest_events. Come per gli
-- altri ID il backend non le controlla sul catalogo (RNF-14).
create function public.attempt_situation_from_event()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
declare
  v_payload jsonb;
begin
  select e.payload into v_payload
  from public.events e
  where e.attempt_id = new.id
    and e.session_id = new.session_id
    and e.type = 'scenario.started'
  limit 1;
  new.situation_id := coalesce(new.situation_id, v_payload ->> 'situationId');
  new.variant_id   := coalesce(new.variant_id, v_payload ->> 'variantId');
  return new;
end;
$$;

create trigger attempts_situation_from_event
  before insert on public.attempts
  for each row execute function public.attempt_situation_from_event();

-- ---------------------------------------------------------------------------
-- Abbinamento: in più situationId, lastSeq, lastAttemptNumber (contratto 0.9).
-- Uguale alla migrazione 3 tranne la risposta.
-- ---------------------------------------------------------------------------
create or replace function public.pair_device(p_code text)
returns jsonb
language plpgsql
volatile
security definer
set search_path = ''
as $$
declare
  v_pairing_id bigint;
  v_session_id uuid;
  v_session    public.sessions;
  v_token      text;
begin
  delete from public.pairing_failures f where f.failed_at < now() - interval '10 minutes';

  if (select count(*) from public.pairing_failures) >= 20 then
    return jsonb_build_object('error', 'too_many_attempts');
  end if;

  select p.id, p.session_id into v_pairing_id, v_session_id
  from public.session_pairings p
  join public.sessions s on s.id = p.session_id
  where p.code_hash = public.sha256_hex(coalesce(p_code, ''))
    and p.used_at is null
    and p.expires_at > now()
    and s.status <> 'closed'
  for update of p;

  if v_pairing_id is null then
    insert into public.pairing_failures default values;
    return jsonb_build_object('error', 'invalid_code');
  end if;

  select * into v_session from public.sessions s where s.id = v_session_id;

  update public.session_pairings set used_at = now() where id = v_pairing_id;

  if v_session.status = 'waiting' then
    update public.sessions set status = 'active' where id = v_session.id;
  end if;

  v_token := encode(extensions.gen_random_bytes(32), 'hex');
  insert into public.session_tokens (token_hash, session_id)
  values (public.sha256_hex(v_token), v_session.id);

  -- Nessun dato del partecipante nella risposta (RNF-19).
  return jsonb_build_object(
    'sessionId',            v_session.id,
    'sessionToken',         v_token,
    'scenarioId',           v_session.scenario_id,
    'situationId',          v_session.situation_id,
    'privacyRequired',      public.privacy_required(v_session.participant_id),
    'privacyNoticeVersion', public.current_privacy_notice_version(),
    'lastSeq',              coalesce((select max(e.seq) from public.events e
                                      where e.session_id = v_session.id), 0),
    'lastAttemptNumber',    coalesce((select max(a.attempt_number) from public.attempts a
                                      where a.session_id = v_session.id), 0)
  );
end;
$$;

revoke execute on function public.pair_device(text) from public, anon, authenticated;
grant execute on function public.pair_device(text) to service_role;
