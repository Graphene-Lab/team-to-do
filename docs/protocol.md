# Team To Do protocol

## Transport

| Item | Value |
|---|---|
| Sub-application id | `BitConverter.ToUInt16("tt")` = `0x7474` |
| Message type | `MessageType.SubApplicationCommandWithParameters` |
| Encryption | The channel of `EncryptedMessaging` (per-message key rotation) |
| Routing | `RouterServer`; direct forwarding to the connected recipient |

### Delivery rules (measured)

- The recipient must know the sender: the first packet is preceded by the contact card
  (`SendMyContact.Send`), otherwise the recipient discards the message.
- The router does not deliver spooled packets (`directlyWithoutSpooler: false`) on the production hub: a
  probe was still undelivered after 200 s. The application sends directly.
- A direct packet is sent three times (0 s, 1.2 s, 3.7 s) because a recipient that is between two polls
  can miss it; duplicates are discarded by `ProtocolEnvelope.Id`.
- While offline the outbox keeps the packet for two minutes and flushes it on reconnection.
| Encoding | UTF-8 JSON, one length-prefixed parameter per packet |

## Envelope

Every command carries the same JSON envelope in parameter 0:

```json
{
  "Id": "8f0c…",
  "ReplyTo": null,
  "Version": 1,
  "TeamId": "3b7e…",
  "SenderId": "1234567890",
  "SenderName": "Andrea",
  "SenderPublicKey": "A4f7EZ…",
  "SentUtc": "2026-12-12T09:00:00Z",
  "Payload": "{ … command specific JSON … }"
}
```

`Id` is used to discard duplicates (`TeamToDoState.ProcessedMessages`); `SenderPublicKey` lets the
recipient answer even when the sender is not in the address book yet.

## Commands

| Value | Command | Payload | Meaning |
|---:|---|---|---|
| 0 | `Hello` | `HelloPayload` | Announce identity |
| 1 | `HelloAck` | `HelloPayload` | Answer |
| 10 | `TeamUpsert` | `Team` | Create or update a team |
| 11 | `TeamJoin` | `TeamJoinPayload` | Join through an invite link |
| 12 | `MembershipChanged` | `MembershipChangedPayload` | Membership added or updated |
| 13 | `MembershipRemoved` | `MembershipChangedPayload` | Membership removed |
| 20 | `ListUpsert` | `TaskList` | Create or update a list |
| 21 | `ListArchive` | `TaskList` | Archive a list |
| 22 | `ListReorder` | `ListReorderPayload` | Persist the drag and drop order |
| 30 | `TaskUpsert` | `TaskItem` | Create or update a task (the payload is the whole task, so additive fields such as the optional `contactNames` — reference contacts — travel with it) |
| 31 | `TaskAssign` | `TaskItem` | Assignment |
| 32 | `TaskAccept` | `TaskActionPayload` | Assignee accepted |
| 33 | `TaskReject` | `TaskActionPayload` | Assignee rejected |
| 34 | `TaskStart` | `TaskActionPayload` | Work started |
| 35 | `TaskComplete` | `TaskActionPayload` | Assignee completed |
| 36 | `TaskApprove` | `TaskActionPayload` | Requester approved |
| 37 | `TaskRejectCompletion` | `TaskActionPayload` | Requester rejected the completion |
| 38 | `TaskReopen` | `TaskActionPayload` | Assignee resumed |
| 39 | `TaskCancel` | `TaskActionPayload` | Task cancelled |
| 40 | `TaskArchive` | `TaskActionPayload` | Task archived |
| 41 | `TaskTransfer` | `TaskTransferPayload` | Transfer to another member |
| 42 | `TaskDueDateChanged` | `DueDateChangedPayload` | Postponement |
| 50 | `CommentAdd` | `Comment` | Comment |
| 51 | `AttachmentAdd` | `Attachment` | Attachment (base64 content) |
| 52 | `VoiceNoteAdd` | `VoiceNote` | Voice note |
| 53 | `SubtaskUpsert` | `Subtask` | Checklist item |
| 54 | `StopwatchUpdate` | `StopwatchPayload` | Start, pause, resume |
| 60 | `ReminderSet` | `TaskItem` | Reminders of a task |
| 61 | `NotificationPush` | `NotificationPushPayload` | Notification for the recipient |
| 62 | `NotificationAck` | — | Notifications read |
| 70 | `TemplateUpsert` | `Template` | Template |
| 71 | `BroadcastPost` | `BroadcastMessage` | Broadcast |
| 80 | `ThankYouPost` | `ThankYouPoint` | Thank You point |
| 91 | `ContactCard` | `ContactCardPayload` | The sender's own contact card, sent when a contact is added |
| 100 | `SyncRequest` | `SyncRequestPayload` | Ask for a snapshot |
| 101 | `SyncSnapshot` | `SyncSnapshotPayload` | Snapshot of the shared teams |
| 200 | `Ack` | `AckPayload` | Positive answer |
| 201 | `Error` | `AckPayload` | Domain rule violation |

## Invite link

