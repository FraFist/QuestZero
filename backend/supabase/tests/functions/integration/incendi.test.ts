// Una partita simulata per ogni incendio, contro Supabase locale acceso: abbinamento, eventi,
// risultato letto come lo legge il sito (con l'accesso del formatore).
// Requisiti: RF-11, RF-12, RF-13, RF-14, RF-16, RF-17, RF-37, RNF-9, RNF-14, RNF-16. RF-48, RF-49, RF-50. Contratto 0.12.
import { assert, assertEquals } from "jsr:@std/assert@1";
import { createClient } from "npm:@supabase/supabase-js@2";
// @ts-types="../unit/partite.d.ts"
import { critici, idSconosciuti, type Opzioni, partita, situazioniDi } from "../../../../scripts/partite.mjs";
import catalogo from "../../../../scripts/scenario/incendio-magazzino.catalogo.json" with { type: "json" };
import regia from "../../../../scripts/scenario/incendio-magazzino.regia.json" with { type: "json" };

async function localEnv(): Promise<Record<string, string>> {
  const windows = Deno.build.os === "windows";
  const { stdout } = await new Deno.Command(windows ? "cmd" : "npx", {
    args: windows ? ["/c", "npx", "supabase", "status", "-o", "env"] : ["supabase", "status", "-o", "env"],
    stdout: "piped", stderr: "null",
  }).output();
  const env: Record<string, string> = {};
  for (const line of new TextDecoder().decode(stdout).split(/\r?\n/)) {
    const m = line.match(/^([A-Z_]+)="(.*)"$/);
    if (m) env[m[1]] = m[2];
  }
  if (!env.API_URL) throw new Error("Supabase locale non raggiungibile: avvialo con `npm start`");
  return env;
}

const env = await localEnv();
const opts = { auth: { persistSession: false } };
const admin = createClient(env.API_URL, env.SERVICE_ROLE_KEY, opts);

