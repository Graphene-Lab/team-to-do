# Specifica Funzionale Dettagliata — App “Team To Do”

## 1. Scopo del documento

Questo documento descrive in modo completo e non ambiguo il funzionamento dell’app “Team To Do”, così che un LLM o un team di sviluppo possa comprenderne entità, ruoli, stati, flussi, regole, notifiche, permessi e casi limite. L’app è un’applicazione di gestione collaborativa di attività (“task”) per team. Non coincide con “Microsoft To Do”.

Il documento è strutturato per essere consumato da un LLM come contratto operativo: utilizza verbi normativi espliciti, tabelle di transizione di stato, criteri di accettazione verificabili e una rappresentazione sintetica finale. La ricerca mostra che le specifiche destinate ad agenti AI funzionano meglio quando separano il livello umano (narrazione, contesto) dal livello macchina (regole IF/WHEN/THEN numerate, stati espliciti, criteri EARS “shall”).

## 2. Convenzioni linguistiche e normative

- **DEVE / OBBLIGATORIO**: requisito vincolante. Il verbo “shall” è il verbo normativo di riferimento (IEEE 29148 / EARS).
- **PUÒ / OPZIONALE**: requisito configurabile o dipendente dalla modalità.
- **NON DEVE**: divieto assoluto.
- **Task / ToDo**: attività elementare gestita dall’app.
- **Team**: gruppo di utenti che collabora su liste e task.
- **Lista**: contenitore logico di task, associato a un progetto o contesto.
- **Richiedente**: utente che crea o assegna un task e ne richiede l’esecuzione.
- **Assegnatario / Destinatario**: utente a cui è assegnato un task.
- **Owner / Admin del team**: utente con poteri amministrativi sul team.
- **Membro**: utente appartenente a un team.
- **Inbox (casella di posta in arrivo)**: area in cui il destinatario riceve i task in attesa di accettazione (solo Modalità B).
- **Rework / Riapertura**: ritorno di un task rifiutato o non approvato allo stato di lavoro attivo, con registrazione del contatore di rilavorazione.

## 3. Modalità operative configurabili

L’app DEVE supportare due modalità di funzionamento, selezionabili a livello di team o configurazione globale.

### 3.1 Modalità A — Collaborativa Semplice (modello TeamToDo iOS/Android)

- I task possono essere creati e assegnati direttamente.
- L’assegnatario riceve il task nella propria lista senza obbligo di accettazione formale.
- Il completamento può essere immediato.
- L’approvazione del richiedente è opzionale.
- Le scadenze possono essere modificate secondo permessi.
- Non sono previsti punti “Thank You” obbligatori.
- Sono supportati: creazione vocale del task (es. “Compra il latte, assegnalo a tutti”), stato individuale per assegnatario con riepilogo “3/5 completati”, badge gerarchici per team/liste/task, notifiche push per nuovi task, completamenti, nuovi membri e commenti, storico notifiche, “segna tutto come letto”, sincronizzazione Google Calendar con aggiornamento automatico degli eventi al completamento del task, e cambio lingua IT/EN.

### 3.2 Modalità B — Workflow con Responsabilizzazione (modello Team ToDo giapponese)

- Il task inviato dal richiedente entra nella inbox del destinatario.
- Il destinatario DEVE accettare il task perché entri nella sua lista personale.
- Al completamento, il task torna al richiedente per approvazione; solo dopo l’approvazione scompare dalla lista del richiedente.
- La scadenza con ora è impostata dal richiedente.
- Il destinatario NON PUÒ modificare la scadenza.
- Solo il richiedente PUÒ posticipare la scadenza; NON PUÒ anticiparla.
- Al completamento approvato, il richiedente PUÒ assegnare un punteggio “Thank You” da 1 a 5.
- I punti producono una reputazione visibile tramite indicatori grafici a forma di fiori: fiori che sbocciano per punteggi positivi, fiori che appassiscono per punteggi negativi.
- Sono supportati: reminder email multipli per singolo task (es. 3 giorni prima, 1 giorno prima, 3 ore prima), data di inizio visibilità del task, checklist di requisiti obbligatori, template condivisi, cronometro per misurare il tempo effettivo, e trasferimento/“申し送り” del task a un altro membro.

## 4. Entità del dominio e schema dati

### 4.1 User

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `user_id` | string | Sì | Identificatore univoco |
| `display_name` | string | Sì | Nome visualizzato |
| `email` | string | Sì | Indirizzo email |
| `avatar_url` | string | No | |
| `notification_preferences` | object | Sì | Configurazione canali e cadenza |
| `reputation_score` | number | No | Solo Modalità B; aggregato dei Thank You Point |
| `locale` | enum(`IT`,`EN`,…) | Sì | Lingua interfaccia |
| `timezone` | string | Sì | Per calcolo scadenze |
| `created_at` | datetime | Sì | |
| `updated_at` | datetime | Sì | |

