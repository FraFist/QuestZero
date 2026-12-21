// Cerchio del profilo (punto 7): l'immagine se c'è, altrimenti le iniziali.
export function Avatar({ sigla, url, big = false }: { sigla: string; url?: string | null; big?: boolean }) {
  return (
    <span className={big ? 'f-av f-gra' : 'f-av'} aria-hidden="true">
      {url ? <img alt="" src={url} /> : sigla}
    </span>
  )
}
