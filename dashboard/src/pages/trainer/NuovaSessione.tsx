// Creazione di una sessione (RF-11), in due passi sulla stessa pagina e un riepilogo a lato.
// 1. Chi entra nel visore: prima la classe (RF-31), che mostra solo i suoi iscritti, poi lo
//    studente oppure "Ospite", una persona senza account (RF-38).
// 2. Cosa succede: la situazione del catalogo (RF-37), tra quelle abilitate per la classe (RF-39),
//    oppure "Casuale", estratta dal database alla creazione e mostrata nella pagina della sessione.
// Dopo la creazione si passa alla pagina della sessione, che genera subito il codice di 6 cifre.
import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { Link, useNavigate, useSearchParams } from "react-router";
import { supabase } from "../../lib/supabase";
import { useAuth } from "../../lib/auth-context";
import { loadClasses } from "../../lib/classesData";
import { classColor, type ClassItem } from "../../lib/classes";
import {
  allowedSituations,
  situationsOf,
  type SituationOption,
} from "../../lib/sessions";
import { Icona } from "../../components/Icona";

interface Option {
  id: string;
  label: string;
}

interface ScenarioOption extends Option {
  situations: SituationOption[];
}

/** Valore della scelta "Ospite" nell'elenco delle persone. */
const GUEST = "ospite";
/** Oltre questo numero di studenti compare la ricerca. */
const SEARCH_FROM = 12;