### 4.2 Team

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `team_id` | string | Sì | |
| `name` | string | Sì | |
| `owner_id` | string | Sì | Deve corrispondere a una membership `OWNER` attiva |
| `mode` | enum(`SIMPLE`,`WORKFLOW`) | Sì | Determina il comportamento dell’intero team |
| `invite_link` | string | Sì | Generato automaticamente; condivisibile via link/email/WhatsApp |
| `invite_email_enabled` | boolean | Sì | |
| `color` | string | No | Colore personalizzato del team, usato per bordo task in “I Miei Task” |
| `created_at` | datetime | Sì | |
| `updated_at` | datetime | Sì | |

### 4.3 Membership

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `membership_id` | string | Sì | |
| `team_id` | FK Team | Sì | |
| `user_id` | FK User | Sì | |
| `role` | enum(`OWNER`,`ADMIN`,`MEMBER`) | Sì | |
| `status` | enum(`INVITED`,`ACTIVE`,`REMOVED`) | Sì | |
| `joined_at` | datetime | Sì se `ACTIVE` | |

Regole:
- Ogni team DEVE avere almeno un `OWNER` attivo.
- Un utente PUÒ appartenere a più team.
- Un utente PUÒ essere assegnatario di task in più team.
- La rimozione di un membro con assegnazioni attive DEVE attivare la procedura di riassegnazione o rifiuto (Sezione 12).

### 4.4 List

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `list_id` | string | Sì | |
| `team_id` | FK Team | Sì | |
| `name` | string | Sì | |
| `description` | string | No | |
| `created_by` | FK User | Sì | |
| `archived` | boolean | Sì | Default `false` |
| `order_index` | integer | Sì | Per riordino drag-and-drop |
| `created_at` | datetime | Sì | |
| `updated_at` | datetime | Sì | |

Regole:
- Una lista appartiene a un solo team.
- L’archiviazione NON elimina i task; li rende non attivi nella vista principale.
- Il riordino delle liste DEVE essere persistito e sincronizzato cross-device.

### 4.5 Task

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `task_id` | string | Sì | |
| `team_id` | FK Team | Sì | |
| `list_id` | FK List | Sì | |
| `title` | string(1–200) | Sì | Non vuoto |
| `description` | text | No | |
| `created_by` | FK User | Sì | Richiedente |
| `due_at` | datetime | Obbligatoria in WORKFLOW; opzionale in SIMPLE | Include ora |
| `start_visibility_at` | datetime | No | Solo WORKFLOW; il task non è visibile prima di questa data |
| `priority` | enum(`LOW`,`MEDIUM`,`HIGH`,`URGENT`) | No | |
| `status` | enum (Sezione 6.1) | Sì | Stato globale |
| `acceptance_required` | boolean | Sì | `true` in WORKFLOW |
| `approval_required` | boolean | Sì | `true` in WORKFLOW |
| `rework_count` | integer | Sì | Default `0`; incrementato a ogni rifiuto/riapertura |
| `created_at` | datetime | Sì | |
| `updated_at` | datetime | Sì | |
| `completed_at` | datetime | No | |
| `approved_at` | datetime | No | |
| `archived_at` | datetime | No | |

Regole:
- Il titolo DEVE essere non vuoto.
- Un task DEVE appartenere a una lista e a un team.
- Un task PUÒ avere uno o più assegnatari.
- Un task PUÒ avere zero o più sottocompiti, commenti, allegati, note vocali, reminder e voci di cronometro.
- In WORKFLOW, la modifica di `due_at` è disciplinata dalla Sezione 9.
- Se `rework_count ≥ 3`, il sistema DOVREBBE segnalare il task come “ad alta complessità” e suggerire escalation.

### 4.6 TaskAssignment

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `assignment_id` | string | Sì | |
| `task_id` | FK Task | Sì | |
| `user_id` | FK User | Sì | |
| `status` | enum (Sezione 6.3) | Sì | |
| `accepted_at` | datetime | No | |
| `completed_at` | datetime | No | |
| `rejected_at` | datetime | No | |
| `rejection_reason` | text | No | |
| `completion_note` | text | No | |
| `approval_status` | enum(`NOT_REQUIRED`,`PENDING`,`APPROVED`,`REJECTED`) | Sì | |
| `time_spent_seconds` | integer | No | Da cronometro |

Regole:
- Un task con più assegnatari DEVE mostrare lo stato individuale di ciascuno.
- La UI DEVE mostrare un riepilogo del tipo “3 su 5 completati”.
- In WORKFLOW, il task globale passa a `PENDING_APPROVAL` solo quando TUTTE le assegnazioni attive sono `COMPLETED`.
- Il completamento globale in SIMPLE avviene quando tutti gli assegnatari sono `COMPLETED` oppure quando il richiedente chiude il task.