async function post(fn: string, body: unknown, token?: string) {
  const res = await fetch(`${env.API_URL}/functions/v1/${fn}`, {
    method: "POST",
    headers: { "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: JSON.stringify(body),
  });
  return { status: res.status, body: await res.json() };
}

Deno.test({
  name: "una partita per ogni incendio, fino al risultato nel sito",
  sanitizeOps: false,
  sanitizeResources: false,
  async fn(t) {
    const email = `formatore-${crypto.randomUUID().slice(0, 8)}@test.local`;
    const password = crypto.randomUUID();
    const { data: created } = await admin.auth.admin.createUser({ email, password, email_confirm: true });
    const trainerId = created.user!.id;
    try {
      await admin.from("profiles").insert({ id: trainerId, role: "trainer" });
      const trainer = createClient(env.API_URL, env.ANON_KEY, opts);
      await trainer.auth.signInWithPassword({ email, password });

      /** Sessione di un ospite, abbinamento, partita; restituisce la riga che legge il sito. */
      const gioca = async (situationId: string | null, o: Opzioni = {}) => {
        const { data: s, error } = await trainer.from("sessions")
          .insert({ participant_id: null, trainer_id: trainerId, scenario_id: catalogo.scenarioId, situation_id: situationId, guided: Boolean(o.guidata) })
          .select("id, situation_id, situation_random").single();
        assertEquals(error, null);
        const { data: c } = await trainer.rpc("create_pairing_code", { p_session_id: s!.id });
        const pair = await post("pair", { pairingCode: c![0].pairing_code, clientVersion: "test" });
        assertEquals(pair.status, 200, JSON.stringify(pair.body));
        assertEquals(pair.body.situationId, s!.situation_id, "RF-37: il visore riceve l'incendio della sessione");

        assertEquals(pair.body.guided, Boolean(o.guidata), "RF-49: il visore sa se cominciare con la guida");

        const p = partita(catalogo, regia, pair.body.situationId, o);
        assertEquals(idSconosciuti(catalogo, p.eventi), []);
        const attemptId = crypto.randomUUID();
        const inizio = Date.now() - p.eventi.length * 1000;
        const eventi = p.eventi.map(({ type, payload }, i) => ({
          schemaVersion: 1, eventId: crypto.randomUUID(), sessionId: s!.id, attemptId, seq: i + 1, type,
          timestamp: new Date(inizio + i * 1000).toISOString(),
          scenarioId: catalogo.scenarioId, scenarioVersion: catalogo.scenarioVersion, payload,
        }));
        const sent = await post("events", eventi, pair.body.sessionToken);
        assertEquals([sent.status, sent.body.rejected, sent.body.accepted?.length], [200, [], eventi.length]);

        const { data: a } = await trainer.from("attempt_overview").select("*").eq("attempt_id", attemptId).single();
        const { data: e } = await trainer.from("attempt_errors").select("code, label, critical")
          .eq("attempt_id", attemptId).order("occurred_at");
        return { p, sessione: s!, a: a!, errori: e! };
      };

      for (const situazione of situazioniDi(catalogo)) {
        const etichetta = catalogo.situations.find((x) => x.id === situazione)!.label;

        await t.step(`${situazione}: partita giusta superata`, async () => {
          const { p, a, errori } = await gioca(situazione);
          assertEquals([a.outcome, a.errors_total, a.critical_errors], ["passed", 0, 0]);
          assertEquals([a.situation_id, a.situation_label], [situazione, etichetta]);
          assertEquals([a.objectives_completed, a.objectives_total], [p.obiettivi.length, p.obiettivi.length]);
          assertEquals(errori, []);
        });

        await t.step(`${situazione}: ogni errore critico, da solo, fa ripetere la prova (RF-14)`, async () => {
          for (const codice of critici(catalogo)) {
            const { a, errori } = await gioca(situazione, { errori: [codice] });
            assertEquals([a.outcome, a.errors_total, a.critical_errors], ["failed", 1, 1], codice);
            assertEquals(errori.map((x) => [x.code, x.critical]), [[codice, true]]);
            assert(errori[0].label && errori[0].label !== codice, "etichetta dal catalogo");
          }
        });

        await t.step(`${situazione}: con la guida, senza esito e con gli aiuti (RF-50)`, async () => {
          const sbagli = ["montacarichi-usato", "chiamata-incompleta"];
          const { p, a, errori } = await gioca(situazione, { guidata: true, errori: sbagli, aiuti: ["gesture-shown"] });
          assertEquals([a.guided, a.end_reason, a.outcome, a.errors_total, a.points_total], [true, "completed", null, 0, 0]);
          assertEquals([a.helps_total, a.objectives_completed], [p.aiuti, a.objectives_total]);
          assertEquals(errori, []);
          const { data: aiuti } = await trainer.from("attempt_helps").select("kind, objective_label, error_label")
            .eq("attempt_id", a.attempt_id).order("seq");
          assertEquals(aiuti!.length, 3);
          assert(aiuti!.every((x) => x.objective_label && (x.kind === "gesture-shown" || x.error_label)));
        });

        await t.step(`${situazione}: interrotta senza esito (RNF-16)`, async () => {
          const { a } = await gioca(situazione, { interrompi: true });
          assertEquals([a.end_reason, a.outcome], ["aborted_by_participant", null]);
        });
      }

      await t.step("RF-37: una variante con meno passi si completa con il suo totale", async () => {
        const [id, x] = Object.entries(regia.situazioni as Record<string, { varianti: { id: string; senza?: string[] }[] }>)
          .find(([, y]) => y.varianti.some((v) => v.senza?.length))!;
        const v = x.varianti.find((y) => y.senza?.length)!;
        const { p, a } = await gioca(id, { variante: v.id });
        assert(!v.senza!.some((o) => p.obiettivi.includes(o)));
        assertEquals([a.outcome, a.objectives_completed, a.objectives_total], ["passed", p.obiettivi.length, p.obiettivi.length]);
      });

      await t.step("un errore non critico resta tale e la prova si supera", async () => {
        // Non uno che salta la sequenza (es. allarme non dato): quello fa ripetere per un altro criterio.
        const inSequenza = Object.values(regia.obiettivi).filter((o) => o.sequenza).map((o) => o.seSaltato);
        const nonCritico = catalogo.errors.find((e) => !e.critical && !inSequenza.includes(e.code))!.code;
        const { a, errori } = await gioca("ciabatta-imballaggi", { errori: [nonCritico] });
        assertEquals([a.outcome, a.errors_total, a.critical_errors], ["passed", 1, 0]);
        assertEquals(errori[0].critical, false);
      });

      await t.step("RF-37: Casuale estrae una situazione del catalogo", async () => {
        const { sessione, a } = await gioca(null);
        assertEquals(sessione.situation_random, true);
        assert(situazioniDi(catalogo).includes(a.situation_id));
      });

      await t.step("un visore vecchio, senza campi critici, funziona ancora", async () => {
        const { a, errori } = await gioca("quadro-elettrico", { errori: ["montacarichi-usato"], senzaCritici: true });
        assertEquals([a.outcome, a.critical_errors], ["failed", null]);
        assertEquals(errori[0].critical, true, "lo dice comunque il catalogo");
      });
    } finally {
      await admin.from("sessions").delete().eq("trainer_id", trainerId);
      await admin.auth.admin.deleteUser(trainerId);
    }
  },
});
