// Traduzione degli eventi del visore in statement xAPI (profilo xAPI-SG).
// Requisiti: RF-15, RNF-5, RNF-13, RNF-19. Fonte: contratto degli eventi, "Mappatura in xAPI".
//
// IRI verificati il 24/11/2026 sul profilo xAPI-SG ufficiale (contratto, bozza 0.6).
// Dalla bozza 0.8: passed/failed sullo scenario, score.scaled e homePage configurabile.
// Sono tutti raccolti qui sotto, in un solo posto.

import type { VrEvent } from "./contract.ts";

const BASE = "https://questzero.it";
const PROFILE = "https://w3id.org/xapi/seriousgames";

export const VERBS = {
  initialized: { id: "http://adlnet.gov/expapi/verbs/initialized", it: "ha iniziato" },
  completed: { id: "http://adlnet.gov/expapi/verbs/completed", it: "ha completato" },
  progressed: { id: "http://adlnet.gov/expapi/verbs/progressed", it: "ha progredito in" },
  selected: { id: "https://w3id.org/xapi/adb/verbs/selected", it: "ha scelto" },
  accessed: { id: "https://w3id.org/xapi/seriousgames/verbs/accessed", it: "è entrato in" },
  // Fuori dal profilo xAPI-SG (vocabolario ADL), vedi contratto:
  // failed per gli errori di sicurezza, terminated per i tentativi interrotti.
  failed: { id: "http://adlnet.gov/expapi/verbs/failed", it: "ha sbagliato" },
  // Esito dello scenario per i gestionali (LMS, cmi5), dalla bozza 0.8.
  passed: { id: "http://adlnet.gov/expapi/verbs/passed", it: "ha superato" },
  failedScenario: { id: "http://adlnet.gov/expapi/verbs/failed", it: "non ha superato" },
  terminated: { id: "http://adlnet.gov/expapi/verbs/terminated", it: "ha interrotto" },
} as const;

export const ACTIVITY_TYPES = {
  seriousGame: "https://w3id.org/xapi/seriousgames/activity-types/serious-game",
  quest: "https://w3id.org/xapi/seriousgames/activity-types/quest",
  zone: "https://w3id.org/xapi/seriousgames/activity-types/zone",
  question: "http://adlnet.gov/expapi/activities/question",
  // Tipo proprio: il profilo xAPI-SG non ne prevede uno per gli errori.
  safetyError: `${BASE}/xapi/activity-types/errore-sicurezza`,
} as const;

const EXT = {
  progress: "https://w3id.org/xapi/seriousgames/extensions/progress",
  errors: `${BASE}/xapi/ext/errors`,
  errorCode: `${BASE}/xapi/ext/error-code`,
  sequenceRespected: `${BASE}/xapi/ext/sequence-respected`,
  level: `${BASE}/xapi/ext/level`,
  situation: `${BASE}/xapi/ext/situation`,
  variant: `${BASE}/xapi/ext/variant`,
  guided: `${BASE}/xapi/ext/guided`,
  helps: `${BASE}/xapi/ext/helps`,
} as const;

// deno-lint-ignore no-explicit-any
export type Statement = Record<string, any>;

export interface StatementContext {
  participantCode: string; // mai email o nome (RNF-19)
  scenarioName?: string;   // dal catalogo, se pubblicato
  actorHomePage?: string;  // XAPI_ACTOR_HOMEPAGE; di default https://questzero.it
  guided?: boolean;        // il tentativo è guidato: solo inizio e fine, senza esito (RF-50)
  newId?: () => string;    // per i test; di default crypto.randomUUID
}

