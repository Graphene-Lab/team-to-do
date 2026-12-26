using System.Diagnostics;
using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;
using TeamToDo.Core.Protocol;
using TeamToDo.Core.Services;

namespace TeamToDo.Scenarios;

/// <summary>Clock controlled by the test, so the deadlines and the reminders are deterministic.</summary>
internal sealed class FakeClock
{
    public FakeClock(DateTime now) => Now = now;

    public DateTime Now { get; private set; }

    public DateTime Call() => Now;

    public void Advance(TimeSpan delta) => Now = Now.Add(delta);
}

/// <summary>Three users connected to an in-memory router, with a controlled clock.</summary>
internal sealed class Harness : IDisposable
{
    private readonly Dictionary<string, InMemoryTransport> _network = new();

    private Harness()
    {
        Clock = new FakeClock(new DateTime(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc));
    }

    public FakeClock Clock { get; }

    public List<TeamToDoService> Peers { get; } = new();

    public TeamToDoService A => Peers[0];

    public TeamToDoService B => Peers[1];

    public TeamToDoService C => Peers[2];

    public static Harness Create(int peers = 3)
    {
        var harness = new Harness();
        for (var i = 0; i < peers; i++)
        {
            var id = (i + 1).ToString();
            var transport = new InMemoryTransport(harness._network, id, "PUB-" + id);
            var service = new TeamToDoService(new MemoryStateStore(), new Localizer(), harness.Clock.Call);
            service.Connect(transport, "User" + id);
            harness.Peers.Add(service);
        }

        return harness;
    }

    /// <summary>Adds another device to the same network, with the identity given (e.g. the paired agent).</summary>
    public TeamToDoService AddPeer(string userId, string publicKey, string displayName)
    {
        var transport = new InMemoryTransport(_network, userId, publicKey);
        var service = new TeamToDoService(new MemoryStateStore(), new Localizer(), Clock.Call);
        service.Connect(transport, displayName);
        Peers.Add(service);
        return service;
    }

    public InMemoryTransport Transport(TeamToDoService service) => _network[service.MeId];

    public void Pump()
    {
        foreach (var peer in Peers)
            peer.ProcessPending();
    }

    /// <summary>
    /// Pumps the queues until the condition holds. The wait is wall-clock: 20 s keeps the check
    /// meaningful on a machine under load (measured 2026-12-13: with 5 s, 1 to 3 random cases failed per
    /// run while the CPU was between 80% and 100%), and a real hang still fails.
    /// </summary>
    public void Wait(Func<bool> condition, string description, int timeoutMilliseconds = 20000)
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < timeoutMilliseconds)
        {
            Pump();
            if (condition())
                return;
            Thread.Sleep(10);
        }

        throw new Exception("timeout: " + description);
    }

    /// <summary>Sends a command without going through the service, to test the validation of the receiver.</summary>
    public void SendRaw(TeamToDoService from, string toUserId, Command command, object payload)
    {
        var envelope = new ProtocolEnvelope
        {
            SenderId = from.MeId,
            SenderName = from.State.Me?.DisplayName,
            SenderPublicKey = from.State.Me?.PublicKey
        }.WithPayload(payload);
        SendEnvelope(from, toUserId, command, envelope);
    }

    /// <summary>Sends a prepared envelope, used to test the duplicate detection.</summary>
    public void SendEnvelope(TeamToDoService from, string toUserId, Command command, ProtocolEnvelope envelope)
    {
        _network[from.MeId].Send(new ProtocolRecipient(toUserId, _network[toUserId].PublicKey), command, envelope);
    }

    /// <summary>Adds a device with the given identity, used to simulate a device change.</summary>
    public InMemoryTransport AddTransport(string userId, string publicKey) => new(_network, userId, publicKey);

    public void Dispose()
    {
        foreach (var peer in Peers)
            peer.Dispose();
    }
}
