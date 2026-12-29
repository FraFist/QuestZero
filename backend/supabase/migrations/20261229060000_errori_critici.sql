-- Migrazione 30: errori critici e situazione giocata nei risultati (RF-13, RF-14, RF-37).
-- Contratto: docs/eventi-xapi.md 0.10 (campi facoltativi "critical" e "indicators.criticalErrors").
--
-- Un errore critico, da solo, fa ripetere la prova. Lo decide il visore con i criteri del
-- catalogo: qui si salva il numero che manda e non si ricalcola l'esito (RF-8, RF-14).
-- Tutto facoltativo: un visore che non manda questi campi continua a funzionare (null).

alter table public.attempts
  add column critical_errors integer
    constraint attempts_critical_errors_check check (critical_errors >= 0);

comment on column public.attempts.critical_errors is
  'Errori critici del tentativo, da indicators.criticalErrors di scenario.ended; null se il visore non li manda.';

-- ingest_events salva l'evento scenario.ended e subito dopo chiude il tentativo: come per la
-- situazione (migrazione 15) il numero si copia dall'evento, senza riscrivere ingest_events.
create function public.attempt_critical_from_event()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  select (e.payload -> 'indicators' ->> 'criticalErrors')::integer into new.critical_errors
  from public.events e
  where e.attempt_id = new.id
    and e.session_id = new.session_id
    and e.type = 'scenario.ended'
  order by e.seq
  limit 1;
  return new;
end;
$$;

revoke execute on function public.attempt_critical_from_event() from public, anon, authenticated;

create trigger attempts_critical_from_event
  before update on public.attempts
  for each row
  when (old.ended_at is null and new.ended_at is not null)
  execute function public.attempt_critical_from_event();

-- ---------------------------------------------------------------------------
-- Un errore o una zona è critico? Come catalog_label: prima la versione giocata, poi la più
-- recente che contiene il codice. Codice sconosciuto o senza "critical": false.
-- ---------------------------------------------------------------------------
create function public.catalog_critical(p_scenario_id text, p_version text, p_kind text, p_code text)
returns boolean
language sql
stable
set search_path = ''
as $$
  select coalesce((
    select item -> 'critical' = 'true'::jsonb
    from public.scenarios s,
         jsonb_array_elements(case when jsonb_typeof(s.catalog -> p_kind) = 'array'
                                   then s.catalog -> p_kind else '[]'::jsonb end) item
    where s.scenario_id = p_scenario_id
      and item ->> (case when p_kind = 'errors' then 'code' else 'id' end) = p_code
    order by (s.version = p_version) desc nulls last, s.published_at desc
    limit 1), false);
$$;

revoke execute on function public.catalog_critical(text, text, text, text) from public, anon;
grant execute on function public.catalog_critical(text, text, text, text) to authenticated, service_role;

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
                       coalesce(a.situation_id, s.situation_id)) as situation_label
from public.attempts a
join public.sessions s on s.id = a.session_id
left join public.profiles p on p.id = s.participant_id
left join public.scenarios sc
  on sc.scenario_id = a.scenario_id and sc.version = a.scenario_version
left join public.scenarios_latest scl on scl.scenario_id = a.scenario_id;

create or replace view public.attempt_errors
with (security_invoker = true)
as
select
  e.event_id,
  e.session_id,
  e.attempt_id,
  e.occurred_at,
  x.kind,
  x.code,
  e.payload ->> 'relatedChoiceId' as related_choice_id,
  public.catalog_label(e.scenario_id, e.scenario_version,
                       case x.kind when 'error' then 'errors' else 'zones' end,
                       x.code) as label,
  -- Critico se lo dice il visore nell'evento o il catalogo della versione giocata.
  (e.payload -> 'critical' = 'true'::jsonb) is true
    or public.catalog_critical(e.scenario_id, e.scenario_version,
                               case x.kind when 'error' then 'errors' else 'zones' end,
                               x.code) as critical
from public.events e
cross join lateral (
  select
    case e.type when 'error.committed' then 'error' else 'zone' end as kind,
    case e.type when 'error.committed' then e.payload ->> 'errorCode'
                else e.payload ->> 'zoneId' end as code
) x
where e.type in ('error.committed', 'safety_distance.violated');