// Durata ISO 8601 da millisecondi: 412300 → "PT6M52.3S".
export function isoDuration(ms: number): string {
  const totalSeconds = ms / 1000;
  const hours = Math.floor(totalSeconds / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = Math.round((totalSeconds % 60) * 1000) / 1000;
  let out = "PT";
  if (hours) out += `${hours}H`;
  if (minutes) out += `${minutes}M`;
  if (seconds || out === "PT") out += `${seconds}S`;
  return out;
}

// Un ID del catalogo dentro un IRI: caratteri speciali codificati (es. spazio → %20).
function seg(value: unknown): string {
  return encodeURIComponent(String(value));
}

function verb(v: { id: string; it: string }) {
  return { id: v.id, display: { "it-IT": v.it } };
}

function activity(id: string, type: string, name?: string) {
  return {
    objectType: "Activity",
    id,
    definition: name ? { type, name: { "it-IT": name } } : { type },
  };
}

// Converte un evento in 0, 1 o 2 statement xAPI.
export function buildStatements(event: VrEvent, ctx: StatementContext): Statement[] {
  const newId = ctx.newId ?? (() => crypto.randomUUID());
  const p = event.payload;
  const scenarioIri = `${BASE}/xapi/scenari/${event.scenarioId}`;
  const scenario = activity(scenarioIri, ACTIVITY_TYPES.seriousGame, ctx.scenarioName);

  const make = (
    v: { id: string; it: string },
    object: Statement,
    result?: Statement,
    withParent = true,
  ): Statement => {
    const contextActivities: Statement = { category: [{ id: PROFILE }] };
    if (withParent) contextActivities.parent = [{ id: scenarioIri }];
    const statement: Statement = {
      id: newId(),
      actor: {
        objectType: "Agent",
        account: { homePage: ctx.actorHomePage || BASE, name: ctx.participantCode },
      },
      verb: verb(v),
      object,
      context: { registration: event.attemptId, contextActivities },
      timestamp: event.timestamp,
    };
    if (result) statement.result = result;
    if (ctx.guided) statement.context.extensions = { [EXT.guided]: true };
    return statement;
  };

  // Un tentativo guidato è un allenamento: niente statement dei singoli eventi (contratto 0.12).
  if (ctx.guided && event.type !== "scenario.started" && event.type !== "scenario.ended") return [];

  switch (event.type) {
    case "help.given": // resta nel backend, come l'informativa
    case "privacy.accepted":
      // Resta nel backend, non va all'LRS (contratto).
      return [];

    case "scenario.started": {
      const statement = make(VERBS.initialized, scenario, undefined, false);
      // Situazione e variante giocate (RF-37), solo se il visore le manda.
      const extensions: Statement = { ...statement.context.extensions };
      if (typeof p.situationId === "string") extensions[EXT.situation] = p.situationId;
      if (typeof p.variantId === "string") extensions[EXT.variant] = p.variantId;
      if (Object.keys(extensions).length > 0) statement.context.extensions = extensions;
      return [statement];
    }

    case "objective.completed": {
      const total = p.objectivesTotal as number;
      const progress = total > 0 ? (p.objectivesCompleted as number) / total : 0;
      return [
        make(
          VERBS.completed,
          activity(`${scenarioIri}/obiettivi/${seg(p.objectiveId)}`, ACTIVITY_TYPES.quest),
          { score: { raw: p.pointsAwarded } },
        ),
        make(VERBS.progressed, scenario, {
          extensions: { [EXT.progress]: Math.round(progress * 1000) / 1000 },
        }, false),
      ];
    }

    case "choice.made":
      return [make(
        VERBS.selected,
        activity(`${scenarioIri}/scelte/${seg(p.choiceId)}`, ACTIVITY_TYPES.question),
        { response: p.optionId, success: p.correct },
      )];

    case "error.committed":
      return [make(
        VERBS.failed,
        activity(`${scenarioIri}/errori/${seg(p.errorCode)}`, ACTIVITY_TYPES.safetyError),
        { success: false, extensions: { [EXT.errorCode]: p.errorCode } },
      )];

    case "safety_distance.violated":
      return [make(
        VERBS.accessed,
        activity(`${scenarioIri}/zone/${seg(p.zoneId)}`, ACTIVITY_TYPES.zone),
        { success: false },
      )];

    case "scenario.ended": {
      const indicators = p.indicators as {
        errors: number;
        completionTimeMs: number;
        sequenceRespected: boolean;
      };
      if (p.reason === "completed" && ctx.guided) {
        // Solo "completato": mai passed, failed, success o punteggio.
        return [make(VERBS.completed, scenario, {
          completion: true,
          duration: isoDuration(indicators.completionTimeMs),
          extensions: { [EXT.helps]: p.helps ?? 0 },
        }, false)];
      }
      if (p.reason === "completed") {
        // success dipende solo dall'esito, deciso dagli indicatori (RF-8);
        // score.raw è solo informativo, score.scaled è la parte di procedura completata.
        const passed = p.outcome === "passed";
        const total = p.objectivesTotal;
        const score: Statement = { raw: p.pointsTotal };
        if (typeof total === "number" && total > 0 && typeof p.objectivesCompleted === "number") {
          score.scaled = Math.round(Math.min(1, p.objectivesCompleted / total) * 1000) / 1000;
        }
        const result = (): Statement => ({
          success: passed,
          completion: true,
          duration: isoDuration(indicators.completionTimeMs),
          score: { ...score },
          extensions: {
            [EXT.progress]: 1,
            [EXT.errors]: indicators.errors,
            [EXT.sequenceRespected]: indicators.sequenceRespected,
            [EXT.level]: p.level,
          },
        });
        // completed per il profilo xAPI-SG, poi passed/failed per i gestionali (contratto 0.8).
        return [
          make(VERBS.completed, scenario, result(), false),
          make(passed ? VERBS.passed : VERBS.failedScenario, scenario, result(), false),
        ];
      }
      return [make(VERBS.terminated, scenario, {
        completion: false,
        duration: isoDuration(indicators.completionTimeMs),
      }, false)];
    }
  }
}