### 4.7 Subtask / ChecklistItem

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `subtask_id` | string | Sì | |
| `task_id` | FK Task | Sì | |
| `title` | string | Sì | |
| `completed` | boolean | Sì | Default `false` |
| `required` | boolean | Sì | Default `false` |
| `assigned_to` | FK User | No | |
| `order_index` | integer | Sì | |

Regole:
- Se un sottocompito è `required = true`, il task NON PUÒ essere marcato completato finché quel sottocompito non è `completed = true`.
- I sottocompiti possono essere creati dal richiedente o, se consentito, dagli assegnatari.
- I sottocompiti possono essere riordinati.

### 4.8 Comment

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `comment_id` | string | Sì | |
| `task_id` | FK Task | Sì | |
| `author_id` | FK User | Sì | |
| `body` | text | Sì | |
| `mentions` | array\<user_id\> | No | Genera notifiche di menzione |
| `created_at` | datetime | Sì | |

### 4.9 Attachment

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `attachment_id` | string | Sì | |
| `task_id` | FK Task | Sì | |
| `uploaded_by` | FK User | Sì | |
| `file_url` / storage_ref | string | Sì | |
| `file_type` | string | Sì | |
| `file_name` | string | Sì | |
| `created_at` | datetime | Sì | |

Regole:
- Sono consentiti allegati generici, immagini e screenshot incollati.
- Gli allegati sono visibili secondo i permessi del task.

### 4.10 VoiceNote

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `voice_note_id` | string | Sì | |
| `task_id` | FK Task | Sì | |
| `comment_id` | FK Comment | No | Se la nota vocale è allegata a un commento |
| `author_id` | FK User | Sì | |
| `audio_url` | string | Sì | |
| `duration_seconds` | integer | Sì | |
| `transcription` | text | No | Trascrizione automatica opzionale |
| `created_at` | datetime | Sì | |

Regole:
- Una nota vocale è associata a un task o a un commento.
- La durata massima predefinita DOVREBBE essere 30 secondi, configurabile.
- La riproduzione DEVE essere disponibile ai membri autorizzati.
- La registrazione PUÒ continuare in background con schermo bloccato.

### 4.11 Reminder

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `reminder_id` | string | Sì | |
| `task_id` | FK Task | Sì | |
| `offset_before_due` | interval | Sì | Es. 3 giorni, 1 giorno, 3 ore |
| `channel` | enum(`EMAIL`,`PUSH`,`IN_APP`) | Sì | |
| `sent` | boolean | Sì | |
| `sent_at` | datetime | No | |

Regole:
- Un task PUÒ avere più reminder con offset diversi.
- I reminder sono configurabili dal richiedente al momento della creazione o in seguito.
- Il sistema DEVE generare il reminder all’orario calcolato come `due_at − offset_before_due`.

### 4.12 StopwatchEntry

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `stopwatch_id` | string | Sì | |
| `assignment_id` | FK TaskAssignment | Sì | |
| `started_at` | datetime | Sì | |
| `paused_at` | datetime | No | |
| `resumed_at` | datetime | No | |
| `accumulated_seconds` | integer | Sì | Tempo totale esclusa pausa |
| `running` | boolean | Sì | |

Regole:
- Il cronometro PUÒ essere avviato, messo in pausa e ripreso.
- Il tempo accumulato DEVE essere salvato in `TaskAssignment.time_spent_seconds` al completamento.

### 4.13 Template

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `template_id` | string | Sì | |
| `team_id` | FK Team | Sì | |
| `name` | string | Sì | |
| `created_by` | FK User | Sì | |
| `is_shared` | boolean | Sì | Se `true`, tutti i membri possono usarlo |
| `task_payload` | object | Sì | Titolo, descrizione, checklist, priorità, ecc. |
| `exportable` | boolean | Sì | Consente export/import tra membri |

Regole:
- I template condivisi sono utilizzabili da tutti i membri del team.
- Un template PUÒ includere più task predefiniti da applicare in blocco.

### 4.14 Notification

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `notification_id` | string | Sì | |
| `recipient_id` | FK User | Sì | |
| `type` | enum (Sezione 8.2) | Sì | |
| `entity_type` | enum(`TASK`,`COMMENT`,`TEAM`,`ASSIGNMENT`,`APPROVAL`,`MENTION`,`BROADCAST`) | Sì | |
| `entity_id` | string | Sì | |
| `channel` | enum(`PUSH`,`EMAIL`,`IN_APP`) | Sì | |
| `status` | enum(`QUEUED`,`SENT`,`READ`) | Sì | |
| `created_at` | datetime | Sì | |

