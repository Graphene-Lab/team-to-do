# Report dei test — Team To Do

- Data: 2027-01-01 12:22:27
- Ambiente: Microsoft Windows NT 10.0.26300.0 · .NET 10.0.16
- Controlli: 149 · passati 149 · falliti 0
- Esito: **superato**

| ID | Area | Cosa si verifica | Esito | Dettaglio |
|---|---|---|---|---|
| L01 | Localizzazione | I sei dizionari contengono tutte le chiavi | ✅ |  |
| L02 | Localizzazione | I nomi degli stati esistono nelle sei lingue | ✅ |  |
| L03 | Localizzazione | Ogni errore di dominio ha un messaggio localizzato | ✅ |  |
| L04 | Localizzazione | La lingua del device sceglie il dizionario, con fallback inglese | ✅ |  |
| T01 | Team | Creazione team semplice con owner attivo | ✅ |  |
| T02 | Team | Creazione team workflow | ✅ |  |
| T03 | Team | Il link di invito si legge e un link non valido è rifiutato | ✅ |  |
| T04 | Team | Tre utenti entrano e vedono gli stessi membri | ✅ |  |
| T05 | Team | Un secondo ingresso dello stesso utente è rifiutato | ✅ |  |
| T06 | Team | Il cambio di ruolo si propaga | ✅ |  |
| T07 | Team | La rimozione di un membro rifiuta le sue assegnazioni | ✅ |  |
| T08 | Team | L'owner non si può rimuovere | ✅ |  |
| T09 | Team | Le impostazioni del team si propagano ai membri | ✅ |  |
| T10 | Team | Un estraneo non accede al team | ✅ |  |
| LST01 | Liste | La lista creata si propaga | ✅ |  |
| LST02 | Liste | Il riordino si propaga | ✅ |  |
| LST03 | Liste | L'archiviazione nasconde la lista ma conserva i task | ✅ |  |
| TS01 | Task semplice | Il titolo vuoto è rifiutato | ✅ |  |
| TS02 | Task semplice | Un task senza assegnatari resta bozza | ✅ |  |
| TS03 | Task semplice | L'assegnazione diretta rende il task accettato per tutti | ✅ |  |
| TS04 | Task semplice | Due assegnatari completano e il riepilogo arriva a 2 su 2 | ✅ |  |
| TS05 | Task semplice | L'annullamento si propaga | ✅ |  |
| TS06 | Task semplice | Si archivia solo un task approvato | ✅ |  |
| TS07 | Task semplice | La scadenza segue i permessi della modalità semplice | ✅ |  |
| W01 | Task workflow | La scadenza è obbligatoria | ✅ |  |
| W02 | Task workflow | Senza assegnatari il task resta bozza e non è inviabile | ✅ |  |
| W03 | Task workflow | L'invio crea l'inbox e la notifica | ✅ |  |
| W04 | Task workflow | In attesa si può solo accettare o rifiutare | ✅ |  |
| W05 | Task workflow | L'accettazione porta il task ad accettato | ✅ |  |
| W06 | Task workflow | Il rifiuto dell'assegnatario torna al richiedente | ✅ |  |
| W07 | Task workflow | Con più assegnatari un rifiuto non chiude il task | ✅ |  |
| W08 | Task workflow | Con la policy il rifiuto torna subito al richiedente | ✅ |  |
| W09 | Task workflow | L'avvio porta il task in corso | ✅ |  |
| W10 | Task workflow | Il sottocompito obbligatorio blocca il completamento | ✅ |  |
| W11 | Task workflow | Il completamento chiede l'approvazione | ✅ |  |
| W12 | Task workflow | L'approvazione chiude il task | ✅ |  |
| W13 | Task workflow | Il rifiuto del completamento incrementa le rilavorazioni | ✅ |  |
| W14 | Task workflow | La riapertura permette di completare e approvare | ✅ |  |
| W15 | Task workflow | Tre rilavorazioni finiscono nell'escalation | ✅ |  |
| W16 | Task workflow | L'assegnatario non può cambiare la scadenza | ✅ |  |
| W17 | Task workflow | Il richiedente può solo posticipare, con storico | ✅ |  |
| W18 | Task workflow | Il trasferimento crea la nuova assegnazione | ✅ |  |
| W19 | Task workflow | Un task approvato non si trasferisce | ✅ |  |
| W20 | Task workflow | Gli stati terminali non cambiano più | ✅ |  |
| W21 | Task workflow | La scadenza superata porta il task a scaduto | ✅ |  |
| W22 | Task workflow | Un task in ritardo accetta solo punteggi 1 e 2 | ✅ |  |
| C01 | Collaborazione | Commento con menzione: notifica al menzionato | ✅ |  |
| C02 | Collaborazione | L'allegato arriva ai membri con il contenuto | ✅ |  |
| C03 | Collaborazione | La nota vocale richiede audio e rispetta la durata massima | ✅ |  |
| C04 | Collaborazione | Il sottocompito si propaga e si spunta | ✅ |  |
| C05 | Collaborazione | Il cronometro somma il tempo e lo propaga | ✅ |  |
| TB01 | Template e broadcast | Il template condiviso è visibile ai membri | ✅ |  |
| TB02 | Template e broadcast | Il template crea task con checklist e priorità | ✅ |  |
| TB03 | Template e broadcast | Il template si esporta e si importa | ✅ |  |
| TB04 | Template e broadcast | Il broadcast arriva a tutti e i membri non lo inviano | ✅ |  |
| F01 | Thank You | I punti si assegnano solo dopo l'approvazione | ✅ |  |
| F02 | Thank You | Il punteggio deve essere tra 1 e 5 | ✅ |  |
| F03 | Thank You | Reputazione, fiore e totale giornaliero | ✅ |  |
| F04 | Thank You | Il dettaglio è riservato agli amministratori | ✅ |  |
| F05 | Thank You | Lo stesso task non si valuta due volte | ✅ |  |
| N01 | Notifiche | Storico, non lette e segna tutto come letto | ✅ |  |
| N02 | Notifiche | Il promemoria è soppresso sui task chiusi | ✅ |  |
| N03 | Notifiche | Il promemoria arriva alla scadenza calcolata | ✅ |  |
| N04 | Notifiche | La cadenza email aggrega e rispetta l'intervallo | ✅ |  |
| N05 | Notifiche | I trigger del ciclo di vita arrivano ai destinatari | ✅ |  |
| X01 | Sicurezza | Un messaggio duplicato viene applicato una volta | ✅ |  |
| X02 | Sicurezza | Un comando da un estraneo è rifiutato | ✅ |  |
| X03 | Sicurezza | Il join per un altro utente è rifiutato | ✅ |  |
| X04 | Sicurezza | Uno snapshot da un estraneo è ignorato | ✅ |  |
| X05 | Sicurezza | Ogni transizione non prevista è rifiutata | ✅ |  |
| X06 | Sicurezza | Un task terminale non cambia più | ✅ |  |
| X07 | Sicurezza | Il cambio device recupera il team con lo snapshot | ✅ |  |
| X08 | Sicurezza | Una notifica per un altro destinatario è ignorata | ✅ |  |
| X09 | Sicurezza | I task del team non sono visibili agli estranei | ✅ |  |
| P01 | Permessi | La matrice dei permessi rispetta il ruolo | ✅ |  |
| P02 | Permessi | Un membro non crea liste se la policy lo vieta | ✅ |  |
| P03 | Permessi | Un membro non crea task se la policy lo vieta | ✅ |  |
| P04 | Permessi | Un membro non assegna senza delega | ✅ |  |
| P05 | Permessi | L'assegnatario non crea promemoria | ✅ |  |
| P06 | Permessi | L'assegnatario non trasferisce se la policy lo vieta | ✅ |  |
| P07 | Permessi | L'assegnatario non aggiunge checklist se la policy lo vieta | ✅ |  |
| P08 | Permessi | Un membro non modifica le impostazioni del team | ✅ |  |
| P09 | Permessi | Un membro non rimuove altri membri | ✅ |  |
| P10 | Permessi | L'assegnatario non approva il proprio lavoro | ✅ |  |
| D01 | Identità | Il nome visualizzato si propaga ai membri | ✅ |  |
| D02 | Identità | Un nome visualizzato vuoto è rifiutato | ✅ |  |
| D03 | Identità | Il codice del contatto letto dal QR aggiunge il contatto | ✅ |  |
| M01 | Multi assegnatario | Il task è attivo alla prima accettazione | ✅ |  |
| M02 | Multi assegnatario | L'approvazione arriva solo quando tutti completano | ✅ |  |
| M04 | Multi assegnatario | Chi ha accettato completa senza attendere gli altri | ✅ |  |
| M03 | Multi assegnatario | Dopo un rifiuto il richiedente riassegna | ✅ |  |
| S01 | Visibilità | Il task non è visibile prima della data di inizio | ✅ |  |
| S02 | Visibilità | Descrizione e priorità si propagano | ✅ |  |
| N06 | Notifiche | Più promemoria si ricalcolano dopo il posticipo | ✅ |  |
| N07 | Notifiche | Il digest email contiene il testo e rispetta la disattivazione | ✅ |  |
| N08 | Notifiche | Con le notifiche in-app spente lo storico resta vuoto | ✅ |  |
| N09 | Notifiche | Il testo della notifica è formattato con gli argomenti | ✅ |  |
| CAL01 | Calendario | L'export .ics contiene l'evento e ignora i task senza scadenza | ✅ |  |
| CAL02 | Calendario | I task sono raggruppati per giorno e colorati per team | ✅ |  |
| CAL03 | Calendario | Un task non visibile prima della data di inizio non compare | ✅ |  |
| SP01 | Creazione vocale | Il parser riconosce le sei lingue | ✅ |  |
| SEC01 | Sicurezza | Un'approvazione remota fuori stato è rifiutata | ✅ |  |
| SEC02 | Sicurezza | Un trasferimento remoto da un estraneo è rifiutato | ✅ |  |
| SEC03 | Sicurezza | Un cambio scadenza remoto da un membro è rifiutato | ✅ |  |
| SEC04 | Sicurezza | Un promemoria remoto dall'assegnatario è rifiutato | ✅ |  |
| SEC05 | Sicurezza | Solo l'admin cambia i ruoli, ognuno il proprio nome | ✅ |  |
| SEC06 | Sicurezza | Un membro non modifica il team via protocollo | ✅ |  |
| SEC07 | Sicurezza | Un membro non invia broadcast via protocollo | ✅ |  |
| SEC08 | Sicurezza | Solo il richiedente assegna i punti via protocollo | ✅ |  |
| T11 | Team | L'ultimo owner non si può declassare | ✅ |  |
| T12 | Team | Un membro rimosso può rientrare col link | ✅ |  |
| T13 | Team | La rimozione annulla il task senza altri assegnatari | ✅ |  |
| TB05 | Template e broadcast | Un template privato non si usa né si esporta | ✅ |  |
| C06 | Collaborazione | Il cronometro somma più sessioni | ✅ |  |
| PR01 | Progetti | Il progetto si propaga e il report conta le sue attività | ✅ |  |
| PR02 | Progetti | Un progetto senza permesso non si crea | ✅ |  |
| PR03 | Periodo | Un task multi-giorno occupa tutti i giorni del periodo | ✅ |  |
| PR04 | Periodo | L'inizio dopo la scadenza è rifiutato | ✅ |  |
| PR05 | Calendario | La vista team mostra i task di tutti i membri | ✅ |  |
| PR06 | Ricorrenza | Il task ricorrente genera la scadenza successiva | ✅ |  |
| PR07 | Ricorrenza | La serie si ferma alla data finale | ✅ |  |
| PR08 | Modalità impiegato | Senza PIN non si entra in modalità impiegato | ✅ |  |
| PR09 | Modalità impiegato | In modalità impiegato non si assegnano task e si esce solo col PIN | ✅ |  |
| AG01 | Agente | L'abbinamento aggiunge l'agent come contatto e membro attivo dei miei team | ✅ |  |
| AG02 | Agente | Il task assegnato all'agent gli arriva e lui lo accetta | ✅ |  |
| AG04 | Agente | Uno snapshot arrivato prima del team crea comunque team, membri e task | ✅ |  |
| AG03 | Agente | Il nuovo nome dell'agent rinomina anche il contatto | ✅ |  |
| AG05 | Agente | Un task workflow scaduto prima dell'accettazione si accetta lo stesso | ✅ |  |
| AG06 | Agente | Un task chiuso non si riassegna | ✅ |  |
| AG07 | Agente | La ricorrenza creata dall'agent resta del richiedente | ✅ |  |
| CH01 | Chat | Due contatti si scrivono in chat: consegna, risposta e non letti | ✅ |  |
| CH02 | Chat | Si può scrivere all'agent abbinato, che risponde come contatto | ✅ |  |
| CH03 | Chat | Messaggio vuoto o contatto sconosciuto rifiutati | ✅ |  |
| OR01 | Chat | Un comando arrivato prima del task viene applicato quando il task arriva | ✅ |  |
| MR01 | Chat | Un TaskUpsert non cancella i commenti arrivati dopo la sua costruzione | ✅ |  |
| AG08 | Agente | Un doppio completamento di un task ricorrente non crea due cloni | ✅ |  |
| IN01 | Inviti | Il proprietario aggiunge un contatto conosciuto: entra nel team e conferma | ✅ |  |
| IN02 | Inviti | Contatto offline: l'invito resta in attesa e riparte alla riconnessione | ✅ |  |
| IN03 | Inviti | Un admin non può aggiungere direttamente: manda il link di invito in chat | ✅ |  |
| IN04 | Inviti | Invito mai confermato: scade, il membro viene tolto e l'owner è avvisato | ✅ |  |
| IN05 | Inviti | L'agent abbinato si aggiunge dai contatti come un membro qualsiasi | ✅ |  |
| IN06 | Inviti | Il link rigenerato da un admin porta la chiave del proprietario: il nuovo contatto entra | ✅ |  |
| CT01 | Contatti | A aggiunge B dal codice: B riceve il contatto di A e risponde; lo scambio si ferma | ✅ |  |
| CT02 | Contatti | Aggiungere di nuovo lo stesso contatto non rispedisce la scheda | ✅ |  |
| CT03 | Contatti | Una scheda da uno sconosciuto lo aggiunge e risponde una volta sola | ✅ |  |
| CT04 | Contatti | Una scheda che dichiara un altro utente viene ignorata | ✅ |  |
| CT05 | Contatti | L'abbinamento dell'agent gli invia la mia scheda e l'agent risponde | ✅ |  |
| CT06 | Contatti | Scheda a un contatto offline: resta in attesa e viene rispedita al tentativo successivo | ✅ |  |
| CT07 | Contatti | Chi entra in un team dal link ha il proprietario in rubrica e gli invia la sua scheda | ✅ |  |

## Note

- La suite usa il transport in memoria: verifica il protocollo e il dominio, non la rete.
- Il server di produzione è stato provato a parte con due istanze reali dell'app (vedi
  `docs/implementation-matrix.md`).
- Il tempo del cronometro e le scadenze dipendono dall'orologio del test, quindi sono ripetibili.
