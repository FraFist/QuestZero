// Prepara l'SQL che pubblica una nuova versione dello scenario, a partire dal catalogo del visore
// (scripts/scenario/*.catalogo.json) e da scripts/scenario/collegamenti.json: quale lezione spiega
// ogni errore (RF-25, RF-26) e quali incendi prevede il corso (RF-39).
// "materiale" e "corsi" si mettono in collegamenti.json solo se anche lezioni o corsi cambiano versione.
// Uso (da backend/): npm run scenario:sql   → scrive supabase/seed-scenario-<versione>.sql
// In locale li carica `db reset`, dal più vecchio. I file delle versioni già online non si toccano. Online si esegue lo stesso file, solo con l'ok di Francesco.
// Le versioni pubblicate non si modificano: l'SQL aggiunge soltanto e si può rilanciare.
import { readFileSync, writeFileSync } from "node:fs";

const qui = new URL("./scenario/", import.meta.url);
const leggi = (nome) => JSON.parse(readFileSync(new URL(nome, qui), "utf8"));

export function sqlScenario(catalogo, collegamenti) {
  const { scenarioId, scenarioVersion, errors, zones, situations } = catalogo;
  const { materiale, corsi = [], lezioni } = collegamenti;
  const note = [...errors.map((e) => e.code), ...zones.map((z) => z.id)];
  const usati = Object.values(lezioni).flatMap((l) => [...l.errorCodes, ...l.zoneIds]);
  const ignoti = usati.filter((c) => !note.includes(c));
  if (ignoti.length) throw new Error(`Codici assenti dal catalogo: ${ignoti.join(", ")}`);
  const scoperti = note.filter((c) => !usati.includes(c));
  if (scoperti.length) throw new Error(`Errori senza lezione: ${scoperti.join(", ")}`);
  const fuori = corsi.flatMap((c) => c.situations).filter((s) => !situations.some((x) => x.id === s));
  if (fuori.length) throw new Error(`Situazioni assenti dal catalogo: ${fuori.join(", ")}`);
  const json = (x) => `$json$${JSON.stringify(x, null, 2)}$json$::jsonb`;

  return `-- GENERATO da scripts/pubblica-scenario.mjs (npm run scenario:sql): non modificare a mano.
-- Pubblica ${scenarioId} ${scenarioVersion}, ${[materiale && `materiale di studio ${materiale.versione}`, ...corsi.map((c) => `corso ${c.courseId} ${c.versione}`)].filter(Boolean).join(", ") || "lezioni e corsi restano come sono"}.
-- Aggiunge soltanto: le versioni già pubblicate restano come sono. Si può rilanciare.

insert into public.scenarios (scenario_id, version, catalog) values
  ('${scenarioId}', '${scenarioVersion}', ${json(catalogo)})
on conflict do nothing;
${!materiale ? "" : `
-- Materiale di studio: uguale alla ${materiale.da}, con gli errori nuovi aggiunti alla lezione che li spiega.
with nuovi as (select ${json(lezioni)} as l)
insert into public.study_materials (scenario_id, version, content)
select m.scenario_id, '${materiale.versione}', jsonb_set(
         jsonb_set(m.content, '{version}', '"${materiale.versione}"'), '{lessons}', (
           select jsonb_agg(
             case when nuovi.l -> (x.lesson ->> 'id') is null then x.lesson
             else x.lesson || jsonb_build_object(
               'errorCodes', (select coalesce(jsonb_agg(distinct c), '[]'::jsonb) from jsonb_array_elements(
                 coalesce(x.lesson -> 'errorCodes', '[]'::jsonb) || (nuovi.l -> (x.lesson ->> 'id') -> 'errorCodes')) c),
               'zoneIds', (select coalesce(jsonb_agg(distinct c), '[]'::jsonb) from jsonb_array_elements(
                 coalesce(x.lesson -> 'zoneIds', '[]'::jsonb) || (nuovi.l -> (x.lesson ->> 'id') -> 'zoneIds')) c))
             end order by x.n)
           from jsonb_array_elements(m.content -> 'lessons') with ordinality as x(lesson, n)))
  from public.study_materials m, nuovi
 where m.scenario_id = '${scenarioId}' and m.version = '${materiale.da}'
on conflict do nothing;
`}${corsi.map((c) => `
-- Corso ${c.courseId}: gli incendi previsti dal modulo VR (RF-39).
insert into public.courses (course_id, version, content)
select c.course_id, '${c.versione}', jsonb_set(
         jsonb_set(c.content, '{version}', '"${c.versione}"'), '{vrModules}', (
           select jsonb_agg(case when m.modulo ->> 'scenarioId' = '${scenarioId}'
                            then m.modulo || ${json({ description: c.description, situations: c.situations })}
                            else m.modulo end order by m.n)
           from jsonb_array_elements(c.content -> 'vrModules') with ordinality as m(modulo, n)))
  from public.courses c
 where c.course_id = '${c.courseId}'
 order by c.published_at desc
 limit 1
on conflict do nothing;
`).join("")}`;
}

if (process.argv[1]?.endsWith("pubblica-scenario.mjs")) {
  const catalogo = leggi("incendio-magazzino.catalogo.json");
  const file = `seed-scenario-${catalogo.scenarioVersion}.sql`;
  writeFileSync(new URL(`../supabase/${file}`, import.meta.url), sqlScenario(catalogo, leggi("collegamenti.json")));
  console.log(`Scritto supabase/${file}`);
}
