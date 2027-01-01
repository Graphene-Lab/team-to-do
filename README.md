# Team To Do

**Team coordination with digital sovereignty.** A **trustless** collaborative task manager: it talks to a
private cloud router, keeps the identity on the device and does not depend on Google, Firebase or any
third-party cloud. The server cannot read anything it carries.

[Graphene Lab](https://graphenelab.it/) · Windows · Android · iOS (MAUI) · English, Italiano, Français,
Español, Deutsch, Русский

[![Latest release](https://img.shields.io/github/v/release/Graphene-Lab/team-to-do?label=latest&color=2E7D5B)](https://github.com/Graphene-Lab/team-to-do/releases/latest)
[![Download Windows x64](https://img.shields.io/badge/Download-Windows%20x64-2E7D5B?logo=windows&logoColor=white)](https://github.com/Graphene-Lab/team-to-do/releases/latest/download/TeamToDo-windows-x64-setup.exe)
[![Download Android APK](https://img.shields.io/badge/Download-Android%20APK-2E7D5B?logo=android&logoColor=white)](https://github.com/Graphene-Lab/team-to-do/releases/latest/download/TeamToDo-android.apk)

## Trustless by design

**Our server sees nothing in cleartext.** It holds no database of teams, tasks or contacts, no account to
look up and no key able to decrypt the packets it forwards: the only copy of your data is on your devices.

**Trustless** is a security property, not a slogan: the system gives its guarantees without requiring you
to trust any operator, vendor or intermediary. Nothing rests on a promise — "we do not look at your
data" — but on cryptography and on code you can read, compile and verify yourself. The alternative, the
one almost every cloud application uses, is *trusted* security: you hand the data to a provider and trust
its staff, its access policies, its patching and its honesty.

It is considered the gold standard of cybersecurity because it removes the single point that always
fails: the trusted party. A provider can be breached, bought, subpoenaed or simply curious, and when it
is, everything it can read is exposed. In a trustless design the server has nothing to leak — it carries
ciphertext it cannot decrypt, and the keys never leave the devices. The security of the system does not
degrade when the server is compromised, and it can be verified instead of believed.

In this application:

- **The identity is yours.** On the first start the app asks for a display name, proposed from the
  operating system account, and then generates a secp256k1 key pair and a twelve-word passphrase. The
  passphrase regenerates the same identity on another device: no account, no directory, no recovery
  service that could hand out access.
- **The router is blind.** Packets travel inside the encrypted channel of `EncryptedMessaging` and are
  routed by `RouterServer`: the encryption key changes for every message and a digital signature binds
  each packet to its sender, so the server can neither read, nor alter, nor forge it. The server keeps no
  teams, no tasks and no contact list; the recipient is an id derived from a public key, not a registered
  account.
- **The data stays on the device.** The state is a local file; a device is restored device to device by
  joining the team again with its invite link (a member answers with a snapshot), never by asking a cloud
  account for it.
- **No third parties.** No Google, no Firebase, no push SDK, no analytics, no crash reporter: the only
  network endpoint is the router you configure (`server.tc0.it` by default). Notifications are in-app
  and, for the closed app, by email through your own SMTP server.
- **Calendar without a provider.** Tasks are exported as `.ics` and imported into any calendar
  (Google Calendar, Outlook, Apple Calendar) without the app talking to them.

**What remains visible.** The router necessarily sees that a device connects, its IP address, when it
connects and the recipient id of each packet: that is transport metadata, not content. If you enable the
email channel, the text of a notification passes through the SMTP server you configured — your own, but
still outside the devices; leave it off and no notification leaves the app.

## Features

- Two team modes: **Simple** (direct assignment) and **Workflow** (inbox, acceptance, approval, rework).
- **Projects** with code, manager, status, period and progress; lists and tasks belong to a project.
- Teams with roles, invite link to share, lists with drag-and-drop order, task templates.
- **Add a known contact to a team**: the owner picks a contact from the address book (searchable
  list) and the team arrives in their app; the member shows "Waiting for confirmation" until the
  contact's device acknowledges, and the invitation is retried (60 s, then every 10 minutes, up to
  12 hours). Other members who can invite send the invite link in the chat, with a "Join the team"
  button under the message.
- **Contacts by QR code**: the profile page shows your contact card as a QR code, and another device adds
  you by scanning it with the camera (Android, iOS, macOS; on Windows the code is pasted). The **Contacts**
  tab is the address book and the way into the one-to-one chat with a contact; the bottom-right tab is the
  QR scanner (contact cards and the PhoneMissionTool pairing code `ttd-pair://host:port/token`, for which
  the app posts its identity to the tool's local pairing listener); notifications are behind the bell in
  the top-left (with the unread badge) and settings behind the gear in the top-right.
- **Chat with the agent**: the agent paired by PhoneMissionTool is a contact and a member of your teams;
  a task assigned to it is mirrored to the AI agent and its progress comes back as comments. The boss can
  chat with the agent about any task (the agent is given the list of open tasks and the last two closed
  ones); another member only about the tasks that concern them.
- Tasks with due date and time, **optional start date** (a multi-day period appears on every day of the
  calendar and in the `.ics` export), start visibility, priority, estimated minutes, multi-assignee state
  ("3 of 5 completed"), mandatory checklist, comments with mentions, attachments, voice notes, stopwatch,
  multiple reminders.
- **Reference contacts** on a task (optional full names): the people the task is about. The agent that
  mirrors the task turns them into phone numbers from its own address book, so a phone call from that
  person reaches the task as context (the ecosystem is described in the PhoneMission repo:
  `docs/ecosystem.md` and `docs/ecosystem-technical.md`; the ecosystem as a basic AI-run MES is in
  `docs/mes.md`).
- **Recurring tasks**: daily, weekly or monthly with an interval and an end date; the next occurrence is
  created when the current one is completed.
- **Internal calendar** with month and week views: my tasks or the whole team, tasks coloured by team, the
  agenda of the selected day, and a tap to open the task. It is a view of the tasks, not a separate store.
- **Reports**: progress, estimated and actual minutes per project; open, completed, overdue, on time and
  late tasks per member.
- **Employee mode** with a PIN: the device only executes the assignments it receives — creating or
  assigning tasks, lists, projects, broadcasts and Thank You points are disabled until the PIN unlocks
  the boss mode.
- Transfer of a task to another member, rework counter and escalation after three reworks.
- **Thank You points** 1–5 with the reputation flower (withered, neutral, blooming), daily total for the
  assignee, detail reserved to the owner/admin.
- Notification history with "mark all as read", configurable email digest (10 minutes to 24 hours).
- Six interface languages, automatically selected from the device with English fallback.

## Architecture

```
TeamToDo.Core        domain, state machine, permissions, protocol, identity, localisation
TeamToDo.App         .NET MAUI (Windows, Android, iOS, Mac Catalyst)
TeamToDo.Scenarios   149 checks with three users
TeamToDo.SelfCheck   32 checks of the specification
```

The protocol uses the sub-application id `tt` inside `EncryptedMessaging`, routed by `RouterServer`.
Every message is an envelope with an id (duplicates are discarded), the sender id and public key, and a
JSON payload.

The user manual explains installation, identity, teams, tasks and every function of the app:
[Italiano](docs/user-guide.it.md) · [English](docs/user-guide.md).

The developer documentation — how the code is layered, which libraries carry the protocol, the identity
and the encryption, the invariants of the service and the recipes for extending it — is in
[docs/architecture.md](docs/architecture.md). The wire format is in [docs/protocol.md](docs/protocol.md)
and the requirement mapping in [docs/implementation-matrix.md](docs/implementation-matrix.md).

The app is the task side of the loop **PhoneMission ↔ PhoneMissionTool ↔ AIOrchestrator ↔ Team To Do**
(a phone call can become a task for an AI agent, the agent works on it and reports back here): the
cross-repo map is in the PhoneMission repository (`docs/ecosystem.md`, `docs/ecosystem-technical.md`);
how the ecosystem works as a basic MES (Manufacturing Execution System) run by the AI is in
`docs/mes.md`; the agent side of this app is in [docs/architecture.md](docs/architecture.md) §13. A
change to the loop updates the documentation in all six repositories in the same change (see
[AGENTS.md](AGENTS.md)).

## Install

Download from [Releases](https://github.com/Graphene-Lab/team-to-do/releases):

- `TeamToDo-windows-x64-setup.exe` — installs Team To Do for the current user and creates the Start Menu
  and desktop shortcuts (recommended).
- `TeamToDo-windows-x64.zip` — portable: unpack and run `TeamToDo.App.exe` (self-contained). To get a
  shortcut, right-click the executable and choose *Send to → Desktop (create shortcut)*.
- `TeamToDo-android.apk` — sideload on Android 7 or later.

On first start enter the router address (default `server.tc0.it`) and, optionally, your display name.
The app generates the passphrase and the keys; write the passphrase down (it can be shown or copied from
Settings → Your identity).

## Build

```powershell
dotnet workload install maui-windows android
dotnet build TeamToDo.Core/TeamToDo.Core.csproj
dotnet run --project TeamToDo.Scenarios/TeamToDo.Scenarios.csproj   # 149 checks
dotnet run --project TeamToDo.SelfCheck/TeamToDo.SelfCheck.csproj   # 32 checks
dotnet build TeamToDo.App/TeamToDo.App.csproj -f net11.0-windows10.0.19041.0
dotnet build TeamToDo.App/TeamToDo.App.csproj -f net11.0-android
```

The release workflow builds the Windows installer (`installer/TeamToDo.iss`, Inno Setup), the Windows zip
and the Android APK on every tag `v*` and attaches them to the GitHub release. The APK is signed with a
development key unless the repository secrets `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEY_ALIAS`,
`ANDROID_KEY_PASS` and `ANDROID_STORE_PASS` are set.

Before pushing a `v*` tag, check on https://www.nuget.org/account/trustedpublishing that the
trusted-publishing policies of `team-to-do` and `EncryptedMessaging` are **Active** (not pending
activation): a policy in its 7-day window expires without a publish, and the tag then fails at
`NuGet/login` ("policy has expired") or at restore (`NU1102`) when `EncryptedMessaging` has no new
package. Play Console: a versionCode can be used once across tracks — to reach Test chiusi - Alpha,
promote the release from Test interni ("Promuovi release") instead of uploading the same AAB again.

## Test hooks

| Variable | Effect |
|---|---|
| `TEAMTODO_DATA_DIR` | Moves the state file and the passphrase file to a directory (two instances on one PC) |
| `TEAMTODO_INSTANCE` | Label appended to the window title |
| `TEAMTODO_INSTANCE_ID` | Namespace of the EncryptedMessaging storage (a fresh value starts from empty contacts) |
| `TEAMTODO_LOG` | Appends a diagnostic log to the given file |

## Screenshots

| Tasks | Team | Inbox |
|---|---|---|
| ![Tasks](docs/screenshots/tasks.png) | ![Team](docs/screenshots/team.png) | ![Inbox](docs/screenshots/inbox.png) |

| Task | Reputation | Profile |
|---|---|---|
| ![Task](docs/screenshots/task.png) | ![Reputation](docs/screenshots/reputation.png) | ![Profile](docs/screenshots/profile.png) |

## Limits

- The production router forwards only to connected recipients: both users must be online. The
  application retries three times and keeps a packet for two minutes while reconnecting. A contact
  added directly from the address book is kept pending and sent again until their app answers (up to
  50 attempts or 12 hours).
- A closed app receives notifications by email; OS push would require APNs on iOS (Apple service) and a
  background service on Android/Windows. No Firebase.
- The Google Calendar integration has been removed: the calendar export is provider-independent.

## License

© Graphene Lab. All rights reserved. The source is published for transparency and review; no license is
granted for redistribution.
