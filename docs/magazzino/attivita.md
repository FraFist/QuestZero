# Attività Unity · Incendio in magazzino
Proposte da riportare in GitHub Issues. Completare prima il passaggio da ingresso a scenario, poi verificare le collisioni e infine introdurre gli ostacoli.

## 1 · Rilevare lo stato iniziale della scena
- [ ] Aprire il progetto del client e avviare Play con “Prova senza codice”.
- [ ] Registrare commit, versione dell’Editor, errori iniziali ed esito dei test EditMode e PlayMode.
- [ ] Individuare Ambiente, GestoreScenario, partenza, punti interattivi e riferimenti serializzati. Salvare una schermata della gerarchia.
- [ ] Confermare che il caricamento da Attesa avvenga una sola volta e che sia possibile completare il percorso esistente.

## 2 · Modellare il piano terra con volumi semplici
- [ ] Dentro Ambiente costruire perimetro di 34,8 × 34,8 m, servizi, imballaggi, ricarica, scaffali, appoggi e barriere. Evitare di duplicare i volumi preesistenti.
- [ ] Riposizionare gli oggetti interattivi conservando i riferimenti. Misurare i varchi U1–U7 e distinguere PT1, PT2 e portone merci.
- [ ] Provare con il controller reale del progetto che la partenza sia libera e che pareti e scaffali impediscano il passaggio. Registrare le differenze dalla tavola 00.

## 3 · Collegare soppalco e piazzale
- [ ] Modellare i due fori, le rampe, i ripiani, i parapetti e il vuoto sopra la ricarica. Confrontare con la tavola 01.
- [ ] Provare salita e discesa su entrambe le scale. Controllare collisioni della testa, cadute e attraversamenti involontari.
- [ ] Collegare i varchi ai camminamenti della tavola 02 e raggiungere PR evitando la zona di manovra. Provare le ante aperte, chiuse e in movimento.

## 4 · Confrontare il prototipo con le prove 2D
- [ ] Ripetere i casi previsti dalla relazione con una scala e un’uscita indisponibili. Annotare i casi non riproducibili in VR.
- [ ] Controllare la visibilità alle testate, la separazione fra pedoni e carrelli e l’arresto al passaggio. Verificare su Quest oltre che nell’Editor.
- [ ] Ripetere EditMode e PlayMode. Allegare alla PR esiti, dispositivo, commit, schermate e problemi ancora aperti.
- [ ] Prima di applicare punteggi per le scelte di esodo far validare percorsi e scenari dall’esperto D2.