### 4.15 CalendarEvent

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `calendar_event_id` | string | Sì | |
| `task_id` | FK Task | Sì | |
| `assignment_id` | FK TaskAssignment | No | |
| `provider` | enum(`GOOGLE_CALENDAR`) | Sì | |
| `external_event_id` | string | Sì | |
| `sync_status` | enum(`SYNCED`,`PENDING`,`ERROR`,`DELETED`) | Sì | |
| `last_synced_at` | datetime | No | |

Regole:
- I task con scadenza possono essere sincronizzati con Google Calendar.
- L’evento DEVE aggiornarsi quando cambia lo stato del task, la scadenza o il completamento.
- Se il task viene archiviato o eliminato, l’evento DEVE essere rimosso o marcato come cancellato.

### 4.16 ThankYouPoint / Feedback (solo Modalità B)

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `feedback_id` | string | Sì | |
| `task_id` | FK Task | Sì | |
| `assignment_id` | FK TaskAssignment | Sì | |
| `from_user_id` | FK User | Sì | Richiedente |
| `to_user_id` | FK User | Sì | Assegnatario |
| `score` | integer(1–5) | Sì | 1–2 negativi, 3 neutro, 4–5 positivi |
| `comment` | text | No | |
| `created_at` | datetime | Sì | |

Regole:
- Il punteggio PUÒ essere assegnato solo dopo l’approvazione del task.
- Score 1–2: indicatore fiore appassito; impatto negativo sulla reputazione.
- Score 3: fiore stabile/neutro.
- Score 4–5: fiore sbocciato; impatto positivo.
- Se il task è stato completato dopo `due_at`, il sistema DEVE limitare i punteggi disponibili ai soli valori negativi (1–2), indipendentemente dalla qualità dell’output.
- Il punteggio individuale NON DEVE essere reso pubblico in forma nominativa; l’assegnatario vede solo il totale giornaliero dei punti ricevuti.
- La reputazione aggregata PUÒ essere visibile ai membri del team secondo configurazione; l’admin PUÒ vedere il dettaglio dei punteggi per membro.

### 4.17 BroadcastMessage

| Campo | Tipo | Obbligatorio | Note |
|---|---|---|---|
| `message_id` | string | Sì | |
| `team_id` | FK Team | Sì | |
| `sender_id` | FK User | Sì | Deve essere `OWNER` o `ADMIN` |
| `body` | text | Sì | |
| `created_at` | datetime | Sì | |

## 5. Ruoli e permessi

| Azione | Owner/Admin | Richiedente | Assegnatario | Membro |
|---|---:|---:|---:|---:|
| Creare team | Sì | Sì | Sì | Sì |
| Invitare membri | Sì | Configurabile | No | No |
| Rimuovere membri | Sì | No | No | No |
| Creare lista | Sì | Sì | Configurabile | Configurabile |
| Archiviare lista | Sì | Sì se creator | No | No |
| Creare task | Sì | Sì | Configurabile | Configurabile |
| Assegnare task | Sì | Sì | No salvo delega | No |
| Accettare task (WORKFLOW) | N/A | N/A | Sì | N/A |
| Trasferire task (申し送り) | Sì | Sì | Configurabile | No |
| Completare task | Sì se assegnato | No | Sì | Sì se assegnato |
| Approvare task (WORKFLOW) | Sì | Sì | No | No |
| Modificare scadenza WORKFLOW | Sì | Solo posticipo | No | No |
| Commentare | Sì | Sì | Sì | Sì se accesso task |
| Allegare file | Sì | Sì | Sì | Sì se accesso task |
| Registrare nota vocale | Sì | Sì | Sì | Sì se accesso task |
| Creare reminder | Sì | Sì | No | No |
| Usare cronometro | Sì se assegnato | No | Sì | No |
| Creare/usare template | Sì | Sì | Sì se condiviso | Sì se condiviso |
| Inviare broadcast | Sì | No | No | No |
| Assegnare Thank You Point | Sì | Sì | No | No |

“Configurabile” significa che il comportamento è determinato dalle impostazioni del team.

## 6. Macchina a stati esplicita

La macchina a stati DEVE essere implementata con stati espliciti e transizioni validate; transizioni non elencate nella tabella 6.2 DEVONO generare un’eccezione di dominio.

### 6.1 Stato globale del Task