export function NuovaSessione() {
  const auth = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [students, setStudents] = useState<Option[] | null>(null);
  const [scenarios, setScenarios] = useState<ScenarioOption[] | null>(null);
  const [classes, setClasses] = useState<ClassItem[]>([]);
  const [classId, setClassId] = useState(params.get("classe") ?? "");
  // id dello studente, GUEST oppure '' (nessuna scelta)
  const [who, setWho] = useState(params.get("studente") ?? "");
  const [scenarioId, setScenarioId] = useState("");
  // '' = "Casuale"
  const [situationId, setSituationId] = useState("");
  const [search, setSearch] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [sending, setSending] = useState(false);

  useEffect(() => {
    let current = true;
    void Promise.all([
      supabase
        .from("profiles")
        .select("id, participant_code")
        .eq("role", "participant")
        .order("participant_code"),
      supabase
        .from("scenarios_latest")
        .select("scenario_id, name, catalog")
        .order("name"),
      loadClasses(),
    ]).then(([st, sc, cl]) => {
      if (!current) return;
      setClasses(cl.classes.filter((c) => !c.archived_at));
      setStudents(
        (st.data ?? []).map((s) => ({
          id: s.id,
          label: s.participant_code ?? s.id,
        })),
      );
      const scen = (sc.data ?? []).map((s) => ({
        id: s.scenario_id,
        label: s.name ?? s.scenario_id,
        situations: situationsOf(s.catalog),
      }));
      setScenarios(scen);
      // Con un solo scenario (l'MVP) è già scelto.
      if (scen.length === 1) setScenarioId(scen[0].id);
    });
    return () => {
      current = false;
    };
  }, []);

  if (auth.status !== "signed_in") return null;

  const cls = classes.find((c) => c.id === classId);
  const guest = who === GUEST;
  // Con una classe: solo i suoi iscritti e il suo scenario.
  const classStudents =
    cls && students
      ? students.filter((s) => cls.memberIds.includes(s.id))
      : (students ?? []);
  const needle = search.trim().toLowerCase();
  const shownStudents = needle
    ? classStudents.filter((s) => s.label.toLowerCase().includes(needle))
    : classStudents;
  const student = students?.find((s) => s.id === who);
  const effectiveScenario = cls ? cls.scenario_id : scenarioId;
  const scenario = scenarios?.find((s) => s.id === effectiveScenario);
  const situations = allowedSituations(
    scenario?.situations ?? [],
    cls?.situation_ids,
  );
  // Con una sola situazione abilitata non c'è niente da estrarre: è già quella.
  const chosenSituation =
    situations.length === 1
      ? situations[0]
      : situations.find((s) => s.id === situationId);

  function chooseClass(id: string) {
    setClassId(id);
    setSituationId("");
    setSearch("");
    const c = classes.find((x) => x.id === id);
    if (c && who && who !== GUEST && !c.memberIds.includes(who)) setWho("");
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (auth.status !== "signed_in") return;
    setError(null);
    if (!who) {
      setError("Scegli chi entra nel visore: uno studente oppure un ospite.");
      return;
    }
    if (!effectiveScenario) {
      setError("Scegli lo scenario.");
      return;
    }
    setSending(true);
    const { data, error } = await supabase
      .from("sessions")
      .insert({
        // null = ospite senza account (RF-38): non entra nella classe né nei risultati.
        participant_id: guest ? null : who,
        trainer_id: auth.session.user.id,
        scenario_id: effectiveScenario,
        class_id: cls && !guest ? cls.id : null,
        // null = "Casuale": la situazione la estrae il database (RF-37), tra quelle della classe (RF-39).
        situation_id: chosenSituation
          ? chosenSituation.id
          : guest && cls?.situation_ids
            ? randomOf(situations)
            : null,
      })
      .select("id")
      .single();
    setSending(false);
    if (error || !data) {
      setError("Sessione non creata. Controlla le scelte e riprova.");
      return;
    }
    navigate(`/sessioni/${data.id}`, { state: { nuova: true } });
  }

  const loading = students === null || scenarios === null;
  const whoText = guest
    ? "Ospite, senza account"
    : (student?.label ?? "Da scegliere");
  const whereText =
    cls && !guest ? cls.name : "Sessione di prova, fuori dalle classi";
  const whatText = chosenSituation
    ? chosenSituation.label
    : situations.length > 0
      ? "Casuale"
      : (scenario?.label ?? "—");

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Nuova sessione</h1>
          <p>
            Scegli chi entra nel visore e cosa succede nel magazzino. Poi ricevi
            il codice di 6 cifre.
          </p>
        </div>
      </div>

      {loading ? (
        <p className="muted">Caricamento…</p>
      ) : scenarios.length === 0 ? (
        <section className="carta vuoto">
          <h2>Nessuno scenario pubblicato</h2>
          <p>
            L'amministratore deve pubblicare il catalogo dello scenario prima
            delle sessioni.
          </p>
        </section>
      ) : (
        <form
          className="ns-griglia"
          onSubmit={(e) => void onSubmit(e)}
          noValidate
        >
          <div className="ns-passi">
            <Passo numero={1} titolo="Chi entra nel visore">
              {classes.length > 0 && (
                <fieldset className="ns-gruppo">
                  <legend>Classe</legend>
                  <div className="ns-classi">
                    <Scelta
                      name="classe"
                      value=""
                      checked={!cls}
                      onChange={() => chooseClass("")}
                      className="ns-classe"
                    >
                      <span
                        className="ns-classe-segno ns-classe-segno-vuoto"
                        aria-hidden="true"
                      />
                      <span className="ns-testo">
                        <span className="ns-titolo">Nessuna classe</span>
                        <span className="ns-sotto">Tutti i tuoi studenti</span>
                      </span>
                    </Scelta>
                    {classes.map((c) => (
                      <Scelta
                        key={c.id}
                        name="classe"
                        value={c.id}
                        checked={c.id === classId}
                        onChange={() => chooseClass(c.id)}
                        className="ns-classe"
                      >
                        <span
                          className="ns-classe-segno"
                          style={{ backgroundColor: classColor(c.id) }}
                          aria-hidden="true"
                        />
                        <span className="ns-testo">
                          <span className="ns-titolo">{c.name}</span>
                          <span className="ns-sotto">
                            {c.memberIds.length === 1
                              ? "1 studente"
                              : `${c.memberIds.length} studenti`}
                          </span>
                        </span>
                      </Scelta>
                    ))}
                  </div>
                </fieldset>
              )}

              <fieldset className="ns-gruppo">
                <legend>{cls ? `Studenti di ${cls.name}` : "Studente"}</legend>
                {classStudents.length > SEARCH_FROM && (
                  <input
                    className="input ns-cerca"
                    type="search"
                    placeholder="Cerca il codice, es. MR-004"
                    aria-label="Cerca uno studente"
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                  />
                )}
                <div className="ns-persone">
                  {shownStudents.map((s, i) => (
                    <Scelta
                      key={s.id}
                      name="chi"
                      value={s.id}
                      checked={who === s.id}
                      onChange={() => setWho(s.id)}
                      className="ns-persona"
                    >
                      <span
                        className={`avatar ${TONI[i % TONI.length]}`}
                        aria-hidden="true"
                      >
                        {s.label.slice(-2)}
                      </span>
                      <span className="ns-titolo codice">{s.label}</span>
                    </Scelta>
                  ))}
                  <Scelta
                    name="chi"
                    value={GUEST}
                    checked={guest}
                    onChange={() => setWho(GUEST)}
                    className="ns-persona ns-ospite"
                  >
                    <span
                      className="avatar ns-avatar-ospite"
                      aria-hidden="true"
                    >
                      <Icona name="ospite" size={18} />
                    </span>
                    <span className="ns-testo">
                      <span className="ns-titolo">Ospite</span>
                      <span className="ns-sotto">Senza account</span>
                    </span>
                  </Scelta>
                </div>
                {classStudents.length === 0 && (
                  <p className="aiuto">
                    {cls
                      ? "Nessuno studente in questa classe: puoi iscriverli dalla pagina della classe, "
                      : "Nessuno studente registrato: "}
                    <Link
                      className="link"
                      to={cls ? `/classi/${cls.id}/persone` : "/studenti"}
                    >
                      {cls ? "vai alle persone" : "registra uno studente"}
                    </Link>
                    , oppure fai provare un ospite.
                  </p>
                )}
                {guest && (
                  <p className="ns-nota">
                    Per chi non ha un account, per esempio in una demo. Vedi la
                    prova dal vivo e nella pagina della sessione, ma non entra
                    in nessuna classe, nei risultati o nei dati xAPI.
                  </p>
                )}
              </fieldset>
            </Passo>

            <Passo numero={2} titolo="Cosa succede nel magazzino">
              {!cls && scenarios.length > 1 && (
                <div className="campo">
                  <label htmlFor="scenario">Scenario</label>
                  <select
                    id="scenario"
                    className="select"
                    value={effectiveScenario}
                    onChange={(e) => {
                      setScenarioId(e.target.value);
                      setSituationId("");
                    }}
                  >
                    <option value="">Scegli uno scenario</option>
                    {scenarios.map((s) => (
                      <option key={s.id} value={s.id}>
                        {s.label}
                      </option>
                    ))}
                  </select>
                </div>
              )}
              {situations.length > 0 ? (
                <fieldset className="ns-gruppo">
                  <legend>
                    Situazione
                    {cls?.situation_ids && (
                      <span className="ns-legenda-nota">
                        {" "}
                        · solo quelle abilitate per la classe
                      </span>
                    )}
                  </legend>
                  <div className="ns-situazioni">
                    {situations.length > 1 && (
                      <Scelta
                        name="situazione"
                        value=""
                        checked={!chosenSituation}
                        onChange={() => setSituationId("")}
                        className="ns-situazione"
                      >
                        <span
                          className="ns-icona tono-lavanda"
                          aria-hidden="true"
                        >
                          <Icona name="dado" />
                        </span>
                        <span className="ns-testo">
                          <span className="ns-titolo">Casuale</span>
                          <span className="ns-sotto">
                            Una delle {situations.length}, la scopri dopo aver
                            creato la sessione.
                          </span>
                        </span>
                      </Scelta>
                    )}
                    {situations.map((s) => (
                      <Scelta
                        key={s.id}
                        name="situazione"
                        value={s.id}
                        checked={s.id === chosenSituation?.id}
                        onChange={() => setSituationId(s.id)}
                        className="ns-situazione"
                      >
                        <span
                          className="ns-icona tono-pesca"
                          aria-hidden="true"
                        >
                          <Icona name="fiamma" />
                        </span>
                        <span className="ns-testo">
                          <span className="ns-titolo">{s.label}</span>
                          {s.description && (
                            <span className="ns-sotto">{s.description}</span>
                          )}
                        </span>
                      </Scelta>
                    ))}
                  </div>
                  <p className="aiuto">
                    I dettagli, come il punto esatto del fuoco, cambiano a ogni
                    tentativo.
                  </p>
                </fieldset>
              ) : (
                <p className="muted">
                  {scenario
                    ? `${scenario.label}: nessuna situazione da scegliere.`
                    : "Scegli uno scenario."}
                </p>
              )}
            </Passo>
          </div>

          <aside className="carta ns-riepilogo" aria-label="Riepilogo">
            <h2>Riepilogo</h2>
            <dl>
              <div>
                <dt>Nel visore</dt>
                <dd className={who ? undefined : "muted"}>{whoText}</dd>
              </div>
              <div>
                <dt>Dove finisce</dt>
                <dd>{whereText}</dd>
              </div>
              <div>
                <dt>Situazione</dt>
                <dd>{whatText}</dd>
              </div>
            </dl>
            <button
              className="btn btn-primario ns-crea"
              type="submit"
              disabled={sending}
            >
              <Icona name="visore" />
              {sending ? "Creazione…" : "Crea e genera il codice"}
            </button>
            <p
              className={`stato-modulo${error ? " errore" : ""}`}
              role="status"
            >
              {error ?? ""}
            </p>
          </aside>
        </form>
      )}
    </>
  );
}

