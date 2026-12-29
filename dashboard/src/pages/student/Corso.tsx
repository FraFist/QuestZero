// Classe dello studente (docs/da-fare-studente.md, punto 3; anteprima definitive/studente/classe.html):
// stessa testata della classe del formatore (copertina, nome, corso), senza pennello né azioni, e
// le schede Bacheca, Lezioni (RF-24, ripasso RF-25), Partecipanti (RF-31) e Risultati (RF-21). Uno scenario fatto fuori
// dalle classi ha solo Lezioni e Risultati. I dati comuni si caricano qui e passano alle schede.
import { useCallback, useEffect, useState, type CSSProperties } from 'react'
import { Link, Outlet, useLocation, useParams } from 'react-router'
import { useAuth } from '../../lib/auth-context'
import { supabase } from '../../lib/supabase'
import { loadAiuti, loadErrori, loadStudentData } from '../../lib/studentData'
import { courseBase, inCourse, type Course } from '../../lib/navigation'
import type { CourseContext } from './corsoContesto'
import { materialForCourse } from '../../lib/courses'
import { leggiIncontri } from '../../lib/coursesData'
import { loadBrowserBuild } from '../../lib/classesData'
import { loadPosts } from '../../lib/annunciData'
import { classLook, DISEGNI, lookOf, tintVars, TINTE, type Aspetto } from '../../lib/tinte'
import { useSignedUrls } from '../../lib/immaginiData'
import { FIcona } from '../../components/formatore/FIcona'

interface Loaded extends Omit<CourseContext, 'reload'> {
  title: string
  subtitle: string
  archived: boolean
  error: boolean
  look: Aspetto
  cover: { path: string | null; pos: number }
}

