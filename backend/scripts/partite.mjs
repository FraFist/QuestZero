// Partite simulate di uno scenario, ricavate da catalogo e regia (gli stessi file del visore):
// nessun ID scritto qui, quindi un incendio nuovo si prova senza toccare questo file (RNF-14).
// Non è il motore del visore: segue la strada giusta della regia e, se richiesto, ci mette dentro
// un errore preciso. Funzioni pure, testate in supabase/tests/functions/unit/partite.test.ts.

const elenco = (x) => (Array.isArray(x) ? x : []);
const idOpzione = (o) => (typeof o === "string" ? o : o.id);

/** Condizione della regia: valgono tutte le voci, "!" davanti nega. */
export function vale(se, stati) {
  return elenco(se).every((s) => (s.startsWith("!") ? !stati.has(s.slice(1)) : stati.has(s)));
}

/** Voce con applicato il primo dei suoi "casi" validi. */
function risolvi(voce, stati) {
  const caso = elenco(voce.casi).find((c) => vale(c.se, stati));
  return caso ? { ...voce, ...caso, se: voce.se } : voce;
}

export const situazioniDi = (catalogo) => elenco(catalogo.situations).map((s) => s.id);
export const critici = (catalogo) => [
  ...elenco(catalogo.errors).filter((e) => e.critical).map((e) => e.code),
  ...elenco(catalogo.zones).filter((z) => z.critical).map((z) => z.id),
];

/**
 * Partita di una situazione: { eventi: [{ type, payload }], outcome, errori, critici }.
 * opzioni: variante (id), errori (codici da commettere, nel punto in cui la scelta sbagliata
 * esiste, altrimenti dopo il primo obiettivo), interrompi (dopo metà degli obiettivi),
 * tempoMs (tempo dichiarato), senzaCritici (visore vecchio: niente criticalErrors),
 * guidata (contratto 0.12: gli errori diventano aiuti, niente punti né esito), aiuti (kind degli
 * aiuti in più, uno per passo dall'inizio).
 */
