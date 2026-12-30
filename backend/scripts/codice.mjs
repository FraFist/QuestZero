// Crea una sessione VR e il suo codice di 6 cifre come farebbe un formatore dal sito: stesso accesso,
// stesse chiamate e stesse regole (RLS). Serve per le prove dal vivo tra gioco e sito (RF-10, RF-49).
//
// Uso (da backend/). Email e password si passano dall'ambiente, mai nel codice o nei file:
//   QZ_EMAIL=... QZ_PASSWORD=... node scripts/codice.mjs --prova                       prova solo l'accesso
//   QZ_EMAIL=... QZ_PASSWORD=... node scripts/codice.mjs --studente MR-001 --guida     codice con la guida
//   QZ_EMAIL=... QZ_PASSWORD=... node scripts/codice.mjs --studente MR-001             codice da solo
//   node scripts/codice.mjs --stato <id sessione>    come sta andando (anche con --ospite al posto di --studente)
// Altre opzioni: --situazione <id> (predefinita: la prima del catalogo), --url e --chiave (chiave
// pubblica del progetto) per un Supabase diverso da quello locale.
import { createClient } from "@supabase/supabase-js";

const args = process.argv.slice(2);
const flag = (name) => args.includes(name);
const option = (name, fallback) => {
  const i = args.indexOf(name);
  return i >= 0 && args[i + 1] ? args[i + 1] : fallback;
};
const esci = (testo) => {
  console.error(testo);
  process.exit(1);
};

const url = option("--url", "http://127.0.0.1:44321");
const chiave = option("--chiave", process.env.QZ_CHIAVE);
const { QZ_EMAIL: email, QZ_PASSWORD: password } = process.env;
if (!chiave) esci("Manca la chiave pubblica del progetto: --chiave oppure QZ_CHIAVE");
if (!email || !password) esci("Mancano QZ_EMAIL e QZ_PASSWORD");

const db = createClient(url, chiave, { auth: { persistSession: false, autoRefreshToken: false } });
const ok = ({ data, error }, cosa) => (error ? esci(`${cosa}: ${error.message}`) : data);

const { user } = ok(await db.auth.signInWithPassword({ email, password }), "Accesso non riuscito");
console.log("Accesso riuscito.");
if (flag("--prova")) process.exit(0);

const stato = option("--stato");
if (stato) {
  const s = ok(await db.from("sessions").select("status, guided").eq("id", stato).single(), "Sessione");
  console.log(`Sessione: ${s.status}, comincia ${s.guided ? "con la guida" : "da solo"}`);
  const prove = ok(
    await db.from("attempt_overview").select("*").eq("session_id", stato).order("attempt_number"),
    "Tentativi",
  );
  for (const a of prove) {
    console.log(
      `Tentativo ${a.attempt_number}: guidato ${a.guided}, fine ${a.end_reason ?? "in corso"}, esito ${a.outcome ?? "nessuno"}, ` +
        `errori ${a.errors_total}, aiuti ${a.helps_total}, passi ${a.objectives_completed}/${a.objectives_total}, punti ${a.points_total}`,
    );
  }
  const eventi = ok(await db.from("events").select("seq, type").eq("session_id", stato).order("seq"), "Eventi");
  console.log(`Eventi: ${eventi.length}${eventi.length ? `, ultimo ${eventi.at(-1).type}` : ""}`);
  process.exit(0);
}

const scenarioId = option("--scenario", "incendio-magazzino");
let studente = null;
let classe = null;
if (!flag("--ospite")) {
  const codice = option("--studente") ?? esci("Manca --studente <codice> oppure --ospite");
  studente = ok(await db.from("profiles").select("id").eq("participant_code", codice).single(), `Studente ${codice}`);
  const classi = ok(
    await db
      .from("class_members")
      .select("class_id, classes!inner(scenario_id, archived_at)")
      .eq("participant_id", studente.id)
      .eq("classes.scenario_id", scenarioId)
      .is("classes.archived_at", null),
    "Classi",
  );
  classe = classi[0]?.class_id ?? null;
}
const catalogo = ok(
  await db.from("scenarios").select("catalog").eq("scenario_id", scenarioId).order("published_at", { ascending: false }).limit(1).single(),
  "Scenario",
).catalog;
const situazione = option("--situazione", catalogo.situations[0].id);

const sessione = ok(
  await db
    .from("sessions")
    .insert({
      participant_id: studente?.id ?? null,
      trainer_id: user.id,
      scenario_id: scenarioId,
      class_id: classe,
      guided: flag("--guida"),
      situation_id: situazione,
    })
    .select("id")
    .single(),
  "Sessione non creata",
);
const [codice] = ok(await db.rpc("create_pairing_code", { p_session_id: sessione.id }), "Codice non creato");
console.log(`Sessione ${sessione.id}, ${situazione}, ${flag("--guida") ? "con la guida" : "da solo"}`);
console.log(`CODICE ${codice.pairing_code} (vale 10 minuti)`);
