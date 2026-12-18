-- Migrazione 16: sessione con ospite, senza account (RF-38).
-- Requisiti: RF-38, RNF-19 (docs/requisiti.md); contratto: docs/eventi-xapi.md 0.9 ("Ospite").
--
-- Il formatore può far provare il visore a una persona che non ha un account: per esempio in
-- una demo o in fiera. La sessione non ha uno studente (participant_id null).
-- - La vede solo il formatore, dal vivo e nella pagina della sessione.
-- - Non entra in nessuna classe, quindi non finisce nei risultati né nei riepiloghi.
-- - Non produce statement xAPI: senza un codice partecipante l'LRS non saprebbe di chi sono
--   (li salta la funzione "events").
-- - Il visore mostra sempre l'informativa (privacyRequired = true se ce n'è una in vigore), ma
--   l'accettazione non si salva: non c'è un profilo a cui legarla.

alter table public.sessions alter column participant_id drop not null;

comment on column public.sessions.participant_id is
  'Studente della sessione; null = ospite senza account (RF-38).';

-- Un ospite non sta in una classe: la regola di check_session_class (studente iscritto) lo
-- escluderebbe comunque, qui il messaggio è più chiaro.
alter table public.sessions
  add constraint sessions_guest_without_class
  check (participant_id is not null or class_id is null);

-- Alla creazione: come nella migrazione 3, ma lo studente può mancare (ospite).
create or replace function public.check_session_insert()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  if not exists (select 1 from public.scenarios s where s.scenario_id = new.scenario_id) then
    raise exception 'Scenario % non pubblicato', new.scenario_id
      using errcode = 'foreign_key_violation';
  end if;
  if new.participant_id is not null
     and not exists (select 1 from public.profiles p
                     where p.id = new.participant_id and p.role = 'participant') then
    raise exception 'participant_id deve indicare uno studente'
      using errcode = 'check_violation';
  end if;
  if not exists (select 1 from public.profiles p
                 where p.id = new.trainer_id and p.role = 'trainer') then
    raise exception 'trainer_id deve indicare un formatore'
      using errcode = 'check_violation';
  end if;

  new.status     := 'waiting';
  new.created_at := now();
  new.started_at := null;
  new.closed_at  := null;
  return new;
end;
$$;

-- Il formatore crea sessioni per i propri studenti o per un ospite (RF-22, RF-38).
drop policy sessions_insert_trainer on public.sessions;
create policy sessions_insert_trainer on public.sessions
  for insert to authenticated
  with check (
    public.is_trainer()
    and trainer_id = (select auth.uid())
    and (participant_id is null or public.is_my_student(participant_id))
  );

-- Cambi di stato: come nella migrazione 9; il confronto dello studente tiene conto del null.
create or replace function public.check_session_update()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  if new.participant_id is distinct from old.participant_id
     or new.trainer_id <> old.trainer_id
     or new.scenario_id <> old.scenario_id
     or new.created_at <> old.created_at then
    raise exception 'Studente, formatore, scenario e data di creazione non si modificano'
      using errcode = 'check_violation';
  end if;

  if new.status is not distinct from old.status then
    new.started_at   := old.started_at;
    new.closed_at    := old.closed_at;
    new.close_reason := old.close_reason;
    return new;
  end if;

  if old.status = 'closed' then
    raise exception 'La sessione è chiusa e non si riapre' using errcode = 'QZ409';
  end if;

  if new.status = 'waiting' then
    raise exception 'Una sessione non torna in attesa' using errcode = 'QZ409';
  end if;

  if new.status = 'active' then
    -- Dalla dashboard (ruolo JWT "authenticated") non si avvia: lo fa l'abbinamento.
    if coalesce((select auth.role()), '') = 'authenticated' then
      raise exception 'La sessione si avvia abbinando il visore' using errcode = 'insufficient_privilege';
    end if;
    new.started_at   := now();
    new.closed_at    := null;
    new.close_reason := null;
    return new;
  end if;

  -- new.status = 'closed'. Dalla dashboard il motivo è sempre "trainer";
  -- la chiusura automatica (close_inactive_sessions) indica "inactivity".
  if coalesce((select auth.role()), '') = 'authenticated' then
    new.close_reason := 'trainer';
  else
    new.close_reason := coalesce(new.close_reason, 'trainer');
  end if;
  new.closed_at := now();
  delete from public.session_pairings p
    where p.session_id = new.id and p.used_at is null;
  update public.session_tokens t
    set expires_at = least(t.expires_at, now() + interval '24 hours')
    where t.session_id = new.id;
  return new;
end;
$$;

-- Eventi: come nella migrazione 7, ma la sessione dell'ospite esiste anche senza studente e
-- privacy.accepted non salva nulla.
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
                                       scenario_version, client_version, started_at)
          values (v_attempt_id, p_session_id, (v_payload ->> 'attemptNumber')::integer,
                  v_event ->> 'scenarioId', v_event ->> 'scenarioVersion',
                  v_payload ->> 'clientVersion', (v_event ->> 'timestamp')::timestamptz);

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
                 objectives_total     = (v_payload ->> 'objectivesTotal')::integer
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
