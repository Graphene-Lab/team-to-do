using TeamToDo.Core.Protocol;
using TeamToDo.Core.Services;

namespace TeamToDo.Scenarios;

/// <summary>Scenarios of the contact card exchange: adding a contact sends my card, the other side adds me and answers once, duplicates never loop, an offline card is retried.</summary>
internal static partial class Cases
{
    /// <summary>Pumps until no peer has anything left to apply, then asserts that nothing new arrives.</summary>
    private static void Quiet(Harness h, string description)
    {
        for (var i = 0; i < 10; i++)
            h.Pump();
        Assert(h.A.ProcessPending() == 0 && h.B.ProcessPending() == 0, description);
    }

    private static IEnumerable<Case> ContactsAll()
    {
        yield return new("CT01", "Contatti", "A aggiunge B dal codice: B riceve il contatto di A e risponde; lo scambio si ferma", () =>
        {
            using var h = Harness.Create(peers: 2);
            h.A.AddContact(new ContactCardPayload { UserId = h.B.MeId, DisplayName = "User2", PublicKey = "PUB-2" });

            h.Wait(() => h.B.Contacts().Any(c => c.UserId == h.A.MeId), "A arriva nei contatti di B");
            h.Wait(() => h.A.Contacts().Any(c => c.UserId == h.B.MeId), "la scheda di B arriva ad A");
            var onB = h.B.Contacts().Single(c => c.UserId == h.A.MeId);
            Assert(onB.DisplayName == "User1" && onB.PublicKey == "PUB-1", "B riceve nome e chiave di A");
            Assert(h.A.Contacts().Count == 1 && h.B.Contacts().Count == 1, "un contatto per parte, nessun duplicato");
            Quiet(h, "nessun messaggio ulteriore: lo scambio si ferma");
            Assert(h.A.State.PendingContactCards.Count == 0 && h.B.State.PendingContactCards.Count == 0,
                "le schede consegnate non restano in attesa");
        });

        yield return new("CT02", "Contatti", "Aggiungere di nuovo lo stesso contatto non rispedisce la scheda", () =>
        {
            using var h = Harness.Create(peers: 2);
            h.A.AddContact(new ContactCardPayload { UserId = h.B.MeId, DisplayName = "User2", PublicKey = "PUB-2" });
            h.Wait(() => h.B.Contacts().Any(c => c.UserId == h.A.MeId), "primo scambio");
            Quiet(h, "primo scambio concluso");

            h.A.AddContact(new ContactCardPayload { UserId = h.B.MeId, DisplayName = "User2", PublicKey = "PUB-2" });
            Assert(h.B.ProcessPending() == 0, "nessuna nuova scheda a B");
            Assert(h.A.Contacts().Count == 1 && h.B.Contacts().Count == 1, "nessun contatto duplicato");
        });

        yield return new("CT03", "Contatti", "Una scheda da uno sconosciuto lo aggiunge e risponde una volta sola", () =>
        {
            using var h = Harness.Create(peers: 2);
            h.SendRaw(h.A, h.B.MeId, Command.ContactCard, new ContactCardPayload { UserId = h.A.MeId, DisplayName = "User1", PublicKey = "PUB-1" });
            h.Wait(() => h.B.Contacts().Any(c => c.UserId == h.A.MeId), "A aggiunto da B");
            h.Wait(() => h.A.Contacts().Any(c => c.UserId == h.B.MeId), "B risponde con la sua scheda");
            Assert(h.B.Contacts().Single(c => c.UserId == h.A.MeId).DisplayName == "User1", "nome dalla scheda");
            Quiet(h, "lo scambio si ferma");

            // The same card again only refreshes the contact: it is acknowledged but never answered
            // with a card (only the ack travels back).
            h.SendRaw(h.A, h.B.MeId, Command.ContactCard, new ContactCardPayload { UserId = h.A.MeId, DisplayName = "Ana Rossi", PublicKey = "PUB-1" });
            h.Pump();
            Assert(h.B.Contacts().Single(c => c.UserId == h.A.MeId).DisplayName == "Ana Rossi", "la scheda ripetuta aggiorna il nome");
            Quiet(h, "la scheda ripetuta non ha risposta");
            Assert(h.A.Contacts().Count == 1 && h.B.Contacts().Count == 1, "nessun duplicato");
        });

        yield return new("CT04", "Contatti", "Una scheda che dichiara un altro utente viene ignorata", () =>
        {
            using var h = Harness.Create();
            h.SendRaw(h.A, h.B.MeId, Command.ContactCard, new ContactCardPayload { UserId = h.C.MeId, DisplayName = "Carla", PublicKey = "PUB-3" });
            h.Pump();
            Assert(h.B.Contacts().All(c => c.UserId != h.C.MeId), "la scheda di C spedita da A non aggiunge C");
            Assert(h.A.ProcessPending() == 0, "nessuna risposta");
        });

        yield return new("CT05", "Contatti", "L'abbinamento dell'agent gli invia la mia scheda e l'agent risponde", () =>
        {
            using var h = Harness.Create();
            var agent = h.AddPeer("9", "PUB-9", "Steward");
            h.A.AddAgent(new ContactCardPayload { UserId = "9", DisplayName = "Steward", PublicKey = "PUB-9" });
            h.Wait(() => agent.Contacts().Any(c => c.UserId == h.A.MeId), "A arriva nei contatti dell'agent");
            h.Wait(() => h.A.Contacts().Any(c => c.UserId == "9" && c.PublicKey == "PUB-9"), "la scheda dell'agent arriva ad A");
            Assert(h.A.Contacts().Count == 1 && agent.Contacts().Count == 1, "un contatto per parte, nessun duplicato");
            for (var i = 0; i < 10; i++) h.Pump();
            Assert(h.A.ProcessPending() == 0 && agent.ProcessPending() == 0, "lo scambio si ferma");
        });

        yield return new("CT06", "Contatti", "Scheda a un contatto offline: resta in attesa e viene rispedita al tentativo successivo", () =>
        {
            using var h = Harness.Create(peers: 2);
            h.Transport(h.B).SetConnected(false);
            h.A.AddContact(new ContactCardPayload { UserId = h.B.MeId, DisplayName = "User2", PublicKey = "PUB-2" });
            h.Pump();
            Assert(h.A.State.PendingContactCards.Count == 1, "la scheda resta in attesa con B offline");
            Assert(h.B.Contacts().All(c => c.UserId != h.A.MeId), "B non ha ricevuto la scheda");
            var attempts = h.A.State.PendingContactCards.Single().Attempts;
            h.A.Tick(h.Clock.Now.AddSeconds(30));
            Assert(h.A.State.PendingContactCards.Single().Attempts == attempts, "nessun nuovo tentativo prima dell'intervallo");

            h.Transport(h.B).SetConnected(true);
            h.Clock.Advance(TimeSpan.FromSeconds(61));
            h.A.Tick(h.Clock.Now);
            Assert(h.A.State.PendingContactCards.Single().Attempts == attempts + 1, "un nuovo tentativo dopo l'intervallo");
            h.Wait(() => h.B.Contacts().Any(c => c.UserId == h.A.MeId), "la scheda arriva a B al nuovo tentativo");
            h.Wait(() => h.A.Contacts().Any(c => c.UserId == h.B.MeId), "B risponde con la sua scheda");
            Quiet(h, "lo scambio si ferma");
            Assert(h.A.State.PendingContactCards.Count == 0, "la scheda confermata esce dall'attesa");
            Assert(h.A.Contacts().Count == 1 && h.B.Contacts().Count == 1, "un contatto per parte");
        });

        yield return new("CT07", "Contatti", "Chi entra in un team dal link ha il proprietario in rubrica e gli invia la sua scheda", () =>
        {
            using var h = Harness.Create(peers: 2);
            var team = h.A.CreateTeam("Casa", Core.Domain.TeamMode.Simple);
            h.B.JoinTeam(h.A.GetInviteLink(team.TeamId));
            h.Wait(() => h.A.Members(team.TeamId).Any(m => m.UserId == h.B.MeId), "B nel team");
            h.Wait(() => h.B.Contacts().Any(c => c.UserId == h.A.MeId && c.PublicKey == "PUB-1"), "il proprietario entra in rubrica da B");
            h.Wait(() => h.A.Contacts().Any(c => c.UserId == h.B.MeId && c.PublicKey == "PUB-2"), "la scheda di B arriva al proprietario");
            Quiet(h, "lo scambio si ferma");
            Assert(h.B.Contacts().Count == 1 && h.A.Contacts().Count == 1, "un contatto per parte, nessun duplicato");
            Assert(h.A.State.PendingContactCards.Count == 0 && h.B.State.PendingContactCards.Count == 0, "nessuna scheda in attesa");
        });
    }
}
