// Visore finto: fa quello che farà il client Unity, per provare la dashboard senza visore.
// Si abbina con il codice di 6 cifre (funzione "pair") e gioca l'incendio scelto dal formatore
// (o estratto a caso), un evento alla volta con una pausa, verso la funzione "events".
// Segue docs/eventi-xapi.md (contratto 0.12). Passi, scelte ed errori vengono dagli stessi file
// del visore (scripts/scenario/): qui non c'è nessun ID.
//
// Uso (da backend/, con `npm start` già fatto):
//   npm run visore:finto -- <codice>                    tentativo superato, 4 s tra un evento e l'altro
//   npm run visore:finto -- <codice> --errori a,b       commette questi errori (codici del catalogo)
//   npm run visore:finto -- <codice> --non-superato     commette un errore critico
//   npm run visore:finto -- <codice> --guida            partita guidata anche se la sessione comincia da soli
//   npm run visore:finto -- <codice> --da-solo          partita normale anche se la sessione comincia con la guida
//   npm run visore:finto -- <codice> --interrompi       lo studente interrompe a metà (RNF-16)
//   npm run visore:finto -- <codice> --variante <id>    una variante precisa, altrimenti a caso
//   npm run visore:finto -- <codice> --pausa 1          pausa diversa, in secondi
//   npm run visore:finto -- <codice> --url https://xqwcjnvbptrcjjsnmnjc.supabase.co   (progetto online)
import { randomUUID } from "node:crypto";
import { readFileSync } from "node:fs";
import { critici, partita } from "./partite.mjs";

const leggi = (nome) => JSON.parse(readFileSync(new URL(`./scenario/${nome}`, import.meta.url), "utf8"));

const args = process.argv.slice(2);
const code = args.find((a) => /^\d{6}$/.test(a));
const flag = (name) => args.includes(name);
const option = (name, fallback) => {
  const i = args.indexOf(name);
  return i >= 0 && args[i + 1] ? args[i + 1] : fallback;
};

if (!code) {
  console.error("Manca il codice di 6 cifre: npm run visore:finto -- 123456");
  process.exit(1);
}

// Indirizzo: --url, altrimenti Supabase locale (porta fissata in supabase/config.toml).
const baseUrl = option("--url", "http://127.0.0.1:44321");
const functionsUrl = `${baseUrl.replace(/\/$/, "")}/functions/v1`;
const pauseMs = Number(option("--pausa", "4")) * 1000;
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

// 1. Abbinamento ------------------------------------------------------------
const pairRes = await fetch(`${functionsUrl}/pair`, {
  method: "POST",
  headers: { "Content-Type": "application/json" },
  body: JSON.stringify({ pairingCode: code, clientVersion: "visore-finto" }),
});
const pair = await pairRes.json().catch(() => ({}));
if (!pairRes.ok) {
  console.error(`Abbinamento non riuscito (${pairRes.status}): ${pair.message ?? pair.error ?? "risposta inattesa"}`);
  process.exit(1);
}
console.log(`Abbinato alla sessione ${pair.sessionId} (scenario ${pair.scenarioId}, situazione ${pair.situationId ?? "nessuna"}).`);

// 2. Scenario e situazione ----------------------------------------------------
const catalogo = leggi(`${pair.scenarioId}.catalogo.json`);
const regia = leggi(`${pair.scenarioId}.regia.json`);
const situazione = regia.situazioni[pair.situationId];
if (!situazione) {
  console.error("Questa situazione non è su questo visore: genera un nuovo codice con un altro scenario.");
  process.exit(1);
}
// La guida la sceglie il formatore (RF-49); se "guided" manca il visore non la offre (contratto 0.12).
const guidata = "guided" in pair && (flag("--guida") || (pair.guided && !flag("--da-solo")));
const aCaso = (lista) => lista[Math.floor(Math.random() * lista.length)];
const errori = option("--errori", "").split(",").filter(Boolean);
if (flag("--non-superato") && errori.length === 0) {
  // Un errore critico sensato per questo incendio: quello di una risposta sbagliata, se c'è.
  const variante = option("--variante", undefined);
  const daScelta = critici(catalogo).find((c) =>
    partita(catalogo, regia, pair.situationId, { variante, errori: [c] }).eventi
      .some((e) => e.payload.errorCode === c && e.payload.relatedChoiceId));
  errori.push(daScelta ?? critici(catalogo)[0]);
}
const { eventi, outcome, errori: nErrori, critici: nCritici, aiuti } = partita(catalogo, regia, pair.situationId, {
  variante: option("--variante", aCaso(situazione.varianti).id),
  errori,
  interrompi: flag("--interrompi"),
  guidata,
  aiuti: ["simpler-text", "gesture-shown", "done-for-you"],
  // Contratto 0.9: la numerazione riprende se la sessione continua su un altro visore (RF-37).
  tentativo: (pair.lastAttemptNumber ?? 0) + 1,
});

// 3. Eventi --------------------------------------------------------------------
let seq = pair.lastSeq ?? 0;
const attemptId = randomUUID();

async function send(type, payload) {
  const event = {
    schemaVersion: 1,
    eventId: randomUUID(),
    sessionId: pair.sessionId,
    attemptId: type === "privacy.accepted" ? null : attemptId,
    seq: ++seq,
    type,
    timestamp: new Date().toISOString(),
    scenarioId: pair.scenarioId,
    scenarioVersion: catalogo.scenarioVersion,
    payload,
  };
  const res = await fetch(`${functionsUrl}/events`, {
    method: "POST",
    headers: { "Content-Type": "application/json", Authorization: `Bearer ${pair.sessionToken}` },
    body: JSON.stringify([event]),
  });
  const body = await res.json().catch(() => ({}));
  if (!res.ok || body.rejected?.length) {
    console.error(`  ${type}: non accettato (${res.status})`, JSON.stringify(body.rejected ?? body));
    process.exit(1);
  }
  console.log(`  ${String(seq).padStart(2)} ${type} ${payload.objectiveId ?? payload.optionId ?? payload.errorCode ?? payload.zoneId ?? ""} ${payload.kind ?? ""}`);
}

if (pair.privacyRequired) {
  await send("privacy.accepted", { privacyNoticeVersion: pair.privacyNoticeVersion });
  await sleep(pauseMs);
}
const inizio = Date.now();
for (const { type, payload } of eventi) {
  if (type === "scenario.ended") payload.indicators.completionTimeMs = Date.now() - inizio;
  await send(type, payload);
  if (type !== "scenario.ended") await sleep(pauseMs);
}
const esito = guidata ? "con la guida" : outcome === null ? "interrotto" : outcome === "passed" ? "superato" : "non superato";
console.log(`Tentativo finito: ${esito}, ${guidata ? `${aiuti} aiuti` : `${nErrori} errori di cui ${nCritici} critici`}.`);
