-- Migrazione 31: partita guidata (RF-48, RF-49, RF-50).
-- Contratto: docs/eventi-xapi.md 0.12 ("guided" in pair e scenario.started, help.given,
-- "helps" in scenario.ended). Regole: docs/scenari/guida.md.
--
-- Il formatore sceglie se la sessione comincia con la guida. Ogni tentativo dice da sé se è
-- guidato: nella stessa sessione ce ne possono essere di guidati e no. Un tentativo guidato è un
-- allenamento: non ha esito, conta gli aiuti ricevuti e resta fuori dagli errori più frequenti.
-- Un visore che non conosce la guida continua a funzionare come prima.

alter table public.sessions
  add column guided boolean not null default false;
comment on column public.sessions.guided is
  'true se la sessione comincia con la guida (RF-49); vale per il primo tentativo.';
-- Si sceglie solo alla creazione: chi usa la dashboard non ha il permesso di cambiarla dopo.
grant insert (guided) on table public.sessions to authenticated;

alter table public.attempts
  add column guided boolean not null default false,
  add column helps_total integer not null default 0
    constraint attempts_helps_total_check check (helps_total >= 0),
  add constraint attempts_helps_only_guided check (guided or helps_total = 0);
comment on column public.attempts.guided is
  'Tentativo guidato (RF-48), da payload.guided di scenario.started: senza esito, fuori dalle percentuali.';
comment on column public.attempts.helps_total is
  'Aiuti ricevuti nel tentativo guidato (RF-50): cumulativo da help.given, poi "helps" di scenario.ended.';

-- L'esito c'è se e solo se il tentativo è completato e non guidato.
alter table public.attempts
  drop constraint attempts_outcome_only_when_completed,
  add constraint attempts_outcome_only_when_completed
    check ((outcome is null) = (end_reason is distinct from 'completed' or guided));

alter table public.events
  drop constraint events_type_check,
  add constraint events_type_check check (type in (
    'privacy.accepted', 'scenario.started', 'objective.completed', 'choice.made',
    'error.committed', 'safety_distance.violated', 'help.given', 'scenario.ended'));

-- ---------------------------------------------------------------------------
-- Abbinamento: come nella migrazione 29, con "guided" nella risposta (RF-49).
-- ---------------------------------------------------------------------------
create or replace function public.pair_device(p_code text, p_origin text default null)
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
  v_origin     text := public.sha256_hex(coalesce(nullif(btrim(p_origin), ''), 'sconosciuta'));
begin
  delete from public.pairing_failures f where f.failed_at < now() - interval '10 minutes';

  if (select count(*) from public.pairing_failures f where f.origin_hash = v_origin) >= 20
     or (select count(*) from public.pairing_failures) >= 200 then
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
    insert into public.pairing_failures (origin_hash) values (v_origin);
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
    'guided',               v_session.guided,
    'privacyRequired',      public.privacy_required(v_session.participant_id),
    'privacyNoticeVersion', public.current_privacy_notice_version(),
    'lastSeq',              coalesce((select max(e.seq) from public.events e
                                      where e.session_id = v_session.id), 0),
    'lastAttemptNumber',    coalesce((select max(a.attempt_number) from public.attempts a
                                      where a.session_id = v_session.id), 0)
  );
end;
$$;

-- ---------------------------------------------------------------------------
-- Eventi: come nella migrazione 16, con guida e aiuti (RF-50).
-- ---------------------------------------------------------------------------
create or replace function public.ingest_events(p_session_id uuid, p_items jsonb)
returns jsonb
language plpgsql
volatile
security definer
set search_path = ''
as $$
declare
  v_participant_id uuid;
  v_item           jsonb;
  v_event          jsonb;
  v_payload        jsonb;
  v_event_id       uuid;
  v_attempt_id     uuid;
  v_inserted       uuid;
  v_rows           integer;
  v_accepted       jsonb := '[]'::jsonb;
  v_rejected       jsonb := '[]'::jsonb;
