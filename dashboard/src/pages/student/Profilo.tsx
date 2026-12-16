// Profilo dello studente: codice, email dell'account e informativa accettata (RNF-18),
// da rileggere quando si vuole. Il nome non c'è: lo studente è identificato dal codice (RNF-19).
import { useEffect, useState } from 'react'
import { supabase } from '../../lib/supabase'
import { useAuth } from '../../lib/auth-context'
import { formatDateTime } from '../../lib/format'

interface Accepted {
  version: string
  acceptedAt: string
  content: string | null
}

export function Profilo() {
  const auth = useAuth()
  const userId = auth.status === 'signed_in' ? auth.session.user.id : ''
  const email = auth.status === 'signed_in' ? auth.session.user.email : undefined
  const code = auth.status === 'signed_in' ? auth.profile.participant_code : null
  const [accepted, setAccepted] = useState<Accepted | null | undefined>(undefined)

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
      if (!acc.data) {
        if (current) setAccepted(null)
        return
      }
      const notice = await supabase.from('privacy_notices').select('content').eq('version', acc.data.notice_version).maybeSingle()
      if (current) {
        setAccepted({ version: acc.data.notice_version, acceptedAt: acc.data.accepted_at, content: notice.data?.content ?? null })
      }
    })()
    return () => {
      current = false
    }
  }, [userId])

  return (
    <>
      <div className="pagina-testa">
        <div>
          <h1>Profilo</h1>
          <p>I dati del tuo account. Nei risultati e nei riepiloghi compari solo con il codice.</p>
        </div>
      </div>

      <section className="carta sezione">
        <dl className="dati-profilo">
          <div>
            <dt>Codice studente</dt>
            <dd className="codice">{code ?? '—'}</dd>
          </div>
          <div>
            <dt>Email per accedere</dt>
            <dd>{email ?? '—'}</dd>
          </div>
        </dl>
        <div>
          <button className="btn btn-secondario" type="button" onClick={() => void supabase.auth.signOut()}>
            Esci
          </button>
        </div>
      </section>

      <section className="sezione">
        <h2>Informativa sul trattamento dei dati</h2>
        {accepted === undefined ? (
          <p className="muted">Caricamento…</p>
        ) : accepted === null ? (
          <p className="muted">Nessuna informativa accettata.</p>
        ) : (
          <>
            <p className="muted">
              Versione {accepted.version}, accettata il {formatDateTime(accepted.acceptedAt)}.
            </p>
            {accepted.content && (
              <details className="carta informativa-dettagli">
                <summary>Rileggi l'informativa</summary>
                <div className="informativa-testo">{accepted.content}</div>
              </details>
            )}
          </>
        )}
      </section>
    </>
  )
}