| Stato | Significato |
|---|---|
| `CREATED` | Task creato, non ancora inviato o assegnato. |
| `PENDING_ACCEPTANCE` | In attesa che gli assegnatari accettino. Solo WORKFLOW. |
| `ACCEPTED` | Almeno un assegnatario ha accettato; task attivo. |
| `IN_PROGRESS` | Almeno un assegnatario ha avviato il lavoro. |
| `COMPLETED_BY_ASSIGNEES` | Tutti gli assegnatari hanno completato; in attesa di approvazione se richiesta. |
| `PENDING_APPROVAL` | In attesa di approvazione del richiedente. Solo WORKFLOW o se `approval_required = true`. |
| `APPROVED` | Approvato dal richiedente. |
| `REJECTED` | Rifiutato dal richiedente; torna agli assegnatari con `rework_count++`. |
| `REOPENED` | Riaperto dopo rifiuto o dopo completamento; stato di lavoro attivo. |
| `OVERDUE` | Scadenza superata e task non completato. |
| `CANCELLED` | Annullato dal richiedente o owner. |
| `ARCHIVED` | Chiuso e archiviato; stato finale. |

### 6.2 Tabella di transizione completa

Ogni combinazione stato-evento non elencata DEVE essere rifiutata con errore esplicito. La tabella sotto elenca le transizioni ammesse; tutte le altre sono invalide.

| Da | Evento | A | Condizioni / Effetti |
|---|---|---|---|
| `CREATED` | Invio/assegnazione in WORKFLOW | `PENDING_ACCEPTANCE` | Almeno un assegnatario; `due_at` valorizzata |
| `CREATED` | Assegnazione in SIMPLE | `ACCEPTED` | Assegnazione diretta |
| `PENDING_ACCEPTANCE` | Tutti gli assegnatari accettano | `ACCEPTED` | Nessun rifiuto pendente |
| `PENDING_ACCEPTANCE` | Un assegnatario rifiuta | `REJECTED` o `REOPENED` | Secondo configurazione; notifica al richiedente |
| `PENDING_ACCEPTANCE` | Scadenza superata senza accettazione | `OVERDUE` | Notifica a richiedente e assegnatari |
| `ACCEPTED` | Assegnatario avvia lavoro | `IN_PROGRESS` | Opzionale |
| `ACCEPTED` / `IN_PROGRESS` | Assegnatario completa (tutte le assegnazioni `COMPLETED`) | `COMPLETED_BY_ASSIGNEES` | Sottocompiti `required` tutti completati |
| `ACCEPTED` / `IN_PROGRESS` | Scadenza superata | `OVERDUE` | `due_at < now` e stato non terminale |
| `OVERDUE` | Assegnatario completa | `COMPLETED_BY_ASSIGNEES` | Il completamento tardivo è registrato |
| `COMPLETED_BY_ASSIGNEES` | Richiedente approva | `APPROVED` | Se `approval_required = true` |
| `COMPLETED_BY_ASSIGNEES` | Richiedente rifiuta | `REJECTED` | `rework_count++`; motivo obbligatorio |
| `REJECTED` | Assegnatario riprende | `REOPENED` | Notifica al richiedente |
| `REOPENED` | Assegnatario completa di nuovo | `COMPLETED_BY_ASSIGNEES` | Sottocompiti obbligatori ricontrollati |
| `APPROVED` | Archiviazione | `ARCHIVED` | Manuale o automatica; stato finale |
| Qualsiasi stato attivo | Annullamento | `CANCELLED` | Richiedente o owner; stato finale |
| `CANCELLED` / `ARCHIVED` | — | — | Stato terminale: nessuna transizione in uscita |

### 6.3 Stato individuale dell’assegnazione

| Stato | Significato |
|---|---|
| `PENDING_ACCEPTANCE` | In attesa di accettazione. |
| `ACCEPTED` | Accettato; in lista personale. |
| `IN_PROGRESS` | Lavoro avviato. |
| `COMPLETED` | Completato dall’assegnatario. |
| `REJECTED` | Rifiutato dall’assegnatario. |
| `REOPENED` | Riaperto dopo rifiuto del richiedente. |

Regola:
- Il riepilogo multi-assegnatario DEVE essere calcolato come numero di assegnazioni in stato `COMPLETED` rispetto al totale delle assegnazioni attive (esclusi `REJECTED` definitivi).

## 7. Flussi di interazione

### 7.1 Creazione team
1. L’utente crea un team inserendo il nome e, opzionalmente, un colore.
2. L’app genera `team_id` e `invite_link`.
3. L’utente PUÒ invitare membri via email o condividere il link (WhatsApp, email, ecc.).
4. L’invitato apre il link o riceve l’email e accetta.
5. L’invitato diventa `ACTIVE`.
6. Il creatore diventa `OWNER`.

### 7.2 Creazione lista
1. Un utente autorizzato crea una lista nel team.
2. La lista è visibile a tutti i membri attivi.
3. La lista può essere riordinata via drag-and-drop e archiviata, ma non eliminata definitivamente senza permesso owner.
4. Il riordino è sincronizzato cross-device.

