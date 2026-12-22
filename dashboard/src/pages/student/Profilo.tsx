// Informativa sulla privacy accettata dallo studente (RNF-18), da rileggere quando vuole.
// Si apre da Impostazioni, dove stanno anche codice, email e uscita.
import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { longDate } from '../../lib/quando'
import { FIcona } from '../../components/formatore/FIcona'

type Accettata = { version: string; acceptedAt: string; content: string }

export function Profilo() {
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  // undefined = in caricamento; null = nessuna informativa accettata.
  const [accettata, setAccettata] = useState<Accettata | null | undefined>(undefined)
  const [error, setError] = useState(false)

  useEffect(() => {
    let current = true
    void (async () => {
      const acc = await supabase
        .from('privacy_acceptances')
        .select('notice_version, accepted_at')
        .eq('participant_id', userId)
        .order('accepted_at', { ascending: false })
        .limit(1)
        .maybeSingle()
      const notice = acc.data
        ? await supabase.from('privacy_notices').select('content').eq('version', acc.data.notice_version).maybeSingle()
        : null
      if (!current) return
      if (acc.error || notice?.error) setError(true)
      else if (!acc.data || !notice?.data) setAccettata(null)
      else setAccettata({ version: acc.data.notice_version, acceptedAt: acc.data.accepted_at, content: notice.data.content })
    })()
    return () => {
      current = false
    }
  }, [userId])

  return (
    <div className="f-dentro">
      <div className="f-box">
        <Link className="f-torna" to="/">
          <FIcona name="indietro" size={18} />
          Classi
        </Link>
        <h1 className="f-h1">Informativa privacy</h1>
        {error ? (
          <p className="f-errp f-inf-sotto" role="alert">
            Informativa non caricata: controlla la connessione e ricarica la pagina.
          </p>
        ) : accettata === undefined ? (
          <p className="f-gr f-inf-sotto">Caricamento…</p>
        ) : accettata === null ? (
          <p className="f-gr f-inf-sotto">Non hai accettato nessuna informativa.</p>
        ) : (
          <>
            <p className="f-gr f-inf-sotto">
              L’hai accettata il {longDate(accettata.acceptedAt)}. Versione {accettata.version}.
            </p>
            <div className="f-inf-testo">{accettata.content}</div>
          </>
        )}

        <div className="f-sez">
          <h2>Chi vede i tuoi dati</h2>
          <dl className="f-inf-chi">
            <div>
              <dt>Formatori delle tue classi e amministratore</dt>
              <dd>Nome, cognome, codice, risultati delle prove e del quiz d’ingresso.</dd>
            </div>
            <div>
              <dt>Compagni di classe</dt>
              <dd>Solo nome e cognome. Non vedono il tuo codice né i tuoi risultati.</dd>
            </div>
            <div>
              <dt>Visore</dt>
              <dd>Solo il codice, mai il nome.</dd>
            </div>
          </dl>
        </div>
      </div>
    </div>
  )
}