const TONI = ["tono-lavanda", "tono-menta", "tono-pesca", "tono-cielo"];

/** Per un ospite il database non conosce la classe: "Casuale" tra le situazioni della classe la fa qui. */
function randomOf(list: SituationOption[]): string | null {
  return list.length > 0
    ? list[Math.floor(Math.random() * list.length)].id
    : null;
}

function Passo({
  numero,
  titolo,
  children,
}: {
  numero: number;
  titolo: string;
  children: ReactNode;
}) {
  return (
    <section className="carta ns-passo">
      <h2 className="ns-passo-titolo">
        <span className="ns-numero" aria-hidden="true">
          {numero}
        </span>
        {titolo}
      </h2>
      {children}
    </section>
  );
}

/** Scelta a carta: un radio vero, nascosto, dentro un'etichetta cliccabile. */
function Scelta({
  name,
  value,
  checked,
  onChange,
  className,
  children,
}: {
  name: string;
  value: string;
  checked: boolean;
  onChange: () => void;
  className: string;
  children: ReactNode;
}) {
  return (
    <label
      className={`ns-scelta ${className}${checked ? " scelta-attiva" : ""}`}
    >
      <input
        className="sr-only"
        type="radio"
        name={name}
        value={value}
        checked={checked}
        onChange={onChange}
      />
      {children}
      <span className="ns-spunta" aria-hidden="true">
        <Icona name="spunta" size={14} />
      </span>
    </label>
  );
}