begin
  select s.participant_id into v_participant_id
  from public.sessions s where s.id = p_session_id;
  -- Con l'ospite (RF-38) participant_id è null: la sessione esiste lo stesso.
  if not found then
    raise exception 'Sessione % inesistente', p_session_id using errcode = 'QZ404';
  end if;

  for v_item in select * from jsonb_array_elements(coalesce(p_items, '[]'::jsonb)) loop
    v_event      := v_item -> 'event';
    v_payload    := coalesce(v_event -> 'payload', '{}'::jsonb);
    v_event_id   := null;
    v_inserted   := null;

    begin
      v_event_id   := (v_event ->> 'eventId')::uuid;
      v_attempt_id := (v_event ->> 'attemptId')::uuid;

      if (v_event ->> 'sessionId')::uuid is distinct from p_session_id then
        raise exception 'sessionId diverso da quello del token';
      end if;

      insert into public.events (event_id, session_id, attempt_id, seq, type, schema_version,
                                 occurred_at, scenario_id, scenario_version, payload)
      values (v_event_id, p_session_id, v_attempt_id, (v_event ->> 'seq')::integer,
              v_event ->> 'type', (v_event ->> 'schemaVersion')::integer,
              (v_event ->> 'timestamp')::timestamptz, v_event ->> 'scenarioId',
              v_event ->> 'scenarioVersion', v_payload)
      on conflict (event_id) do nothing
      returning event_id into v_inserted;

      if v_inserted is null then
        -- Reinvio di un evento già salvato: va bene solo se è della stessa sessione.
        if not exists (select 1 from public.events e
                       where e.event_id = v_event_id and e.session_id = p_session_id) then
          raise exception 'eventId già usato in un''altra sessione';
        end if;
        v_accepted := v_accepted || to_jsonb(v_event_id);
        continue;
      end if;

      case v_event ->> 'type'
        when 'privacy.accepted' then
          -- L'ospite legge l'informativa nel visore, ma non c'è un profilo a cui legare l'accettazione.
          if v_participant_id is not null then
          insert into public.privacy_acceptances (participant_id, notice_version, accepted_at, source)
          values (v_participant_id, v_payload ->> 'privacyNoticeVersion',
                  (v_event ->> 'timestamp')::timestamptz, 'visore')
          on conflict (participant_id, notice_version) do nothing;
          end if;

        when 'scenario.started' then
          insert into public.attempts (id, session_id, attempt_number, scenario_id,
                                       scenario_version, client_version, started_at, guided)
          values (v_attempt_id, p_session_id, (v_payload ->> 'attemptNumber')::integer,
                  v_event ->> 'scenarioId', v_event ->> 'scenarioVersion',
                  v_payload ->> 'clientVersion', (v_event ->> 'timestamp')::timestamptz,
                  coalesce((v_payload ->> 'guided')::boolean, false));

        when 'objective.completed' then
          -- I totali sono cumulativi (contratto): greatest() tollera eventi arrivati in disordine.
          update public.attempts a
             set points_total         = greatest(a.points_total, (v_payload ->> 'pointsTotal')::integer),
                 objectives_completed = greatest(a.objectives_completed,
                                                 (v_payload ->> 'objectivesCompleted')::integer),
                 objectives_total     = (v_payload ->> 'objectivesTotal')::integer
           where a.id = v_attempt_id and a.session_id = p_session_id and a.ended_at is null;

        when 'choice.made' then
          update public.attempts a
             set points_total = greatest(a.points_total, (v_payload ->> 'pointsTotal')::integer)
           where a.id = v_attempt_id and a.session_id = p_session_id and a.ended_at is null;

        when 'error.committed', 'safety_distance.violated' then
          update public.attempts a
             set errors_total = greatest(a.errors_total, (v_payload ->> 'errorsTotal')::integer)
           where a.id = v_attempt_id and a.session_id = p_session_id and a.ended_at is null;

        when 'help.given' then
          update public.attempts a
             set helps_total = greatest(a.helps_total, (v_payload ->> 'helpsTotal')::integer)
           where a.id = v_attempt_id and a.session_id = p_session_id and a.ended_at is null and a.guided;
          if not exists (select 1 from public.attempts a
                         where a.id = v_attempt_id and a.session_id = p_session_id and a.guided) then
            raise exception 'help.given vale solo in un tentativo guidato';
          end if;

        when 'scenario.ended' then
          update public.attempts a
             set ended_at             = (v_event ->> 'timestamp')::timestamptz,
                 end_reason           = v_payload ->> 'reason',
                 outcome              = v_payload ->> 'outcome',
                 errors_total         = (v_payload -> 'indicators' ->> 'errors')::integer,
                 completion_time_ms   = (v_payload -> 'indicators' ->> 'completionTimeMs')::integer,
                 sequence_respected   = (v_payload -> 'indicators' ->> 'sequenceRespected')::boolean,
                 points_total         = (v_payload ->> 'pointsTotal')::integer,
                 level                = (v_payload ->> 'level')::integer,
                 objectives_completed = (v_payload ->> 'objectivesCompleted')::integer,
                 objectives_total     = (v_payload ->> 'objectivesTotal')::integer,
                 helps_total          = case when a.guided
                                          then coalesce((v_payload ->> 'helps')::integer, a.helps_total)
                                          else 0 end
           where a.id = v_attempt_id and a.session_id = p_session_id and a.ended_at is null;
          get diagnostics v_rows = row_count;
          if v_rows = 0 then
            raise exception 'Tentativo % sconosciuto o già concluso', v_attempt_id;
          end if;
      end case;

      insert into public.xapi_outbox (event_id, statement_id, statement)
      select v_event_id, (st ->> 'id')::uuid, st
      from jsonb_array_elements(coalesce(v_item -> 'statements', '[]'::jsonb)) st;

      v_accepted := v_accepted || to_jsonb(v_event_id);

    exception when others then
      -- Annulla solo questo evento (comprese le modifiche ai tentativi) e prosegue.
      v_rejected := v_rejected || jsonb_build_object(
        'eventId', coalesce(v_event_id::text, v_event ->> 'eventId'),
        'reason', sqlerrm);
    end;
  end loop;

  return jsonb_build_object('accepted', v_accepted, 'rejected', v_rejected);
