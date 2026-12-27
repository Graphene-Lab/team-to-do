# Team To Do — Informativa sulla privacy / Privacy Policy

Ultimo aggiornamento / Last update: 27 dicembre 2026

**Italiano** · [English](#english)

## Italiano

Team To Do è un'applicazione di gestione di attività per team incentrata sulla cybersicurezza: i dati sono
cifrati end-to-end e l'identità resta sul dispositivo. È sviluppata da **Graphene Lab**
(https://graphenelab.it/index-it.html), dedicata alla sovranità digitale e alla cybersecurity.

### Titolare
Graphene Lab — https://graphenelab.it/index-it.html (contatti dal sito).

### Quali dati tratta l'app
- **Nessun dato raccolto dal fornitore.** Non c'è un account, non c'è un servizio di telemetria, analisi o
  segnalazione di crash. Graphene Lab non riceve né conserva dati dell'utente.
- **Dati sul dispositivo.** L'identità (coppia di chiavi secp256k1 derivata da una passphrase di 12 parole
  scelta dall'utente), i team, le attività, i messaggi e le impostazioni sono salvati in un file locale
  dell'app. La passphrase e le chiavi private non lasciano il dispositivo.
- **Trasmissione cifrata.** I dati condivisi con i membri del team viaggiano come buste cifrate end-to-end
  attraverso il router configurato dall'utente (`server.tc0.it` di default). Il router non può leggere né
  alterare il contenuto: vede soltanto i metadati di trasporto necessari a inoltrarlo (indirizzo IP, orari
  di connessione, identificativo del destinatario della busta).
- **Email facoltativa.** Se l'utente attiva le notifiche via email, il testo della notifica viene inviato
  tramite il server SMTP configurato dall'utente stesso. Lasciandola disattivata nessuna notifica esce
  dall'app.
- **Calendario facoltativo.** L'esportazione in calendario produce un file `.ics` locale: l'app non si
  collega a Google Calendar, Outlook o Apple Calendar.
- **Fotocamera.** Usata solo per scansionare codici QR (contatti, invito, abbinamento) e i fotogrammi non
  vengono salvati né trasmessi.

### Cookie e pubblicità
Nessun cookie, nessuna pubblicità, nessun tracciamento, nessun SDK di terze parti (nessun Google Play
Services, Firebase, analytics o crash reporter).

### Conservazione e cancellazione
I dati restano sul dispositivo finché l'utente non li elimina: la disinstallazione dell'app li rimuove dal
dispositivo. I dati già condivisi con altri membri restano sui loro dispositivi, che li hanno ricevuti
cifrati e possono rimuoverli dalla propria copia.

### Diritti dell'utente
Poiché Graphene Lab non detiene dati dell'utente, l'accesso, la rettifica e la cancellazione si esercitano
direttamente nell'app (modifica dei dati, disinstallazione). Per domande: contatti sul sito
https://graphenelab.it/index-it.html.

### Sicurezza
Crittografia end-to-end (secp256k1, chiave per messaggio, firma digitale), nessuna dipendenza da servizi
cloud di terzi, codice open source su https://github.com/Graphene-Lab/team-to-do.

### Modifiche
Questa informativa può essere aggiornata; la data in cima indica l'ultima revisione.

## English

Team To Do is a team task manager focused on cybersecurity: data is end-to-end encrypted and the identity
stays on the device. It is developed by **Graphene Lab** (https://graphenelab.it/index-it.html), dedicated
to digital sovereignty and cybersecurity.

### Controller
Graphene Lab — https://graphenelab.it/index-it.html (contact details on the website).

### What data the app processes
- **No data collected by the provider.** There is no account, no telemetry, analytics or crash reporting.
  Graphene Lab receives and stores no user data.
- **Data on the device.** The identity (a secp256k1 key pair derived from a 12-word passphrase chosen by
  the user), teams, tasks, messages and settings are kept in a local file of the app. The passphrase and
  private keys never leave the device.
- **Encrypted transmission.** Data shared with team members travels as end-to-end encrypted envelopes
  through the router configured by the user (`server.tc0.it` by default). The router cannot read or alter
  the content: it only sees the transport metadata needed to forward it (IP address, connection times,
  recipient id of the envelope).
- **Optional email.** If the user enables email notifications, the notification text is sent through the
  SMTP server configured by the user. With it off, nothing leaves the app.
- **Optional calendar.** Export produces a local `.ics` file: the app does not connect to Google
  Calendar, Outlook or Apple Calendar.
- **Camera.** Used only to scan QR codes (contacts, invites, pairing); frames are not stored or
  transmitted.

### Cookies and ads
No cookies, no ads, no tracking, no third-party SDKs (no Google Play Services, Firebase, analytics or
crash reporting).

### Retention and deletion
Data stays on the device until the user removes it: uninstalling the app deletes it from the device. Data
already shared with other members remains on their devices, which received it encrypted and can remove it
from their copy.

### User rights
As Graphene Lab holds no user data, access, rectification and deletion are exercised directly in the app
(edit data, uninstall). For questions: contact details on https://graphenelab.it/index-it.html.

### Security
End-to-end encryption (secp256k1, per-message key, digital signature), no dependency on third-party cloud
services, open source at https://github.com/Graphene-Lab/team-to-do.

### Changes
This policy may be updated; the date at the top is the last revision.