### 7.3 Creazione e invio task — Modalità A (SIMPLE)
1. Il richiedente crea un task con titolo obbligatorio e campi opzionali.
2. Assegna uno o più membri.
3. Il task appare immediatamente nella lista del team e in “I Miei Task” degli assegnatari.
4. Gli assegnatari possono completarlo senza accettazione formale.
5. Se `approval_required = true`, dopo il completamento il richiedente approva o rifiuta.

### 7.4 Creazione e invio task — Modalità B (WORKFLOW)
1. Il richiedente crea un task.
2. Imposta titolo, descrizione, `due_at` (obbligatoria, con ora), `start_visibility_at` opzionale, assegnatari, sottocompiti obbligatori, allegati, note vocali e reminder multipli.
3. All’invio, il task entra nella inbox di ciascun assegnatario con stato `PENDING_ACCEPTANCE`.
4. L’assegnatario vede il task e può accettarlo o rifiutarlo.
5. Se accetta, il task entra nella sua lista personale e in “I Miei Task”.
6. Se rifiuta, il richiedente riceve notifica e può riassegnare, modificare o annullare.
7. Quando tutte le assegnazioni attive sono `COMPLETED` e i sottocompiti obbligatori sono completati, il task passa a `COMPLETED_BY_ASSIGNEES` e poi a `PENDING_APPROVAL`.
8. Il richiedente approva o rifiuta.
9. Se approva, il task è `APPROVED`; il richiedente può assegnare Thank You Point 1–5.
10. Se rifiuta, il task torna `REJECTED` con `rework_count++`; l’assegnatario può riprenderlo e ricompletarlo.

### 7.5 Trasferimento task (“申し送り”)
1. In WORKFLOW, un assegnatario PUÒ trasferire un task accettato a un altro membro del team, secondo configurazione.
2. Il trasferimento crea una nuova assegnazione `PENDING_ACCEPTANCE` per il nuovo membro e marca la precedente come `REJECTED` con motivo “trasferito”.
3. Il richiedente riceve notifica del trasferimento.
4. Il task rimane nello stesso stato globale, ma il conteggio delle assegnazioni attive si aggiorna.

### 7.6 “I Miei Task”
1. La vista aggrega tutti i task assegnati all’utente, da tutti i team.
2. DEVE mostrare almeno: titolo, team (nome e colore), lista, scadenza, stato, stato individuale.
3. DEVE permettere filtri per team, stato, scadenza e priorità.
4. DEVE evidenziare task in scadenza, scaduti e in attesa di accettazione.
5. I task relativi a team o liste eliminati DEVONO essere nascosti automaticamente.

### 7.7 Commenti, allegati, note vocali e cronometro
1. Un utente autorizzato apre un task.
2. PUÒ aggiungere commento testuale, menzioni, allegati, immagini o nota vocale.
3. PUÒ avviare, mettere in pausa e riprendere il cronometro sull’assegnazione.
4. Ogni azione genera aggiornamento del task e notifiche secondo la Sezione 8.
5. I contenuti sono visibili a chi ha accesso al task.

### 7.8 Broadcast dell’owner
1. Owner/admin apre la funzione messaggi del team.
2. Scrive il messaggio e invia.
3. Tutti i membri attivi ricevono notifica in-app e, se configurato, push/email.

## 8. Notifiche e reminder

### 8.1 Canali
- Push mobile.
- In-app (con storico notifiche e azione “segna tutto come letto”).
- Email.

### 8.2 Trigger obbligatori (tipo di notifica)

| Evento | Destinatari | Canali minimi |
|---|---|---|
| Nuovo task assegnato | Assegnatari | Push, In-app |
| Task in attesa di accettazione | Assegnatario | Push, In-app |
| Task accettato | Richiedente | In-app |
| Task rifiutato dall’assegnatario | Richiedente | Push, In-app |
| Task completato | Richiedente | Push, In-app |
| Task in attesa di approvazione | Richiedente | Push, In-app |
| Task approvato | Assegnatari | In-app |
| Task rifiutato dal richiedente | Assegnatari | Push, In-app |
| Nuovo commento | Partecipanti al task | In-app |
| Menzione in commento | Utente menzionato | Push, In-app, Email |
| Nuovo membro nel team | Owner/Admin | In-app |
| Messaggio broadcast | Tutti i membri attivi | In-app, Push/Email (config) |
| Scadenza imminente (reminder) | Assegnatari + Richiedente | Email, Push (config) |
| Scadenza superata | Assegnatari + Richiedente | Push, Email |

### 8.3 Regole sui reminder
- Il richiedente PUÒ configurare più reminder per lo stesso task con offset multipli (es. 3 giorni, 1 giorno, 3 ore prima della scadenza).
- Ogni reminder DEVE essere recapitato al canale configurato.
- I reminder NON DEVONO essere inviati se il task è in stato `APPROVED`, `ARCHIVED` o `CANCELLED`.