end;
$$;

-- ---------------------------------------------------------------------------
-- Viste: stesse colonne di prima, le nuove in fondo.
-- ---------------------------------------------------------------------------
create or replace view public.attempt_overview
with (security_invoker = true)
as
select
  a.id                   as attempt_id,
  a.session_id,
  s.participant_id,
  s.trainer_id,
  p.participant_code,
  a.attempt_number,
  a.scenario_id,
  a.scenario_version,
  coalesce(sc.name, scl.name) as scenario_name,
  a.started_at,
  a.ended_at,
  a.end_reason,
  a.outcome,
  a.errors_total,
  a.points_total,
  a.level,
  a.completion_time_ms,
  a.sequence_respected,
  a.objectives_completed,
  a.objectives_total,
  s.class_id,
  a.critical_errors,
  -- Quale incendio si è giocato (RF-37); per i visori che non lo mandano vale quello della sessione.
  coalesce(a.situation_id, s.situation_id) as situation_id,
  public.catalog_label(a.scenario_id, a.scenario_version, 'situations',
                       coalesce(a.situation_id, s.situation_id)) as situation_label,
  a.guided,
  a.helps_total
from public.attempts a
join public.sessions s on s.id = a.session_id
left join public.profiles p on p.id = s.participant_id
left join public.scenarios sc
  on sc.scenario_id = a.scenario_id and sc.version = a.scenario_version
left join public.scenarios_latest scl on scl.scenario_id = a.scenario_id;

-- Aiuti di ogni tentativo guidato, con il passo in cui sono serviti. error_label è null se il
-- codice non è nel catalogo (es. provare a uscire prima del tempo, vedi contratto).
create view public.attempt_helps
with (security_invoker = true)
as
select
  e.event_id,
  e.session_id,
  e.attempt_id,
  e.occurred_at,
  e.seq,
  e.payload ->> 'kind'        as kind,
  e.payload ->> 'objectiveId' as objective_id,
  public.catalog_label(e.scenario_id, e.scenario_version, 'objectives',
                       e.payload ->> 'objectiveId') as objective_label,
  e.payload ->> 'errorCode'   as error_code,
  coalesce(
    public.catalog_label(e.scenario_id, e.scenario_version, 'errors', e.payload ->> 'errorCode'),
    public.catalog_label(e.scenario_id, e.scenario_version, 'zones', e.payload ->> 'errorCode')
  ) as error_label
from public.events e
where e.type = 'help.given';

comment on view public.attempt_helps is
  'Aiuti ricevuti nei tentativi guidati (RF-50), con etichette dal catalogo. Segue le regole RLS.';
revoke all on table public.attempt_helps from anon;

-- ---------------------------------------------------------------------------
-- Errori più frequenti (RF-18): come nella migrazione 6, senza i tentativi guidati.
-- ---------------------------------------------------------------------------
create or replace function public.frequent_errors(p_scenario_id text)
returns table (kind text, code text, label text, occurrences integer, sessions integer)
language plpgsql
stable
security definer
set search_path = ''
as $$
#variable_conflict use_column
begin
  if not (public.is_trainer() or public.is_admin()) then
    raise exception 'Solo formatori e amministratori vedono gli errori più frequenti'
      using errcode = 'insufficient_privilege';
  end if;

  return query
  select
    x.kind,
    x.code,
    public.catalog_label(p_scenario_id, null,
                         case x.kind when 'error' then 'errors' else 'zones' end,
                         x.code),
    count(*)::integer,
    count(distinct e.session_id)::integer
  from public.events e
  cross join lateral (
    select
      case e.type when 'error.committed' then 'error' else 'zone' end as kind,
      case e.type when 'error.committed' then e.payload ->> 'errorCode'
                  else e.payload ->> 'zoneId' end as code
  ) x
  where e.scenario_id = p_scenario_id
    and e.type in ('error.committed', 'safety_distance.violated')
    and x.code is not null
    and not exists (select 1 from public.attempts a where a.id = e.attempt_id and a.guided)
  group by x.kind, x.code
  order by count(*) desc, x.code;
end;
$$;
