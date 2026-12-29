// Test del generatore di partite del visore finto (scripts/partite.mjs) su una regia inventata:
// così il generatore non dipende dagli incendi veri. Requisiti: RF-8, RF-12, RF-14, RF-37, RNF-14.
import { assert, assertEquals } from "jsr:@std/assert@1";
// @ts-types="./partite.d.ts"
import { idSconosciuti, partita } from "../../../../scripts/partite.mjs";
import { validateEvent } from "../../../functions/_shared/contract.ts";

const catalogo = {
  objectives: ["allarme", "corrente", "estintore", "spegnere", "uscita"].map((id) => ({ id, label: id })),
  choices: [
    { id: "decisione", label: "x", options: ["intervenire", "uscire"] },
    { id: "mezzo", label: "x", options: [{ id: "polvere", label: "Polvere" }, { id: "schiuma", label: "Schiuma" }] },
    { id: "chiamata", label: "x", options: ["indirizzo", "persone"] },
  ],
  errors: [
    { code: "schiuma-in-tensione", label: "x", critical: true },
    { code: "chiamata-incompleta", label: "x" },
    { code: "montacarichi", label: "x", critical: true },
  ],
  zones: [{ id: "fumo", label: "x" }],
  situations: [{ id: "presa", label: "x" }, { id: "scaffale", label: "x" }],
  passCriteria: { maxErrors: 1, maxCriticalErrors: 0, maxCompletionTimeMs: 600000 },
};
const percorsi = {
  intervento: ["allarme", "corrente", "estintore", "spegnere", "uscita"],
  evacuazione: ["allarme", "uscita"],
};
const regia = {
  livelli: [0, 30],
  obiettivi: {
    allarme: { punti: 10 }, corrente: { punti: 10, togli: ["tensione"] }, estintore: { punti: 0 },
    spegnere: { punti: 10 }, uscita: { punti: 10 },
  },
  scelte: {
    decisione: {
      se: ["fatto:allarme"],
      opzioni: {
        intervenire: { corretta: true, punti: 5, casi: [{ se: ["situazione:scaffale"], corretta: false, errore: "montacarichi" }] },
        uscire: { corretta: false, errore: "montacarichi", casi: [{ se: ["situazione:scaffale"], corretta: true, punti: 5, percorso: "evacuazione" }] },
      },
    },
    mezzo: {
      opzioni: {
        schiuma: { corretta: false, errore: "schiuma-in-tensione" },
        polvere: { corretta: true, punti: 5, completa: "estintore" },
      },
    },
    chiamata: {
      multipla: true, completa: "allarme", seIncompleta: "chiamata-incompleta",
      opzioni: { indirizzo: { corretta: true, punti: 1 }, persone: { corretta: true, punti: 1 } },
    },
  },
  situazioni: {
    presa: { percorsi, scelte: ["chiamata", "decisione", "mezzo"], varianti: [{ id: "banco-2", stati: ["tensione"] }] },
    scaffale: { percorsi, scelte: ["chiamata", "decisione"] },
  },
};
const obiettivi = (p: ReturnType<typeof partita>) =>
  p.eventi.filter((e) => e.type === "objective.completed").map((e) => e.payload.objectiveId);

Deno.test("partita giusta: superata, obiettivi in ordine, ID del catalogo", () => {
  const p = partita(catalogo, regia, "presa");
  assertEquals([p.outcome, p.errori, p.critici], ["passed", 0, 0]);
  assertEquals(obiettivi(p), percorsi.intervento);
  assertEquals(idSconosciuti(catalogo, p.eventi), []);
  assertEquals(p.eventi[0].payload, { attemptNumber: 1, clientVersion: "visore-finto", situationId: "presa", variantId: "banco-2" });
});

Deno.test("evacuare subito dove è giusto: superata, totale del percorso di evacuazione", () => {
  const p = partita(catalogo, regia, "scaffale");
  assertEquals([p.outcome, p.errori], ["passed", 0]);
  assertEquals(obiettivi(p), percorsi.evacuazione);
  const fine = p.eventi.at(-1)!.payload;
  assertEquals([fine.objectivesCompleted, fine.objectivesTotal], [2, 2]);
});

Deno.test("RF-14: un solo errore critico basta, uno non critico no", () => {
  const critico = partita(catalogo, regia, "presa", { errori: ["schiuma-in-tensione"] });
  assertEquals([critico.outcome, critico.errori, critico.critici], ["failed", 1, 1]);
  const i = critico.eventi.findIndex((e) => e.type === "error.committed");
  assertEquals(critico.eventi[i - 1].payload.optionId, "schiuma", "la scelta sbagliata precede il suo errore");
  assertEquals(critico.eventi[i].payload.relatedChoiceId, "mezzo");

  const lieve = partita(catalogo, regia, "presa", { errori: ["chiamata-incompleta"] });
  assertEquals([lieve.outcome, lieve.errori, lieve.critici], ["passed", 1, 0]);
});