### 8.4 Cadenza email
- L’utente PUÒ configurare la frequenza delle notifiche email aggregate.
- Valori ammessi: ogni 10 minuti, ogni 30 minuti, ogni ora, ogni 6 ore, ogni 12 ore, ogni 24 ore, disattivata.
- Le notifiche push NON DEVONO essere aggregate, salvo configurazione esplicita.

### 8.5 Regole di privacy delle notifiche
- Una notifica DEVE essere inviata solo a utenti autorizzati a vedere l’entità.
- Le notifiche di menzione hanno priorità alta.
- Le notifiche NON DEVONO rivelare contenuti di task non accessibili.

## 9. Regole sulla scadenza

### 9.1 Modalità A (SIMPLE)
- La scadenza PUÒ essere modificata da richiedente, owner/admin e, se configurato, assegnatario.
- Non ci sono limiti di anticipo o posticipo oltre i permessi.

### 9.2 Modalità B (WORKFLOW)
- La scadenza con ora è impostata dal richiedente.
- L’assegnatario NON PUÒ modificare la scadenza in nessun caso.
- Solo il richiedente PUÒ posticipare la scadenza.
- Il richiedente NON PUÒ anticipare la scadenza.
- Ogni modifica DEVE essere registrata nello storico del task con timestamp, autore e vecchio/nuovo valore.
- Ogni modifica DEVE generare notifica agli assegnatari.
- Se la scadenza viene posticipata, i reminder non ancora inviati DEVONO essere ricalcolati.

## 10. Punteggi “Thank You” e reputazione (solo Modalità B)

### 10.1 Assegnazione
- Solo dopo `APPROVED`.
- Solo il richiedente o owner/admin.
- Score intero da 1 a 5.
- Commento opzionale.
- Se il task è stato completato dopo `due_at`, i punteggi disponibili sono SOLO 1–2.

### 10.2 Effetti e visualizzazione
- Score 1–2: fiore appassito; impatto negativo sulla reputazione.
- Score 3: fiore neutro.
- Score 4–5: fiore sbocciato; impatto positivo.
- L’assegnatario vede il totale giornaliero dei punti ricevuti, non il dettaglio del singolo punteggio.
- L’admin PUÒ vedere il dettaglio dei punteggi per membro e la distribuzione per colore (blu/azzurro = positivo; giallo/rosso = negativo).
- La reputazione aggregata PUÒ essere visibile nel profilo del membro all’interno del team, secondo configurazione.

## 11. Sincronizzazione Google Calendar

### 11.1 Regole
- La sincronizzazione è opzionale e richiede autorizzazione Google Calendar.
- Ogni task con `due_at` PUÒ generare un evento.
- L’evento DEVE contenere titolo, descrizione, scadenza e riferimento al task.
- Se il task cambia stato, l’evento DEVE aggiornarsi.
- Se il task è completato, l’evento PUÒ essere marcato come completato o rimosso secondo configurazione.
- Se la sincronizzazione fallisce, lo stato DEVE essere `ERROR` e l’utente notificato.
- La configurazione DEVE essere accessibile dalle impostazioni.

## 12. Casi limite e regole di consistenza

1. Un task senza titolo NON DEVE essere creato.
2. Un task senza assegnatari PUÒ esistere come bozza in `CREATED`, ma NON DEVE essere inviato in WORKFLOW.
3. Se un assegnatario viene rimosso dal team, le sue assegnazioni attive DEVONO essere riassegnate o marcate come `REJECTED`.
4. Se un owner viene rimosso, DEVE essere nominato un nuovo owner prima che la rimozione sia effettiva.
5. Se un task ha più assegnatari e uno rifiuta, il comportamento dipende dalla configurazione: il task può restare attivo per gli altri oppure tornare al richiedente.
6. Se un sottocompito obbligatorio non è completato, il task NON PUÒ passare a `COMPLETED_BY_ASSIGNEES`.
7. Se la scadenza è superata, il task DEVE passare a `OVERDUE` solo se non è `APPROVED`, `ARCHIVED` o `CANCELLED`.
8. Un utente NON DEVE vedere task di team a cui non appartiene.
9. Le notifiche NON DEVONO rivelare contenuti di task non accessibili.
10. La cronologia delle modifiche DEVE essere conservata per audit.
11. Un task in stato terminale (`ARCHIVED`, `CANCELLED`) NON PUÒ transire in nessun altro stato.
12. Se `rework_count ≥ 3`, il sistema DOVREBBE generare un avviso di escalation al richiedente e all’owner.
13. Una nota vocale senza audio valido NON DEVE essere salvata.
14. Un reminder con `offset_before_due` negativo o nullo NON DEVE essere accettato.
15. Il trasferimento di un task già `APPROVED` o `ARCHIVED` NON DEVE essere permesso.

