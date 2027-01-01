# Guida utente — Team To Do

Team To Do è un gestore di attività collaborative per piccoli team. Ogni dispositivo conserva la propria copia dei dati in un file locale e scambia i messaggi con gli altri membri attraverso un canale cifrato. Non esistono account, server applicativi né servizi di terze parti: il router cloud inoltra i pacchetti senza poterli leggere.

[English version](user-guide.md)

## 1. Installazione e apertura

### Windows

Nella pagina [Releases](https://github.com/Graphene-Lab/team-to-do/releases) sono disponibili due pacchetti per Windows:

- `TeamToDo-windows-x64-setup.exe` — è l'installatore consigliato. Installa Team To Do per l'utente corrente e crea il collegamento nel menu Start e, se vuoi, sul desktop. Al termine dell'installazione puoi aprire l'app dal menu Start o dall'icona sul desktop, senza dover cercare il file exe.
- `TeamToDo-windows-x64.zip` — è la versione portabile: scompattala in una cartella e avvia `TeamToDo.App.exe`. Se usi questa versione e vuoi un collegamento, fai clic destro su `TeamToDo.App.exe`, scegli **Invia a → Desktop (crea collegamento)** e, se vuoi, fissa il collegamento a Start con il clic destro.

### Android

Scarica `TeamToDo-android.apk` dalla pagina Releases e installalo su Android 7 o successivo. Se il sistema lo chiede, consenti l'installazione da origini sconosciute. L'icona di Team To Do comparirà tra le applicazioni.

## 2. Primo avvio e identità

Al primo avvio inserisci il nome visualizzato (il programma propone il nome dell'account del sistema), l'indirizzo del router (per default `server.tc0.it`) e premi **Genera nuova identità**.

L'app crea sul dispositivo una coppia di chiavi e una passphrase di dodici parole. La passphrase è l'unico modo per rigenerare la stessa identità su un altro dispositivo: non esistono account né servizi di recupero. Annotala e tienila segreta. Puoi rivederla o copiarla in qualsiasi momento da **Impostazioni → La tua identità → Passphrase** oppure **Copia Passphrase**.

Su un altro dispositivo scegli **Recupera con la passphrase** e inserisci le stesse dodici parole per ritrovare la tua identità, i team e i task.

L'indirizzo del router si può cambiare in **Impostazioni → La tua identità → Server**. Il router inoltra i messaggi solo ai destinatari collegati in quel momento: entrambe le parti devono essere online per scambiarsi aggiornamenti. L'app ritenta l'invio e conserva un pacchetto per circa due minuti; quando un dispositivo rientra nel team o si ricollega, gli altri membri gli inviano una copia aggiornata dei dati.

## 3. L'interfaccia principale

Le schede in basso (o in alto, secondo il dispositivo) sono cinque:

- **I Miei Task** — tutti i task assegnati a te, da tutti i team. Sotto la scritta «Task assegnati a te, da tutti i team» puoi filtrare per team, per stato e cercare nel titolo o nella descrizione. Il pulsante **Nuovo task** crea un task; l'icona del calendario apre il calendario interno. Ogni scheda mostra il colore del team, lo stato, la scadenza, il riepilogo «X su Y completati» e gli avvisi di scadenza imminente o superata.
- **Team** — i tuoi team. Da qui puoi creare un team o unirti a uno esistente con il codice o il link di invito. Toccando un team si apre la sua pagina con invito, membri, progetti, liste, template, reputazione, messaggio broadcast e regole del team.
- **Casella di arrivo** — i task della modalità Workflow che attendono la tua accettazione. Per ciascuno puoi accettare o rifiutare indicando un motivo.
- **Contatti** — l'elenco dei contatti (i membri dei team e l'agent abbinato); tocca un contatto per aprire la chat con lui. I messaggi non letti sono indicati accanto al nome.
- **Scansiona** — la fotocamera legge i codici QR dei contatti e il codice di abbinamento di PhoneMissionTool; nei dispositivi senza fotocamera la scheda è **Impostazioni**.

Nella barra in alto a sinistra la **campanella** apre lo storico delle notifiche e mostra il numero di quelle non lette; l'ingranaggio in alto a destra apre le **Impostazioni** — identità, connessione al server, contatti e codice QR, lingua, modalità Boss/Impiegato, notifiche e server SMTP, visibilità della reputazione, durata massima delle note vocali, ripristino, uscita e cancellazione dei dati locali.

## 4. Team, ruoli e modalità

Un team ha tre ruoli: **Proprietario**, **Amministratore** e **Membro**. Il proprietario e gli amministratori possono invitare e rimuovere membri, inviare messaggi broadcast e modificare le regole del team. Il proprietario non può essere rimosso.

Per invitare una persona, apri il team e copia o condividi il **Link di invito**: l'altra persona lo incolla in **Team → Unisciti al team**. Quando entra, riceve una copia dei dati del team.

Se la persona è già tra i tuoi **contatti** (rubrica), il proprietario del team può aggiungerla direttamente: nella scheda **Membri** tocca **Aggiungi dai contatti**, cerca il nome e tocca **Aggiungi contatto**. Il team le arriva nell'app; finché il suo dispositivo non conferma, il membro compare come **In attesa di conferma** e l'invito viene inviato di nuovo (fino a 12 ore). Un amministratore che non è proprietario trova invece **Invia link di invito**: il link arriva al contatto in chat, dove tocca **Unisciti al team** sotto il messaggio.

Ogni team funziona in una delle due modalità scelte alla creazione:

- **Semplice** — assegnazione diretta: il task arriva subito nella lista dell'assegnatario senza accettazione formale. La scadenza è facoltativa e l'approvazione non è richiesta.
- **Workflow** — il task inviato dal richiedente entra nella casella di arrivo dell'assegnatario, che deve accettarlo o rifiutarlo. La scadenza con data e ora è obbligatoria. L'assegnatario non può cambiare la scadenza; il richiedente può solo posticiparla. Al completamento il task torna al richiedente per l'approvazione, e solo dopo l'approvazione si possono assegnare i punti Thank You.

Le **Regole del team** (visibili a proprietario e amministratori nella pagina del team) permettono di attivare o disattivare:

- invito da parte dei richiedenti;
- creazione di liste da parte dei membri;
- creazione di task da parte dei membri;
- modifica della scadenza da parte degli assegnatari in modalità Semplice;
- trasferimento dei task da parte degli assegnatari;
- aggiunta di voci alla checklist da parte degli assegnatari;
- ritorno immediato al richiedente quando un task viene rifiutato;
- visibilità della reputazione per tutto il team.

## 5. Liste, progetti e template

Le **liste** organizzano i task all'interno di un team. Si creano dalla pagina del team con **Nuova lista** e si archiviano con **Archivia lista**: una lista archiviata non è più in primo piano ma i suoi task restano conservati.

I **progetti** raggruppano liste e task e hanno nome, codice, responsabile, stato (Pianificato, Attivo, In pausa, Completato, Annullato), periodo e colore. Si creano dalla pagina del team con **Nuovo progetto**. Aprendo un progetto si vedono avanzamento, task completati, scaduti, minuti stimati ed effettivi; si può cambiare stato, rinominarlo, creare nuove liste e vedere il riepilogo del progetto.

I **template** sono modelli di task riutilizzabili. Dalla pagina del team puoi salvare un template con **Salva come template**, usarlo per creare task in una lista con **Usa template**, esportarlo negli appunti con **Esporta** e importarlo incollandolo con **Importa**. I template condivisi sono visibili a tutti i membri del team.

## 6. Creare un task

Dal pulsante **+** in **I Miei Task**, oppure dal **+** dentro una lista, si apre la schermata **Nuovo task**. I campi disponibili sono:

- **Team** e **Lista** di destinazione (se la lista appartiene a un progetto, il progetto viene indicato);
- **Titolo** (obbligatorio), **Descrizione** e **Priorità** (Bassa, Media, Alta, Urgente);
- **Contatti di riferimento** (facoltativo, nomi separati da virgole): le persone di cui il task tratta. L'agent li trasforma in numeri di telefono dalla sua rubrica, così una chiamata da quella persona trova il task (vedi [L'agent e l'ecosistema](architecture.md#13-the-agent-and-the-ecosystem));
- **Scadenza** con data e ora; in modalità Workflow è obbligatoria quando si assegna il task;
- **Data di inizio** facoltativa: il task occupa un periodo e compare in ogni giorno del calendario e nell'esportazione `.ics`;
- **Minuti stimati** e **Ricorrenza** (Giornaliera, Settimanale o Mensile, con intervallo e data «Ripeti fino al»); la ricorrenza genera l'occorrenza successiva quando quella corrente viene completata;
- **Visibile dal**: il task non compare prima di quella data e ora;
- **Assegnatari**: scegli i membri oppure attiva **Assegna a tutti**;
- **Checklist**: aggiungi sottocompiti e indica se sono **Obbligatori** (contrassegnati con una stella); un sottocompito obbligatorio non spuntato blocca il completamento;
- **Promemoria**: puoi aggiungere un avviso 1 giorno o 3 ore prima della scadenza.

Premi **Crea** per salvare. In modalità Semplice il task va subito nella lista degli assegnatari; in modalità Workflow va nella loro casella di arrivo.

## 7. Il ciclo di vita di un task

Aprendo un task dalla lista si vede la sua scheda completa: stato, team, lista, progetto, scadenze, priorità, riepilogo dei completamenti, descrizione, assegnatari, storico e tutte le azioni consentite dal tuo ruolo e dallo stato attuale.

In modalità **Semplice** l'assegnatario può iniziare il lavoro, completare il task con una nota di completamento e vedere lo stato aggiornato. Il richiedente o un amministratore può annullare il task; dopo l'approvazione (se prevista) il task si può archiviare.

In modalità **Workflow** il percorso è:

1. Il richiedente crea il task e lo invia: compare nella casella di arrivo dell'assegnatario.
2. L'assegnatario **Accetta** oppure **Rifiuta** con un motivo. Se rifiuta, il task torna al richiedente (o resta aperto per gli altri assegnatari, secondo le regole del team).
3. Dopo l'accettazione l'assegnatario può **Avvia il lavoro** e poi **Completa**, inserendo una nota. Se ci sono sottocompiti obbligatori aperti il completamento è bloccato.
4. Il richiedente o un amministratore **Approva** oppure **Rifiuta il completamento** con un motivo. Un rifiuto riapre il task e aumenta il contatore delle rilavorazioni; dopo tre rilavorazioni compare un avviso di escalation.
5. Dopo l'approvazione il task si può **Archiviare**. Un task approvato o archiviato non si può più modificare né trasferire; i task annullati e archiviati sono definitivi.

Con più assegnatari ognuno ha il proprio stato e il riepilogo mostra «X su Y completati». Il task passa all'approvazione quando tutti gli assegnatari attivi hanno completato.

Il pulsante **Trasferisci** permette di passare il task a un altro membro del team (se il tuo ruolo e le regole del team lo consentono). La scadenza si modifica dalla scheda del task secondo le regole della modalità: in Workflow l'assegnatario non può toccarla e il richiedente può solo posticiparla.

## 8. Collaborazione sul task

Nella scheda del task trovi:

- **Checklist**: spunta i sottocompiti; i sottocompiti obbligatori sono segnati con una stella;
- **Commenti**: scrivi un commento e menziona un membro con `@Nome` per inviargli una notifica dedicata;
- **Allegati**: scegli un file dal dispositivo; il contenuto viaggia cifrato verso gli altri membri;
- **Note vocali**: scegli un file audio, indica la durata in secondi e, se vuoi, una trascrizione. La durata massima si imposta in **Impostazioni** (0 = nessun limite);
- **Cronometro**: l'assegnatario avvia e mette in pausa il cronometro per misurare il tempo effettivo, che confluisce nei report;
- **Promemoria**: richiedente e amministratori possono aggiungere promemoria (1 giorno o 3 ore prima);
- **Aggiungi al calendario**: genera un file `.ics` del task da condividere con qualsiasi calendario (Google Calendar, Outlook, Apple Calendar) senza che l'app si colleghi a un servizio esterno.

## 9. Calendario interno

Dall'icona del calendario in **I Miei Task** si apre il calendario interno, con vista **Mese** o **Settimana**. In alto puoi scegliere se vedere i tuoi task o quelli di un team. I task sono colorati con il colore del team; un task con una data di inizio occupa tutti i giorni del periodo. Sotto il calendario compare l'agenda del giorno selezionato: tocca un task per aprirlo. I task archiviati e annullati non compaiono.

## 10. Report e avanzamento

Dalla pagina del team, con **Report**, si apre il riepilogo del team: per ogni progetto mostra la percentuale di avanzamento, i task completati e scaduti, i minuti stimati ed effettivi; per ogni membro mostra task aperti e completati, scaduti, completati in orario o in ritardo e minuti effettivi. Toccando un progetto si apre la sua scheda dettagliata.

## 11. Punti Thank You e reputazione

In modalità Workflow, dopo l'approvazione di un task, il richiedente (o un amministratore) può assegnare al membro che lo ha completato un punto **Thank You** da 1 a 5 con un commento facoltativo. Se il task è stato completato in ritardo sono disponibili solo i punteggi 1 e 2. Ogni task può essere valutato una sola volta per assegnatario.

La reputazione è rappresentata da un fiore: **sbocciato** per una reputazione positiva, **neutro** per una reputazione pari a zero, **appassito** per una reputazione negativa. Il destinatario vede il proprio punteggio aggregato e il totale dei punti ricevuti oggi; il dettaglio dei singoli punti è riservato a proprietario e amministratori. La visibilità della reputazione verso il team si può disattivare dalle impostazioni.

## 12. Notifiche e posta elettronica

Toccando la **campanella** in alto a sinistra nella barra in alto trovi lo storico delle notifiche in-app (nuovi task, accettazioni, rifiuti, completamenti, approvazioni, commenti, menzioni, nuovi membri, messaggi broadcast, promemoria, scadenze superate); il numero rosso sulla campanella indica quante sono quelle non lette. Il pulsante **Segna tutto come letto** azzera il contatore.

In **Impostazioni** puoi configurare i canali: notifiche in-app, notifiche push (registrate ma non recapitate dal sistema operativo) e notifiche email. Per l'email servono il tuo server SMTP (host, porta, utente, password e indirizzo del mittente) e una cadenza di invio da 10 minuti a 24 ore. La password SMTP è conservata fuori dal file di stato.

## 13. Contatti e codice QR

La scheda **Contatti** elenca i tuoi contatti: toccandone uno si apre la chat con quella persona o con l'agent abbinato. In **Impostazioni** la sezione **Il mio contatto** mostra il tuo codice di contatto, anche come codice QR, con i pulsanti per copiarlo o condividerlo. Un'altra persona può aggiungerti come contatto con **Aggiungi contatto**: su Android, iOS e macOS può inquadrare il QR con la fotocamera, su Windows incolla il codice. I contatti conosciuti sono elencati anche nella stessa sezione. Il codice del contatto contiene il tuo ID e la chiave pubblica, non la passphrase.

## 14. Modalità impiegato e PIN

In **Impostazioni → Modalità** puoi impostare un PIN e passare da **Boss** a **Impiegato**. In modalità impiegato il dispositivo esegue soltanto le assegnazioni ricevute: non puoi creare team, invitare o rimuovere membri, inviare broadcast, creare liste o task, assegnare, trasferire, cambiare scadenze, creare promemoria o assegnare punti Thank You. Per tornare alla modalità Boss inserisci il PIN. Se dimentichi il PIN, l'unico modo per uscire è cancellare i dati locali e recuperare l'identità con la passphrase.

## 15. Backup, ripristino e cambio dispositivo

I dati vivono sui dispositivi dei membri, non su un server. Per spostarti su un altro dispositivo installa l'app, scegli **Recupera con la passphrase** e inserisci le tue dodici parole: l'identità viene ricreata e i membri del team, quando sono online, inviano una copia aggiornata dei dati. In **Impostazioni** il pulsante **Ripristina (Backup)** chiede nuovamente ai membri online l'invio dei dati dei team.

**Esci** scollega l'identità su questo dispositivo senza cancellare i dati condivisi; **Elimina** cancella tutti i dati locali del dispositivo (identità, team, task e impostazioni). I dati degli altri membri non vengono toccati.

## 16. Lingua

L'app sceglie automaticamente la lingua del dispositivo tra Italiano, English, Français, Español, Deutsch e Русский, con l'inglese come ripiego. Puoi cambiarla in qualsiasi momento da **Impostazioni → Lingua**.

## 17. Riservatezza e limiti

I messaggi sono cifrati e firmati: il router vede soltanto che un dispositivo si collega, il suo indirizzo IP, il momento della connessione e l'identificativo del destinatario, non il contenuto. Non ci sono Google, Firebase, analytics o crash reporter; l'unico servizio di rete è il router configurato. I dati sono conservati in un file locale: chi ha accesso allo schedario del dispositivo può leggerlo. Le notifiche con l'app chiusa richiedono il canale email configurato; non ci sono notifiche push del sistema operativo. Il router inoltra solo ai destinatari collegati, quindi lo scambio funziona quando entrambi i dispositivi sono online.

## 18. Problemi comuni

- **Non trovo l'icona dopo l'installazione** — con l'installatore Windows l'icona viene creata nel menu Start e, se selezionato, sul desktop. Con la versione portabile crea il collegamento come spiegato al punto 1.
- **Il collegamento non si apre** — sposta la cartella della versione portabile solo dopo aver aggiornato il collegamento, oppure usa l'installatore.
- **Il task non arriva** — controlla che entrambi i dispositivi siano connessi e che il contatto o il link di invito siano corretti; il router non conserva i messaggi per i dispositivi spenti.
- **Ho perso la passphrase** — senza passphrase non è possibile recuperare l'identità; su un dispositivo ancora collegato puoi copiarla da **Impostazioni → La tua identità → Copia Passphrase**.
- **Non ricordo il PIN della modalità impiegato** — cancella i dati locali e recupera l'identità con la passphrase.