Deno.test("errore della scena e zona di pericolo", () => {
  const p = partita(catalogo, regia, "presa", { errori: ["montacarichi", "fumo"] });
  assertEquals([p.outcome, p.errori, p.critici], ["failed", 2, 1]);
  assert(p.eventi.some((e) => e.type === "safety_distance.violated" && e.payload.zoneId === "fumo"));
});

Deno.test("RNF-16: interrotta senza esito; visore vecchio senza criticalErrors", () => {
  const p = partita(catalogo, regia, "presa", { interrompi: true, senzaCritici: true });
  const fine = p.eventi.at(-1)!.payload;
  assertEquals([fine.reason, fine.outcome], ["aborted_by_participant", null]);
  assert(!("criticalErrors" in fine.indicators));
});

Deno.test("ogni evento rispetta il contratto", () => {
  for (const situazione of ["presa", "scaffale"]) {
    const { eventi } = partita(catalogo, regia, situazione, { errori: ["montacarichi", "fumo"] });
    eventi.forEach(({ type, payload }, i) => {
      const r = validateEvent({
        schemaVersion: 1, eventId: crypto.randomUUID(), sessionId: crypto.randomUUID(), attemptId: crypto.randomUUID(),
        seq: i + 1, type, timestamp: new Date().toISOString(), scenarioId: "prova", scenarioVersion: "1.0.0", payload,
      });
      assert(r.ok, r.ok ? "" : `${type}: ${r.reason}`);
    });
  }
});

Deno.test("scenario vero: ogni incendio si supera e ogni errore dà l'esito dei criteri", async (t) => {
  const { default: vero } = await import("../../../../scripts/scenario/incendio-magazzino.catalogo.json", { with: { type: "json" } });
  const { default: regiaVera } = await import("../../../../scripts/scenario/incendio-magazzino.regia.json", { with: { type: "json" } });
  for (const s of vero.situations) {
    await t.step(s.id, () => {
      const giusta = partita(vero, regiaVera, s.id);
      assertEquals([giusta.outcome, giusta.errori], ["passed", 0]);
      assertEquals(giusta.obiettivi, s.objectives, "obiettivi del catalogo = percorso della regia");
      for (const { code, critical } of [...vero.errors, ...vero.zones.map((z) => ({ code: z.id, critical: false }))]) {
        const p = partita(vero, regiaVera, s.id, { errori: [code] });
        assertEquals([p.errori, p.critici], [1, critical ? 1 : 0], code);
        if (critical) assertEquals(p.outcome, "failed", code);
        assertEquals(idSconosciuti(vero, p.eventi), []);
      }
    });
  }
});

Deno.test("RF-37: i passi in \"senza\" non ci sono e la prova si completa lo stesso", () => {
  const senza = structuredClone(regia) as unknown as { situazioni: { presa: { varianti: unknown[] } } };
  senza.situazioni.presa.varianti.push({ id: "banco-3", stati: ["tensione"], senza: ["corrente"] });
  const p = partita(catalogo, senza, "presa", { variante: "banco-3" });
  assert(!obiettivi(p).includes("corrente"));
  const fine = p.eventi.at(-1)!.payload;
  assertEquals([p.outcome, fine.objectivesCompleted, fine.objectivesTotal], ["passed", 4, 4]);
});

Deno.test("RF-48, RF-50: nella partita guidata gli sbagli diventano aiuti, senza punti né esito", () => {
  const p = partita(catalogo, regia, "presa", {
    guidata: true, errori: ["schiuma-in-tensione", "chiamata-incompleta", "montacarichi"], aiuti: ["simpler-text", "done-for-you"],
  });
  assertEquals([p.outcome, p.errori, p.critici, p.aiuti], [null, 0, 0, 5]);
  assertEquals(p.obiettivi, percorsi.intervento, "tutti i passi si fanno lo stesso");
  assertEquals(p.eventi[0].payload.guided, true);
  assert(!p.eventi.some((e) => e.type === "error.committed" || e.payload.correct === false));
  assert(p.eventi.every((e) => (e.payload.pointsTotal ?? 0) === 0 && (e.payload.pointsAwarded ?? 0) === 0));
  const aiuti = p.eventi.filter((e) => e.type === "help.given").map((e) => e.payload);
  assertEquals(aiuti.map((a) => a.helpsTotal), [1, 2, 3, 4, 5]);
  assertEquals(aiuti.find((a) => a.errorCode === "schiuma-in-tensione")?.kind, "stopped");
  assertEquals(aiuti.find((a) => a.errorCode === "chiamata-incompleta")?.kind, "explained");
  const fine = p.eventi.at(-1)!.payload;
  assertEquals([fine.outcome, fine.helps, fine.level, fine.indicators.sequenceRespected], [null, 5, 0, true]);
  assertEquals(idSconosciuti(catalogo, p.eventi), []);
});
