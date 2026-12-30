# QuestZero · Revisione 07 | 21 dicembre 2026

**Esito**: stessa struttura della Rev. 06 (pareti, stanze, scaffali, scale, soppalco, uscite e piazzale invariati). Si aggiungono i punti che servono alle varianti degli scenari, presi dallo studio degli scenari antincendio del 18/12. Le prove della Rev. 06 sono ripetute sulla nuova geometria e superate. Valgono tutti i limiti e le condizioni di [QuestZero_Verifica_Rev06.md](../rev06/QuestZero_Verifica_Rev06.md).

## Cosa cambia rispetto alla Rev. 06
Coordinate in metri dall'angolo nord-ovest, x verso est e d verso sud. In Unity `(x, quota, -d)`. Per i blocchi x e d sono l'angolo nord-ovest; per i simboli a parete il centro.

| Sigla | Cosa | Posizione | Piano | Situazione che lo usa |
|---|---|---|---|---|
| QG | Quadro generale, **spostato** dal muro ovest (era a 3 m da QZ1) al locale servizi | x 2,0, d 7,6 | terra | quadro elettrico, ricarica |
| QR | Quadro della zona ricarica, nuovo | x 20,2, d 6,4, accanto a PT2 | terra | ricarica |
| AL7 | Pulsante d'allarme della ricarica, nuovo | x 18,5, d 3,0, vicino a U7 | terra | ricarica |
| RF1 | Rifiuti vicino a U3 (era RIFIUTI, stessa posizione) | x 9–13,5, d 33,35–34,35 | terra | rifiuti |
| RF2 | Rifiuti vicino a U2, nuovo | x 32,5–34,6, d 15,2–16,3 | terra | rifiuti |
| RF3 | Rifiuti vicino a U5, nuovo | x 6,6–9,2, d 0,35–1,35 | terra | rifiuti |
| MC | Montacarichi tra terra e soppalco, nuovo (trappola: usarlo è errore critico) | x 33,3–34,7, d 4,5–6,5 | terra e soppalco | tutte |
| C1 | Partenza del collega negli imballaggi | x 15,6, d 7,3 | terra | tutte |
| C2 | Partenza del collega in fondo alla corsia fra SA2 e SA3 | x 11,5, d 29 | terra | tutte (scaffalatura: collega in fondo alla corsia) |
| C3 | Partenza del collega vicino a U4 | x 29,6, d 32,6 | terra | tutte (scaffalatura: collega vicino all'uscita) |
| C4 | Partenza del collega nell'ufficio logistica | x 11,3, d 4,5 | soppalco | tutte (obbliga a scegliere la scala) |

Perché il quadro generale nei servizi: lo studio vuole che per togliere tensione si debba camminare. Da lì QZ1 è a circa 20 m e QZ2 a circa 39 m, così la situazione del quadro elettrico ha la variante "quadro generale vicino o lontano" scegliendo quale quadro di zona brucia. Prima QG era a 3 m da QZ1, dentro la distanza a cui il fuoco del quadro passa ai cavi.

Il montacarichi è largo 1,40 m e appoggiato alla parete est: così resta un passaggio di 1,25 m fra lui e SC2, al piano terra e al soppalco.

## Punti già presenti che le varianti usano
BI1–BI3 (ciabatta), QZ1 e QZ2 (quadro elettrico), RC1–RC3 e VENT. (ricarica), U1–U7 (uscita bloccata dal fumo), MT1 e MT2 (taniche di solvente), SA1–SA6 (scaffalatura), PE1–PE7 (postazioni estintori, il contenuto lo decide la variante), N1 e N2 (naspi), AL1–AL6, PT1 e PT2 (porte da chiudere), PR (raccolta).

MT1 e MT2 restano a nord, vicino alla ricarica, a circa 20 m dal portone merci: la corrente d'aria del portone aperto arriva lungo la corsia dei carrelli.

## Prove ripetute
Le stesse della Rev. 06, con in più questi punti campionati:

- Piano terra: C1, C2, C3, davanti a MC (x 32,7, d 5,5) e davanti a QR (x 20,2, d 5,6). Totale 17 punti.
- Soppalco: C4 e davanti a MC (x 32,7, d 5,5). Totale 6 punti più i 2 sbarchi.

Esito: 2 raggi × 8 stati delle uscite × 3 stati delle scale superati; 14 appoggi, 3 ante interne e percorso del mezzo verso RC1–RC3 invariati e superati; 3 pagine con identificativi distinti.

Le immagini PNG sono state ottenute dagli SVG del generatore a doppia risoluzione (2620 × 1920), come quelle della Rev. 06.

## Riproduzione
Dalla radice del repository, con Python 3, NumPy e SciPy:

```bash
src="$PWD/docs/magazzino/rev07"
tmp=$(mktemp -d) && (
  cd "$tmp" &&
  python "$src/verifica_rev07.py" &&
  cmp "$src/QuestZero_Rev07.drawio" deliverables/QuestZero_Rev07.drawio
)
```