export function partita(catalogo, regia, situazioneId, opzioni = {}) {
  const base = regia.situazioni?.[situazioneId];
  if (!base) throw new Error(`Situazione ${situazioneId} assente dalla regia`);
  const varianti = elenco(base.varianti);
  const variante = opzioni.variante ? varianti.find((v) => v.id === opzioni.variante) : varianti[0];
  if (opzioni.variante && !variante) throw new Error(`Variante ${opzioni.variante} assente`);
  // "senza": passi che questa variante non ha (contratto 0.10), tolti da ogni percorso.
  const tolti = elenco(variante?.senza);
  const situazione = {
    ...base,
    percorsi: Object.fromEntries(
      Object.entries(base.percorsi).map(([k, passi]) => [k, passi.filter((o) => !tolti.includes(o))]),
    ),
  };

  const zone = new Set(elenco(catalogo.zones).map((z) => z.id));
  const setCritici = new Set(critici(catalogo));
  const guidata = Boolean(opzioni.guidata);
  const daCommettere = [...(opzioni.errori ?? [])];
  const daAiutare = guidata ? [...(opzioni.aiuti ?? [])] : [];
  const stati = new Set([`situazione:${situazioneId}`, "fuoco-acceso", ...elenco(variante?.stati)]);
  if (variante) stati.add(`variante:${variante.id}`);
  if ((situazione.fuoco?.iniziale ?? 0) >= 1) stati.add("fuoco-generalizzato");

  const eventi = [];
  const fatti = [];
  const scelteFatte = new Set();
  const inEntrata = new Set();
  const regoleScattate = new Set();
  let sequenza = true;
  let punti = 0;
  let errori = 0;
  let nCritici = 0;
  let nAiuti = 0;
  let percorso = Object.keys(situazione.percorsi)[0];
  const cambiaPercorso = (p) => {
    if (!p || p === percorso || !situazione.percorsi[p]) return;
    stati.delete(`percorso:${percorso}`);
    percorso = p;
    stati.add(`percorso:${p}`);
  };
  stati.add(`percorso:${percorso}`);
  const applica = (v) => {
    elenco(v.imposta).forEach((s) => stati.add(s));
    elenco(v.togli).forEach((s) => stati.delete(s));
    cambiaPercorso(v.percorso);
  };
  const totale = () => new Set([...situazione.percorsi[percorso], ...fatti]).size;
  const emetti = (type, payload) => eventi.push({ type, payload });

  function aiuta(kind, errorCode) {
    nAiuti += 1;
    emetti("help.given", {
      objectiveId: daFare()[0] ?? fatti.at(-1) ?? situazione.percorsi[percorso][0],
      kind, ...(errorCode ? { errorCode } : {}), helpsTotal: nAiuti,
    });
  }

  function sbaglia(codice, relatedChoiceId) {
    if (guidata) {
      // Nella guidata lo sbaglio è un aiuto: i critici li ferma la guida, gli altri li spiega.
      daCommettere.splice(daCommettere.indexOf(codice), 1);
      aiuta(setCritici.has(codice) ? "stopped" : "explained", codice);
      return;
    }
    errori += 1;
    if (setCritici.has(codice)) nCritici += 1;
    const critical = !opzioni.senzaCritici && setCritici.has(codice) ? { critical: true } : {};
    const i = daCommettere.indexOf(codice);
    if (i >= 0) daCommettere.splice(i, 1);
    if (zone.has(codice)) emetti("safety_distance.violated", { zoneId: codice, ...critical, errorsTotal: errori });
    else emetti("error.committed", { errorCode: codice, ...(relatedChoiceId ? { relatedChoiceId } : {}), ...critical, errorsTotal: errori });
  }

  function completa(id) {
    if (fatti.includes(id)) return;
    const o = risolvi(regia.obiettivi[id] ?? {}, stati);
    fatti.push(id);
    stati.add(`fatto:${id}`);
    if (!guidata) punti += o.punti ?? 0;
    applica(o);
    emetti("objective.completed", {
      objectiveId: id, objectivesCompleted: fatti.length, objectivesTotal: totale(),
      pointsAwarded: guidata ? 0 : (o.punti ?? 0), pointsTotal: punti,
    });
  }

  const opzioniAperte = (id) =>
    Object.entries(regia.scelte[id].opzioni ?? {})
      .filter(([, o]) => vale(o.se, stati))
      .map(([oid, o]) => [oid, risolvi(o, stati)]);

  function scegli(id, optionId, o) {
    if (guidata && !o.corretta) return sbaglia(o.errore);
    if (o.corretta && !guidata) punti += o.punti ?? 0;
    emetti("choice.made", {
      choiceId: id, optionId, correct: Boolean(o.corretta),
      pointsAwarded: o.corretta && !guidata ? (o.punti ?? 0) : 0, pointsTotal: punti,
    });
    if (!o.corretta) sbaglia(o.errore, id);
    applica(o);
  }

  function gioca(id) {
    if (inEntrata.has(id) || scelteFatte.has(id)) return;
    inEntrata.add(id);
    const s = regia.scelte[id];
    // Prima le risposte sbagliate richieste, poi quella giusta: la scelta sbagliata si può ripetere.
    for (const [oid, o] of opzioniAperte(id)) {
      if (!o.corretta && o.errore && daCommettere.includes(o.errore)) {
        scegli(id, oid, o);
        if (s.definitiva && !guidata) { scelteFatte.add(id); inEntrata.delete(id); return; }
      }
    }
    const giuste = opzioniAperte(id).filter(([, o]) => o.corretta);
    if (s.multipla) {
      const incompleta = s.seIncompleta && daCommettere.includes(s.seIncompleta);
      if (incompleta && guidata) sbaglia(s.seIncompleta); // la telefonata continua
      const saltane = incompleta && !guidata ? 1 : 0;
      giuste.slice(saltane).forEach(([oid, o]) => scegli(id, oid, o));
      if (saltane) sbaglia(s.seIncompleta, id);
      scelteFatte.add(id);
      if (s.completa) completa(s.completa);
    } else if (giuste.length) {
      const [oid, o] = giuste[0];
      scegli(id, oid, o);
      scelteFatte.add(id);
      if (o.completa) completa(o.completa);
    } else {
      scelteFatte.add(id); // nessuna risposta giusta in questa situazione: chi gioca bene non la fa
    }
    inEntrata.delete(id);
  }

  const porta = (id, obiettivo) =>
    regia.scelte[id].completa === obiettivo ||
    Object.values(regia.scelte[id].opzioni ?? {}).some(
      (o) => o.completa === obiettivo || elenco(o.casi).some((c) => c.completa === obiettivo),
    );

  /** La scelta che porta all'obiettivo, se c'è e si può fare. */
  function sceltaPer(obiettivo) {
    const id = elenco(situazione.scelte).find((x) => porta(x, obiettivo) && !scelteFatte.has(x));
    if (id && vale(regia.scelte[id].se, stati)) gioca(id);
  }

  /** Scelte che non chiudono un obiettivo (mezzo, getto, dialogo): nell'ordine della regia. */
  function scelteLibere() {
    for (const id of elenco(situazione.scelte)) {
      if (scelteFatte.has(id)) continue;
      const chiude = situazione.percorsi[percorso].some((x) => porta(id, x));
      if (chiude || !vale(regia.scelte[id].se, stati)) return;
      gioca(id);
    }
  }

  /** Regole che cambiano percorso (es. fine del giro di controllo). Quelle a tempo lungo no: chi gioca non aspetta. */
  function regole() {
    elenco(situazione.regole).forEach((x, i) => {
      if (regoleScattate.has(i) || !x.percorso || (x.dopoS ?? 0) > 30 || !vale(x.se, stati)) return;
      regoleScattate.add(i);
      applica(x);
    });
  }

  /** Obiettivo da saltare perché è stato chiesto il suo errore (es. allarme non dato). */
  function salta(id) {
    const codice = regia.obiettivi[id]?.seSaltato;
    if (!codice || !daCommettere.includes(codice)) return false;
    if (guidata) { sbaglia(codice); return false; } // la guida lo spiega, poi il passo si fa
    if (regia.obiettivi[id].sequenza) sequenza = false;
    saltati.add(id);
    sbaglia(codice);
    return true;
  }
  const saltati = new Set();
  /** Errori delle risposte sbagliate della scelta che porta all'obiettivo. */
  const legati = (obiettivo) =>
    elenco(situazione.scelte).filter((id) => porta(id, obiettivo) && !scelteFatte.has(id))
      .flatMap((id) => opzioniAperte(id).map(([, o]) => o.errore));
  const daFare = () => situazione.percorsi[percorso].filter((o) => !fatti.includes(o) && !saltati.has(o));

  emetti("scenario.started", {
    attemptNumber: opzioni.tentativo ?? 1, clientVersion: "visore-finto",
    situationId: situazioneId, ...(variante ? { variantId: variante.id } : {}),
    ...(guidata ? { guided: true } : {}),
  });

  const meta = Math.max(1, Math.ceil(situazione.percorsi[percorso].length / 2));
  let interrotto = false;
  for (;;) {
    if (opzioni.interrompi && fatti.length >= meta) { interrotto = true; break; }
    regole();
    scelteLibere();
    const prossimo = daFare()[0];
    if (!prossimo) break;
    if (daAiutare.length) aiuta(daAiutare.shift());
    if (salta(prossimo)) continue;
    // Un errore segnalato dalla scena (montacarichi, zona…) si commette verso la fine della prova;
    // quelli legati a una scelta o a un obiettivo ancora da fare aspettano il loro momento.
    if (daFare().length === 1) [...daCommettere].filter((c) => !legati(prossimo).includes(c)).forEach((c) => sbaglia(c));
    sceltaPer(prossimo);
    if (daFare().includes(prossimo)) completa(prossimo);
  }

  const criteri = catalogo.passCriteria ?? {};
  const tempo = opzioni.tempoMs ?? 180000;
  const superato = errori <= (criteri.maxErrors ?? Infinity) &&
    nCritici <= (criteri.maxCriticalErrors ?? 0) &&
    (sequenza || !criteri.sequenceRequired) &&
    tempo <= (criteri.maxCompletionTimeMs ?? Infinity);
  const outcome = interrotto || guidata ? null : superato ? "passed" : "failed";
  emetti("scenario.ended", {
    reason: interrotto ? "aborted_by_participant" : "completed",
    indicators: {
      errors: errori, completionTimeMs: tempo, sequenceRespected: sequenza,
      ...(opzioni.senzaCritici ? {} : { criticalErrors: nCritici }),
    },
    ...(guidata ? { helps: nAiuti } : {}),
    outcome, pointsTotal: punti,
    level: guidata ? 0 : Math.max(0, elenco(situazione.livelli ?? regia.livelli).filter((l) => punti >= l).length),
    objectivesCompleted: fatti.length, objectivesTotal: totale(),
  });
  return { eventi, outcome, errori, critici: nCritici, aiuti: nAiuti, obiettivi: fatti };
}

