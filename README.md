# Team To Do

**Team coordination with digital sovereignty.** A collaborative task manager that talks to a private
cloud router, keeps the identity on the device and does not depend on Google, Firebase or any
third-party cloud.

[Graphene Lab](https://graphenelab.it/) · Windows · Android · iOS (MAUI) · English, Italiano, Français,
Español, Deutsch, Русский

[![Latest release](https://img.shields.io/github/v/release/Graphene-Lab/team-to-do?label=latest&color=2E7D5B)](https://github.com/Graphene-Lab/team-to-do/releases/latest)
[![Download Windows x64](https://img.shields.io/badge/Download-Windows%20x64-2E7D5B?logo=windows&logoColor=white)](https://github.com/Graphene-Lab/team-to-do/releases/latest/download/TeamToDo-windows-x64.zip)
[![Download Android APK](https://img.shields.io/badge/Download-Android%20APK-2E7D5B?logo=android&logoColor=white)](https://github.com/Graphene-Lab/team-to-do/releases/latest/download/TeamToDo-android.apk)

## Why sovereignty

- **No Google, no Firebase, no external push.** The only network dependency is your router
  (`server.tc0.it` by default, configurable). Notifications are in-app and, for the closed app, by email
  through your own SMTP server.
- **The identity is yours.** On the first start the app asks for a display name, proposed from the
  operating system account, and then generates a secp256k1 key pair and a twelve-word
  passphrase. The passphrase regenerates the same identity on another device; no account, no directory,
  no recovery service.
- **End-to-end encryption.** Messages travel inside the encrypted channel of `EncryptedMessaging` and are
  routed by `RouterServer`; the server sees ciphertext and the recipient id, nothing else.
- **Data stays on the device.** The state is a local JSON file; a device is restored by joining the team
  again with its invite link (the owner answers with a snapshot).
- **Calendar without a provider.** Tasks are exported as `.ics` and imported into any calendar
  (Google Calendar, Outlook, Apple Calendar) without the app talking to them.

## Features

- Two team modes: **Simple** (direct assignment) and **Workflow** (inbox, acceptance, approval, rework).
- **Projects** with code, manager, status, period and progress; lists and tasks belong to a project.
- Teams with roles, invite link (also as QR), lists with drag-and-drop order, task templates.
- Tasks with due date and time, **optional start date** (a multi-day period appears on every day of the
  calendar and in the `.ics` export), start visibility, priority, estimated minutes, multi-assignee state
  ("3 of 5 completed"), mandatory checklist, comments with mentions, attachments, voice notes, stopwatch,
  multiple reminders.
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
TeamToDo.Scenarios   122 checks with three users
TeamToDo.SelfCheck   31 checks of the specification
```

The protocol uses the sub-application id `tt` inside `EncryptedMessaging`, routed by `RouterServer`.
Every message is an envelope with an id (duplicates are discarded), the sender id and public key, and a
JSON payload. See [docs/protocol.md](docs/protocol.md) and
[docs/implementation-matrix.md](docs/implementation-matrix.md).

## Install

Download from [Releases](https://github.com/Graphene-Lab/team-to-do/releases):

- `TeamToDo-windows-x64.zip` — unpack and run `TeamToDo.App.exe` (self-contained).
- `TeamToDo-android.apk` — sideload on Android 7 or later.

On first start enter the router address (default `server.tc0.it`) and, optionally, your display name.
The app generates the passphrase and the keys; write the passphrase down.

## Build

```powershell
dotnet workload install maui-windows android
dotnet build TeamToDo.Core/TeamToDo.Core.csproj
dotnet run --project TeamToDo.Scenarios/TeamToDo.Scenarios.csproj   # 122 checks
dotnet run --project TeamToDo.SelfCheck/TeamToDo.SelfCheck.csproj   # 32 checks
dotnet build TeamToDo.App/TeamToDo.App.csproj -f net11.0-windows10.0.19041.0
dotnet build TeamToDo.App/TeamToDo.App.csproj -f net11.0-android
```

The release workflow builds the Windows zip and the Android APK on every tag `v*` and attaches them to
the GitHub release. The APK is signed with a development key unless the repository secrets
`ANDROID_KEYSTORE_BASE64`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASS` and `ANDROID_STORE_PASS` are set.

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
  application retries three times and keeps a packet for two minutes while reconnecting.
- A closed app receives notifications by email; OS push would require APNs on iOS (Apple service) and a
  background service on Android/Windows. No Firebase.
- The Google Calendar integration has been removed: the calendar export is provider-independent.

## License

© Graphene Lab. All rights reserved. The source is published for transparency and review; no license is
granted for redistribution.