```
ttd://join/<base64url(JSON)>
```

```json
{
  "V": 1,
  "TeamId": "…",
  "TeamName": "Progetto",
  "Mode": "Workflow",
  "Color": "#2E7D5B",
  "OwnerId": "1234567890",
  "OwnerName": "Andrea",
  "OwnerPublicKey": "A4f7EZ…"
}
```

The link carries the public key of the owner so the invitee can open a contact and send `TeamJoin`
without a previous exchange. `OwnerId`/`OwnerName`/`OwnerPublicKey` come from the owner's membership,
whoever builds the link (owner or admin, on first creation or after a rename): a link built with the
caller's key would address `TeamJoin` to the owner with the wrong key and the join would never arrive.

## Flows

### Join

```
invitee                         owner                          other members
  | JoinTeam(code)                 |                                   |
  |-- TeamJoin(team, me) --------->|                                   |
  |                               | upsert membership (ACTIVE)         |
  |                               |-- MembershipChanged -------------->|
  |<-- SyncSnapshot(team) ---------|                                   |
  |<-- MembershipChanged ----------|                                   |
  |-- ContactCard(my card) ------->|  owner in my address book -> add B |
  |<-- ContactCard(owner card) ----|  B already knows the owner -> stop |
```

The joiner gets the owner into its address book with the same rule as any new contact (`AddContact`
with the owner data carried by the link), so its card reaches the owner and the owner gets the joiner
as a contact too; the exchange stops after one round like any other contact card.

### Direct add (contact already in the address book)

```
owner                                 contact (may be offline)
  | AddMember(team, userId)            |
  |-- TeamUpsert(team) --------------->|
  |-- MembershipChanged(INVITED) ----->|  accepts at once -> ACTIVE
  |-- SyncSnapshot(team) ------------->|
  |<-- Ack(MembershipChanged id) ------|
  | ACTIVE, MembershipChanged to the active members
```

Only the owner can do it: the contact's app accepts a team it does not know only from its owner
(`ApplyTeamUpsert` checks `team.OwnerId == SenderId`). The router does not keep packets for a device
that is off, so the invitation is stored in `TeamToDoState.PendingInvites` and sent again: every 60 s
for the first ten attempts, then every 10 minutes, up to 50 attempts or 12 hours. When the limits are
reached the invitation is withdrawn (`MembershipRemoved`) and the owner gets an `InviteNotDelivered`
notification. An admin who is not the owner sends the invite link instead (`InviteByChat`), and the
recipient accepts it from the chat (`JoinTeam`).

### Contact card exchange

```
adder (A)                                 added (B)
  | AddContact(code/QR), AddAgent or JoinTeam |
  |-- ContactCard(A's card) ------------->|  not in the address book -> add A
  |<-- Ack(card id) ----------------------|  applied (retry can stop)
  |<-- ContactCard(B's card) -------------|  answer with my own card
  | already known -> refresh, stop        |
```

Adding a contact that is not in the address book yet (`AddContact` from a contact code or QR,
`AddAgent` for the paired agent and `JoinTeam` for the owner of an invite link, both going through
`AddContact`) sends the adder's own contact card (`Command.ContactCard`, payload `ContactCardPayload`).
The card is kept in `TeamToDoState.PendingContactCards` and sent again by `Tick` until the recipient's
app acknowledges it (or answers with its card): the router does not keep packets for a device that is
off; same fast/slow schedule and limits as a pending invitation (60 s for ten attempts, then every 10
minutes, up to 50 attempts or 12 hours). The recipient adds the sender when it is not in
its address book yet and answers with its own card; a card from a user already in the address book
only refreshes its name and key and is **never** answered. The exchange between two users therefore
stops after one round (A adds B → B adds A and answers → A already knows B and stops), and adding the
same contact again sends nothing. A card whose `UserId` is not the envelope's `SenderId` is ignored.

### Workflow task

```
requester                        assignee
  | CreateTask (WORKFLOW)          |
  |-- TaskUpsert ----------------->|  PENDING_ACCEPTANCE
  |<-- TaskAccept -----------------|  ACCEPTED
  |<-- TaskStart ------------------|  IN_PROGRESS
  |<-- TaskComplete ---------------|  COMPLETED_BY_ASSIGNEES → PENDING_APPROVAL
  | TaskApprove ------------------>|  APPROVED
  | ThankYouPost ----------------->|  reputation updated
```

### Transfer (申し送り)

```
assignee A                        assignee B
  |-- TaskTransfer(task) --------->|  new assignment PENDING_ACCEPTANCE
  |-- TaskUpsert (requester) ----->|  requester and owner see the new assignment
```

### Restore a device

The new device regenerates the identity from the passphrase, then sends `SyncRequest` to the members of
every team; each member answers with `SyncSnapshot` containing teams, memberships, lists, tasks,
templates and points. `SyncSnapshot` is applied with the same rules as the live commands.

## Errors

A command that violates a domain rule is answered with `Error` and an `AckPayload` carrying the
`DomainError` code; the sender localises it with `Localizer.GetError`.