/** ID usati dagli eventi ma assenti dal catalogo (deve essere vuoto). */
export function idSconosciuti(catalogo, eventi) {
  const ids = (l, k) => new Set(elenco(l).map((x) => x[k]));
  const ob = ids(catalogo.objectives, "id"), er = ids(catalogo.errors, "code"), zo = ids(catalogo.zones, "id");
  const op = new Map(elenco(catalogo.choices).map((c) => [c.id, new Set(elenco(c.options).map(idOpzione))]));
  return eventi.flatMap(({ type, payload: p }) => {
    if (type === "objective.completed" && !ob.has(p.objectiveId)) return [`obiettivo ${p.objectiveId}`];
    if (type === "help.given" && !ob.has(p.objectiveId)) return [`passo ${p.objectiveId}`];
    if (type === "help.given" && p.errorCode && !er.has(p.errorCode) && !zo.has(p.errorCode)) return [`errore ${p.errorCode}`];
    if (type === "error.committed" && !er.has(p.errorCode)) return [`errore ${p.errorCode}`];
    if (type === "safety_distance.violated" && !zo.has(p.zoneId)) return [`zona ${p.zoneId}`];
    if (type === "choice.made" && !op.get(p.choiceId)?.has(p.optionId)) return [`scelta ${p.choiceId}/${p.optionId}`];
    return [];
  });
}