## 13. Criteri di accettazione in formato EARS

I seguenti criteri sono scritti nel formato EARS (Easy Approach to Requirements Syntax) per garantire testabilità e verificabilità meccanica. Ogni criterio DEVE corrispondere a uno o più test di accettazione.

**AC-01 (Ubiquitous)**
Il sistema DEVE impedire la creazione di un task con titolo vuoto.

**AC-02 (Event-driven)**
Quando un task viene inviato in Modalità B, il sistema DEVE creare una assegnazione in stato `PENDING_ACCEPTANCE` per ciascun assegnatario e notificare ciascuno.

**AC-03 (State-driven)**
Mentre un task si trova in `PENDING_ACCEPTANCE`, il sistema DEVE consentire all’assegnatario esclusivamente le azioni “accetta” o “rifiuta”.

**AC-04 (Event-driven)**
Quando tutte le assegnazioni attive di un task WORKFLOW passano a `COMPLETED` e tutti i sottocompiti `required` sono completati, il sistema DEVE portare il task a `PENDING_APPROVAL` e notificare il richiedente.

**AC-05 (Unwanted behavior)**
Se un assegnatario tenta di modificare `due_at` in Modalità B, il sistema DEVE rifiutare l’operazione e restituire un errore esplicito.

**AC-06 (Optional feature)**
Dove è attiva la Modalità B, il sistema DEVE consentire al richiedente di posticipare `due_at` ma NON di anticiparla.

**AC-07 (Event-driven)**
Quando il richiedente assegna un Thank You Point, il sistema DEVE registrare il punteggio e aggiornare la reputazione aggregata dell’assegnatario.

**AC-08 (State-driven)**
Mentre un task è in stato `OVERDUE`, il sistema DEVE limitare i Thank You Point assegnabili ai valori 1–2.

**AC-09 (Event-driven)**
Quando un task con `due_at` viene completato, il sistema DEVE aggiornare o rimuovere l’evento Google Calendar associato secondo configurazione.

**AC-10 (Ubiquitous)**
Il sistema DEVE rifiutare qualsiasi transizione di stato non presente nella tabella 6.2 con un’eccezione di dominio.

## 14. Rappresentazione sintetica per LLM (contratto operativo)

`Team To Do` = app collaborativa con entità **Team**, **List**, **Task**, **TaskAssignment**, **Subtask**, **Comment**, **Attachment**, **VoiceNote**, **Reminder**, **StopwatchEntry**, **Template**, **Notification**, **CalendarEvent**, **ThankYouPoint**, **BroadcastMessage**.

Configurazione del team: `SIMPLE` o `WORKFLOW`.

`SIMPLE`: assegnazione diretta; accettazione non obbligatoria; scadenze modificabili secondo permessi; stato individuale multi-assegnatario con riepilogo “X/Y completati”; creazione vocale; badge gerarchici; notifiche push/in-app/email; Google Calendar sync.

`WORKFLOW`: invio in inbox; accettazione obbligatoria; completamento; approvazione; scadenza con ora non modificabile dall’assegnatario; solo posticipo dal richiedente, mai anticipo; reminder multipli; start visibility; checklist obbligatorie; template; cronometro; trasferimento task; feedback Thank You 1–5 con fiori e reputazione; penalizzazione automatica sui punteggi se il task è oltre scadenza.

Macchina a stati: `CREATED → PENDING_ACCEPTANCE → ACCEPTED → IN_PROGRESS → COMPLETED_BY_ASSIGNEES → PENDING_APPROVAL → APPROVED → ARCHIVED`; deviazioni ammesse: `REJECTED`, `REOPENED`, `OVERDUE`, `CANCELLED`. Stati terminali: `ARCHIVED`, `CANCELLED` (nessuna transizione in uscita).

Vista “I Miei Task”: aggregazione cross-team con colore del team, nome del team accanto alla scadenza, filtri, evidenza di scadenze e task in attesa di accettazione.

Notifiche: push, in-app con storico e “segna tutto come letto”, email con cadenza configurabile da 10 minuti a 24 ore o disattivata; reminder multipli per task.

Calendario: sincronizzazione Google Calendar opzionale con aggiornamento automatico degli eventi.

Permessi: owner/admin, richiedente, assegnatario, membro; tabella 5 vincolante.

Casi limite: blocco completamento con sottocompiti obbligatori; gestione rimozione membri; scadenze superate; isolamento accessi; rifiuto di transizioni invalide; escalation dopo 3 rilavorazioni.

Criteri di accettazione: AC-01…AC-10 in formato EARS, vincolanti per i test.