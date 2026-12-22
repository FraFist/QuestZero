-- Migrazione 29: il limite ai codici di abbinamento sbagliati vale per rete, non per tutti.
-- Requisiti: RNF-11.
--
-- Prima 20 codici sbagliati in 10 minuti, da chiunque, bloccavano l'abbinamento di tutte le classi:
-- bastava una persona (la funzione "pair" è pubblica). Ora:
-- - 20 codici sbagliati in 10 minuti bloccano solo la rete da cui arrivano (p_origin, l'indirizzo
--   IP letto dalla funzione "pair"; i visori della stessa aula di solito hanno lo stesso);
-- - resta un tetto di 200 in tutto, perché da tante reti insieme non si possa indovinare un codice.
-- Dell'indirizzo si salva solo l'impronta, e si cancella dopo 10 minuti (alla prima richiesta).
-- La risposta al visore non cambia. Senza p_origin (funzione "pair" non ancora aggiornata) le
-- richieste contano tutte come una rete sola, cioè come prima.

alter table public.pairing_failures add column origin_hash text;
comment on column public.pairing_failures.origin_hash is
  'Impronta dell''indirizzo IP da cui arriva il codice sbagliato (mai l''indirizzo in chiaro).';
comment on table public.pairing_failures is
  'Codici di abbinamento sbagliati: oltre 20 in 10 minuti dalla stessa rete, o 200 in tutto, si risponde 429.';

drop function public.pair_device(text);

-- Uguale alla migrazione 15 tranne il limite.
create function public.pair_device(p_code text, p_origin text default null)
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
    'privacyRequired',      public.privacy_required(v_session.participant_id),
    'privacyNoticeVersion', public.current_privacy_notice_version(),
    'lastSeq',              coalesce((select max(e.seq) from public.events e
                                      where e.session_id = v_session.id), 0),
    'lastAttemptNumber',    coalesce((select max(a.attempt_number) from public.attempts a
                                      where a.session_id = v_session.id), 0)
  );
end;
$$;

revoke execute on function public.pair_device(text, text) from public, anon, authenticated;
grant execute on function public.pair_device(text, text) to service_role;