export function Corso() {
  const { id, scenarioId } = useParams()
  const { pathname } = useLocation()
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const [data, setData] = useState<Loaded | null | undefined>(undefined)
  // Classi non arrivate per un problema di rete: diverso da "non sei più nella classe".
  const [nonCaricata, setNonCaricata] = useState(false)
  const [version, setVersion] = useState(0)
  const reload = useCallback(() => setVersion((v) => v + 1), [])

  useEffect(() => {
    let current = true
    void (async () => {
      const d = await loadStudentData(userId)
      const cls = id ? d.classes.find((c) => c.id === id) : undefined
      if ((id && !cls) || (!id && !scenarioId)) {
        if (current) {
          setNonCaricata(d.error)
          setData(null)
        }
        return
      }
      const course: Course = cls
        ? { classId: cls.id, scenarioId: cls.scenario_id, className: cls.name, ...(cls.course_id ? { courseId: cls.course_id } : {}) }
        : { classId: null, scenarioId: scenarioId ?? '', className: null }
      const model = d.courses.find((c) => c.courseId === course.courseId) ?? null
      const attempts = d.attempts.filter((a) => inCourse(course, a))
      const [errors, helps, meetings, posts, trainer, browserUrl] = await Promise.all([
        loadErrori(attempts.map((a) => a.attempt_id)),
        loadAiuti(attempts),
        leggiIncontri(cls ? [cls.id] : []),
        cls ? loadPosts(cls.id) : Promise.resolve([]),
        cls ? supabase.from('profiles').select('display_name').eq('id', cls.trainer_id).maybeSingle() : null,
        cls?.browser_training && !cls.archived_at ? loadBrowserBuild(cls.scenario_id) : null,
      ])
      const full = d.materials.find((m) => m.scenarioId === course.scenarioId) ?? null
      const scenarioName = d.scenarioNames.get(course.scenarioId) ?? course.scenarioId
      if (!current) return
      setData({
        course,
        base: courseBase(course),
        model,
        material: full ? materialForCourse(full, model) : null,
        browserUrl,
        meetings: meetings.data,
        meetingsError: meetings.error,
        posts,
        quiz: model ? (d.entryQuiz.find((q) => q.course_id === model.courseId) ?? null) : null,
        progress: d.progress,
        attempts,
        errors: errors.data,
        helps: helps.data,
        trainerName: trainer?.data?.display_name?.trim() || null,
        title: course.className ?? scenarioName,
        subtitle: model ? model.title : course.className ? scenarioName : 'Senza classe',
        archived: Boolean(cls?.archived_at),
        error: d.error || errors.error || helps.error,
        look: cls ? lookOf(cls) : classLook(course.scenarioId),
        cover: { path: cls?.cover_image ?? null, pos: cls?.cover_position ?? 50 },
      })
    })()
    return () => {
      current = false
    }
  }, [userId, id, scenarioId, version])

  const coverPath = data?.cover.path ?? null
  const coverUrl = useSignedUrls('copertine', [coverPath]).get(coverPath ?? '')

  if (data === undefined) {
    return (
      <div className="f-dentro">
        <p className="f-gr">Caricamento…</p>
      </div>
    )
  }
  if (data === null) {
    return (
      <div className="f-dentro">
        <div className="f-vuoto">
          <strong>{nonCaricata ? 'Classe non caricata' : 'Classe non trovata'}</strong>
          {nonCaricata ? 'Controlla la connessione e ricarica la pagina.' : 'Forse il formatore ti ha tolto da questa classe.'}
          <Link className="f-btn f-due" to="/">
            Torna alle classi
          </Link>
        </div>
      </div>
    )
  }

  const { title, subtitle, archived, error, look, cover, ...rest } = data
  const context: CourseContext = { ...rest, reload }
  const tinta = TINTE[cover.path ? 0 : look.tinta]
  const style = { ...tintVars(look.tinta), '--tema': tinta.piena, '--su': tinta.testo, '--x': tinta.testo } as CSSProperties
  const schede = [
    ...(data.course.classId ? [{ to: data.base, label: 'Bacheca' }] : []),
    { to: data.course.classId ? `${data.base}/lezioni` : data.base, label: 'Lezioni' },
    ...(data.course.classId ? [{ to: `${data.base}/partecipanti`, label: 'Partecipanti' }] : []),
    { to: `${data.base}/risultati`, label: 'Risultati' },
  ]
  // Il quiz d'ingresso sta dentro la classe ma non è una scheda: si torna alle lezioni.
  const inQuiz = pathname.endsWith('/quiz')

  return (
    <div className="f-dentro f-classe f-sclasse" style={style}>
      <Link className="f-torna" to="/">
        <FIcona name="indietro" size={18} />
        Classi
      </Link>
      <div className="f-testa-box">
        <div className={cover.path ? 'f-testa f-con-foto' : 'f-testa'}>
          {cover.path ? (
            <>
              {coverUrl && <img className="f-foto" alt="" src={coverUrl} style={{ objectPosition: `50% ${cover.pos}%` }} />}
              <div className="f-velo" />
            </>
          ) : (
            <svg viewBox="0 0 120 100" aria-hidden="true" focusable="false">
              <title>{DISEGNI[Number(look.disegno.slice(1))]}</title>
              <use href={`#${look.disegno}`} />
            </svg>
          )}
          <div className="f-nome">
            <h1>{title}</h1>
            <p>
              {subtitle}
              {archived && ', corso finito'}
            </p>
          </div>
        </div>
      </div>
      {error && <p className="f-errp">Dati non caricati del tutto: controlla la connessione e ricarica la pagina.</p>}
      {!inQuiz && (
        <div className="f-sotto1">
          <nav className="f-schede" aria-label="Sezioni della classe">
            {schede.map((s) => (
              <Link key={s.to} to={s.to} aria-current={pathname.replace(/\/$/, '') === s.to ? 'page' : undefined}>
                {s.label}
              </Link>
            ))}
          </nav>
        </div>
      )}
      <Outlet context={context} />
    </div>
  )
}
