# Implementation matrix

Mapping between the functional specification and the code. The last column names the check of
`TeamToDo.SelfCheck` that verifies the requirement, or the manual step when the requirement is visual.

Legend: ✅ implemented · ⚠ implemented with a documented limit · ❌ not implemented

## §3 Operating modes

| Requirement | Code | Status / verification |
|---|---|---|
| Mode A: direct assignment, no acceptance | `TeamToDoService.CreateTask` (`TeamMode.Simple`), `NewAssignment` | ✅ `AC-02`, `§6.2` |
| Mode A: optional approval | `TaskItem.ApprovalRequired`, `CreateTask(approvalRequired:)` | ✅ `AC-04` |
| Mode A: multi assignee state and "3/5" summary | `TaskRules.Summary`, `Widgets.TaskCard` | ✅ `§4.6` |
| Mode A: vocal creation ("assign to all") | `SpeechTaskParser`, `NewTaskPage` + system dictation | ⚠ no embedded speech recogniser |
| Mode A: hierarchical badges | team colour bar, list name, state chip, counters in `Widgets.TaskCard` | ⚠ visual only, no numeric badge per team |
| Mode A: push notifications for tasks, completions, members, comments | `NotificationCenter`, `NotificationKind` | ⚠ in-app and email delivered; OS push not wired |
| Mode A: notification history and "mark all as read" | `NotificationCenter.History`, `MarkAllRead`, `AlertsPage` | ✅ `§8.1` |
| Mode A: calendar export | `CalendarExport` (iCalendar) | ✅ `CAL01` |
| Mode A: IT/EN language switch (plus FR, ES, DE, RU) | `Localizer`, `ProfilePage` | ✅ `Localisation: six complete dictionaries` |
| Mode B: inbox, acceptance, approval | `Inbox()`, `AcceptTask`, `ApproveTask` | ✅ `AC-02`, `AC-04` |
| Mode B: due date with time, not editable by the assignee | `DueDateRules.EnsureCanChange` | ✅ `AC-05` |
| Mode B: requester can only postpone | `DueDateRules.EnsureCanChange` | ✅ `AC-06` |
| Mode B: Thank You 1–5 and flowers | `ThankYouRules`, `ReputationPage` | ✅ `AC-07`, `AC-08` |
| Mode B: multiple reminders | `Reminder`, `ReminderScheduler` | ✅ `§4.11` |
| Mode B: start visibility | `TaskItem.StartVisibilityAt`, `TaskRules.IsVisible` | ✅ `§4.11` (visibility applied in queries) |
| Mode B: mandatory checklist | `Subtask.Required`, `TaskRules.EnsureRequiredSubtasksCompleted` | ✅ `AC-04` |
| Mode B: shared templates | `Template`, `SaveTemplate`, `CreateFromTemplate` | ✅ `§4.13` |
| Mode B: stopwatch | `StartStopwatch`, `PauseStopwatch`, `TaskAssignment.TimeSpentSeconds` | ✅ protocol end-to-end |
| Mode B: transfer (申し送り) | `TransferTask`, `Command.TaskTransfer` | ✅ `§7.5` |

## §4 Entities

| Entity | Code | Status |
|---|---|---|
| `User` | `UserProfile`, `NotificationPreferences` | ✅ |
| `Team` (mode, invite link, colour, policy) | `Team`, `TeamPolicy` | ✅ |
| `Membership` (role, status, public key) | `Membership`, `UpsertMembership` | ✅ |
| `List` (archive, order) | `TaskList`, `ArchiveList`, `ReorderLists` | ✅ |
| `Task` (all fields of §4.5) | `TaskItem` | ✅ |
| `TaskAssignment` (state, approval, time spent) | `TaskAssignment` | ✅ |
| `Subtask` (required, assignee, order) | `Subtask` | ✅ |
| `Comment` (mentions) | `Comment`, `AddComment` | ✅ |
| `Attachment` | `Attachment`, `AddAttachment` | ✅ |
| `VoiceNote` (audio, duration, transcription) | `VoiceNote`, `AddVoiceNote` | ⚠ audio file attached, no in-app recorder |
| `Reminder` (offset, channel, sent) | `Reminder`, `SetReminders` | ✅ |
| `StopwatchEntry` | `TaskAssignment.Stopwatch*`, `StopwatchPayload` | ✅ |
| `Template` (shared, exportable, multiple tasks) | `Template`, `ExportTemplate`, `ImportTemplate` | ✅ |
| `Notification` (type, entity, channel, status) | `Notification`, `NotificationCenter` | ✅ |
| Calendar export (iCalendar) | `CalendarExport` | ✅ |
| `ThankYouPoint` (1–5, comment) | `ThankYouPoint`, `GiveThankYou` | ✅ |
| `BroadcastMessage` | `BroadcastMessage`, `Broadcast` | ✅ |

## §5 Permissions

`PermissionMatrix.Check(TeamAction, ActorContext)` encodes the table row by row; the configurable cells
are the switches of `TeamPolicy` (invite, lists, tasks, due date, transfer, checklist, rejection,
reputation). Verified by `§5 permission matrix`.

## §6 State machine

| Requirement | Code | Status |
|---|---|---|
| Explicit states and validated transitions | `TaskState`, `TaskStateMachine` | ✅ `§6.2`, `AC-10` |
| Every unlisted pair raises a domain exception | `TaskStateMachine.Next` | ✅ `AC-10` |
| Terminal states without outgoing transitions | `TaskStateMachine.IsTerminal`, `AllowedEvents` | ✅ `§6.1` |
| Assignment states and summary | `AssignmentState`, `TaskRules.Summary` | ✅ `§4.6` |

> With several assignees the task becomes `ACCEPTED` at the **first** acceptance (§6.1): the member that
> has accepted can work and complete without waiting for the others, while the approval still requires
> every active assignment completed. This deliberately replaces the "all assignees accept" row of table 6.2.

## §7 Flows

| Flow | Code | Verification |
|---|---|---|
| Create team, invite, join | `CreateTeam`, `GetInviteLink`, `JoinTeam` | `§4.2`, protocol end-to-end |
| Add a known contact directly (owner), invite link in chat (admin) | `AddableContacts`, `AddMember`, `InviteByChat`, `RetryPendingInvites` | `IN01`–`IN05` |
| Invite link always built from the owner's membership (also when an admin renames the team or shares it) | `BuildInviteLink` (`CreateTeam`, `UpdateTeam`, `GetInviteLink`) | `IN06` |
| Create list, reorder, archive | `CreateList`, `ReorderLists`, `ArchiveList` | `AC-02` |
| Create and send task, mode A and B | `CreateTask` | `AC-02`, `AC-03` |
| Transfer | `TransferTask` | `§7.5` |
| My Tasks aggregation and filters | `MyTasks`, `FilterMyTasks`, `TasksPage` | `§4.6` (summary), visual |
| Comments, attachments, voice notes, stopwatch | `AddComment`, `AddAttachment`, `AddVoiceNote`, `StartStopwatch` | `§12.13`, protocol end-to-end |
| Broadcast | `Broadcast`, `Broadcasts` | `§7.8` |

## §8 Notifications

| Requirement | Code | Status |
|---|---|---|
| Channels push, in-app, email | `NotificationChannel`, `NotificationCenter` | ⚠ in-app and email delivered; push delivery not wired |
| Mandatory triggers of §8.2 | `NotificationKind`, calls in `TeamToDoService` | ✅ verified in `AC-02`, `AC-04`, end-to-end |
| Reminders not sent for approved/archived/cancelled | `ReminderScheduler.IsSuppressed` | ✅ `§4.11` |
| Email cadence 10 min … 24 h or off | `EmailCadence`, `FlushEmailAsync` | ✅ `§8.4` |
| Push not aggregated | — | ⚠ no push transport |
| Privacy of the notifications | recipients computed from assignments and memberships | ✅ `§12.8` |

## §9 Due date

| Requirement | Code | Status |
|---|---|---|
| Mode A: changeable by permission | `DueDateRules.EnsureCanChange` | ✅ `AC-06` |
| Mode B: assignee cannot change | `DueDateRules.EnsureCanChange` | ✅ `AC-05` |
| Mode B: requester only postpones | `DueDateRules.EnsureCanChange` | ✅ `AC-06` |
| History with author, old and new value | `TaskRules.AddHistory`, `TaskHistoryEntry` | ✅ `AC-06` |
| Notification to the assignees | `Notify(... L.DueDateChanged ...)` | ✅ |
| Reminders recalculated | `ReminderScheduler.Recalculate` | ✅ `§4.11` |

## §10 Thank You and reputation

| Requirement | Code | Status |
|---|---|---|
| Only after approval | `ThankYouRules.EnsureCanAssign` | ✅ `AC-07` |
| Score 1–5 | `ThankYouRules.EnsureCanAssign` | ✅ `AC-07` |
| Late task: only 1–2 | `ThankYouRules.AvailableScores` | ✅ `AC-08` |
| Flowers withered/neutral/bloomed | `ThankYouRules.Flower`, `ReputationPage` | ✅ `AC-07`, `AC-08` |
| Assignee sees the daily total only | `DailyPointsOf` | ✅ `AC-07` |
| Admin detail and colour bands | `PointsOf`, `ThankYouRules.ColourBand` | ✅ `AC-08` |
| Aggregate reputation visible by configuration | `TeamPolicy.ReputationVisibleToTeam`, `CanSeeScore` | ✅ |

## §11 Calendar

| Requirement | Code | Status |
|---|---|---|
| No dependency on a calendar provider | `CalendarExport` (iCalendar) | ✅ |
| Event for every task with a due date | `CalendarExport.BuildIcs` | ✅ `CAL01` |
| Import into any calendar (Google, Outlook, Apple) | `.ics` file shared from the task page | ✅ |
| No Google/Firebase call, no token | no provider, no SDK, no secret | ✅ |

> The original §11 required a Google Calendar synchronisation (AC-09). Per the owner's rule "the app must
> not depend on Google services", the integration has been replaced by a provider-independent `.ics`
> export; the requirement is intentionally deviated.

## §12 Edge cases

| # | Rule | Code | Verification |
|---:|---|---|---|
| 1 | No task without title | `TaskRules.ValidateNewTask` | `AC-01` |
| 2 | Draft without assignees allowed, not sent in workflow | `CreateTask`, `CanBeSent` | `AC-02` |
| 3 | Member removal reassigns or rejects | `RejectActiveAssignments` | `§12.3` |
| 4 | Owner cannot be removed without a new owner | `RemoveMember`, `SetRole` | `§12.3` |
| 5 | Rejection with several assignees follows the configuration | `TeamPolicy.ReturnToRequesterOnRejection` | `§5` (policy) |
| 6 | Required checklist blocks completion | `TaskRules.EnsureRequiredSubtasksCompleted` | `AC-04` |
| 7 | Overdue only for non terminal, non approved tasks | `TaskRules.ApplyOverdueIfNeeded` | `§4.11` |
| 8 | No access to teams of others | `EnsureActiveMember`, `ApplyTaskUpsert` | `§12.8` |
| 9 | Notifications do not leak content | recipient computation in `Notify` | `§12.8` |
| 10 | Change history kept | `TaskHistoryEntry`, `TaskRules.AddHistory` | end-to-end |
| 11 | Terminal states immutable | `TaskRules.EnsureNotTerminal`, state machine | `§6.1` |
| 12 | Escalation after three reworks | `CheckEscalation`, `Escalations` | `§12.12` |
| 13 | Voice note without audio rejected | `TaskRules.ValidateVoiceNote` | `§12.13` |
| 14 | Reminder offset must be positive | `TaskRules.ValidateReminder` | `§4.11` |
| 15 | Approved or archived task cannot be transferred | `TaskRules.EnsureCanTransfer` | `§12.15` |

## §13 Acceptance criteria

| Criterion | Check |
|---|---|
| AC-01 title required | `AC-01 title required` |
| AC-02 workflow send creates the inbox assignment and notifies | `AC-02 workflow send creates inbox assignment` |
| AC-03 only accept or reject while pending | `AC-03 only accept or reject while pending` |
| AC-04 completion and approval with the required checklist | `AC-04 required checklist and approval` |
| AC-05 assignee cannot change the due date | `AC-05 due date immutable for the assignee` |
| AC-06 only postponement | `AC-06 due date can only be postponed` |
| AC-07 Thank You updates the reputation | `AC-07 Thank You points update reputation` |
| AC-08 late task limited to 1–2 | `AC-08 late task limits the score to 1-2` |
| AC-09 calendar export (replaces the Google sync per the no-Google rule) | `Calendario: export .ics` |
| AC-10 invalid transition rejected | `AC-10 unlisted transitions rejected` |

## Not implemented

| Item | Reason | Workaround |
|---|---|---|
| Delivery of push notifications to APNs/FCM | Requires the notification server and the device tokens of every recipient; the CloudBox `NotificationServer` is Apple-only and bound to the messenger | In-app history and email are delivered; the `Push` channel is recorded |
| In-app audio recording for voice notes | Needs a platform recorder on four targets | Pick an audio file with the system picker and play it |
| Embedded speech recognition | Needs platform permissions and services on four targets | Dictation of the system keyboard feeds `SpeechTaskParser` |
| OAuth consent flow for Google Calendar | Needs an application registration and a client secret | Paste an access token in the settings |
| Maximum duration of a voice note (30 s, "should") | Implemented as `VoiceNoteMaxSeconds`, enforced by the domain | — |
| Automatic discovery of the teams after a recovery on a new device | The team index lives in the local state; the cloud storage of CloudBox is per-user and requires the server QR | Join each team again with its invite link: the owner answers with `SyncSnapshot` and the data is restored |
| Delivery to an offline user | Measured on the production hub: the router does not deliver spooled packets (a probe was still undelivered after 200 s), so the application sends directly and the outbox keeps a packet only while the device is reconnecting (two minutes) | Both users must be online; the sender retries three times; a direct add from contacts is kept and retried until the contact's app answers (up to 50 attempts or 12 hours) |
| Devices whose clocks differ | A task copy carries the `UpdatedUtc` of the device that wrote it and `ApplyTaskUpsert` keeps the newer copy (`task.UpdatedUtc < existing.UpdatedUtc` is dropped), so a device whose clock runs ahead wins over one that runs behind; there is no server time to arbitrate | Keep the device clocks synchronised (automatic time); the collections a copy does not carry (comments, attachments, subtasks, history) are merged anyway (`MergeTaskCollections`) |

## Completeness pass (this round)

| Item | Code |
|---|---|
| Tab icons, logo and splash as vector assets | `Resources/Images/tab_*.svg`, `Resources/Images/logo.svg`, `Resources/AppIcon`, `Resources/Splash`; `AppShell` sets `ShellContent.Icon` |
| Display name editable after the identity is generated | `TeamToDoService.SetDisplayName`, self-update branch of `ApplyMembershipChanged`, Profile page |
| SMTP configuration from the interface | Profile page; password in `SecureStorage` (`AppServices.SetSmtpPasswordAsync`) |
| Maximum duration of a voice note (30 s default, configurable, enforced) | `AppSettings.VoiceNoteMaxSeconds`, `TaskRules.ValidateVoiceNote`, Profile page |
| Start visibility of a task | `NewTaskPage` (switch + date), `CreateTask(startVisibilityAt:)` |
| Team colour chosen at creation | `TeamsPage` palette, `Team.Color` |
| Template export and import | `TeamPage` (export copies the JSON, import reads the clipboard), `ExportTemplate`, `ImportTemplate` |
| Due date editable in simple mode according to the policy | `TaskPage`, `DueDateRules` |
| Calendar export from the task page | `CalendarExport`, `TaskPage` |
| Team settings propagated to the members | `UpdateTeam` sends `TeamUpsert` |
| Tasks visible to every member of the team | `Audience` broadcasts the task commands to all the active members |
| Join accepted only from the joining user | `ApplyTeamJoin` compares the member with the sender |
| Snapshot accepted only for teams where the sender is a member | `ApplySyncSnapshot` |

## Personnel management round (2026-12-13)

Features added on request of the owner, who uses the application to manage personnel and follow the
execution of projects.

| Item | Code |
|---|---|
| Project entity: code, manager, status (planned/active/on hold/completed/cancelled), period, colour | `Domain/Planning.cs` (`Project`, `ProjectStatus`), `TeamToDoState.Projects`, `TeamToDoService.Projects.cs` |
| A list belongs to a project | `TaskList.ProjectId`, `CreateList(projectId:)`, `TeamToDoService.Projects.cs` |
| Project propagated to the team and recovered by a restored device | `Command.ProjectUpsert`, `SyncSnapshotPayload.Projects`, `ApplySyncSnapshot` |
| Start date of a task, optional, due date alone by default | `TaskItem.StartAt`, `TaskRules.ValidatePeriod`, `ChangeDueDate` keeps the period coherent |
| Multi-day event in the calendar | `CalendarData.Covers/FirstDay/LastDay/CountByDay`, `CalendarPage` builds an event for every day of the period |
| Team view in the calendar | `CalendarPage` scope picker, `TeamToDoService.TeamTasks` |
| `.ics` export of the period | `CalendarExport.BuildIcs` (`DTSTART` = start, `DTEND` = due) |
| Reports per project and per member | `Services/Reports.cs`, `ProjectReport`, `PeopleReport`, `ProjectPage`, `ReportsPage` |
| Recurring tasks (daily, weekly, monthly, interval, end date) | `TaskItem.Recurrence*`, `RecurrenceRules.NextDue`, `SpawnRecurrence` on completion, `NewTaskPage` |
| Employee mode with PIN | `UserMode`, `AppSettings.PinSalt/PinHash`, `PinLock` (PBKDF2-SHA256, 100k), `SetMode`/`SetPin`/`ExitEmployeeMode`, `ActorContext.EmployeeMode` |
| Actions forbidden in employee mode | `PermissionMatrix.BlockedInEmployeeMode`: team, invite, remove, broadcast, list, archive list, create task, assign, transfer, due date workflow, reminder, Thank You point, template |
| The employee still executes and reports progress | Accept, start, complete, reopen, comment, attach, voice note and stopwatch remain allowed |
| Mandatory display name, proposed from the operating system account | `Services/DisplayNames.cs` (`Suggest`, `Normalize`), `DomainError.DisplayNameRequired`, first-start `SetupPage`, `AppServices.SuggestedDisplayName`, `ProfilePage` |

Checks: `TeamToDo.Scenarios` grows to 122 (PR01–PR09), `TeamToDo.SelfCheck` stays at 31.

Visual verification on Windows (UI Automation plus screenshots): the mode card with the PIN guard, the
projects card of the team page, the project page with its report, the reports page, and the calendar with
the scope picker and the multi-day dots. Not exercised through the interface in this round: the period and
recurrence fields of the new task page (covered by PR03, PR04, PR06, PR07) and the switch of the calendar
to the team scope (covered by PR05).

## Live test on the production hub (2026-12-12)

Two instances of `TeamToDo.App` were started on Windows with separate data directories and storage
namespaces (`TEAMTODO_DATA_DIR`, `TEAMTODO_INSTANCE_ID`), connected to the production router
(`proxy.tc0.it:5223`, the same service as `server.tc0.it:5223`), and driven
through the user interface with UI Automation; every step was checked with a screenshot.

| Step | Result |
|---|---|
| Identity generated on start, connection to the router | ✅ "Connesso" on both instances |
| A creates the team "Squadra UI" (workflow) | ✅ team page with invite link |
| B joins with the copied invite link | ✅ A shows 2 members; B shows 2 members |
| A creates the list "Backlog" | ✅ propagated to B |
| A creates the task "Preparare il report mensile" assigned to B | ✅ B's inbox shows the task with due date and badges |
| B accepts | ✅ A's task becomes "Accettato"; notification on A |
| B completes | ✅ A shows "In attesa di approvazione"; notifications on A |
| A approves and assigns 5 Thank You points | ✅ task "Approvato"; B's reputation page shows the bloomed flower, "Punti ricevuti oggi: 5" |

Defects found by the visual test and fixed in this round:

1. The page content was rebuilt while a `ContentDialog` was open and WinUI crashed (`0xc000027b`); the
   rebuild is now postponed until the dialog closes (`PageBase.Modal`).
2. The assignee received two notifications for the same task (one pushed by the sender, one raised by
   `ApplyTaskUpsert`); the local raise was removed.
3. The owner received two "new member" notifications; the joiner-side push was removed.
4. The task page title showed "Titolo" instead of the task title, and the assignment line showed raw enum
   names; both fixed.
5. The inbox showed a card inside a card and repeated the "waiting for acceptance" badge; both removed.
6. "Assegna punti" stayed visible after the score was assigned; it is hidden and the domain refuses a
   second score (`AlreadyScored`).
7. The team rules card was titled "Impostazioni"; it is now "Regole del team" in the six languages.
8. A member without a display name produced "Nuovo membro nel team: "; it now falls back to the user id.

## Verification performed

```
dotnet build TeamToDo\TeamToDo.Core\TeamToDo.Core.csproj                        → 0 errors
dotnet build TeamToDo\TeamToDo.App\TeamToDo.App.csproj -f net11.0-windows10.0.19041.0 → 0 errors
dotnet run --project TeamToDo\TeamToDo.SelfCheck\TeamToDo.SelfCheck.csproj      → 31 passed, 0 failed
```

## Direct add round (2026-12-27)

| Item | Code |
|---|---|
| Contacts already in the address book that are not members of the team | `TeamToDoService.AddableContacts(teamId)` |
| Direct add by the owner: invited membership, team + membership + snapshot sent to the contact | `TeamToDoService.AddMember(teamId, userId)` (`TeamToDoService.Invites.cs`), `TeamToDoState.PendingInvites`, `TeamInvite` |
| The contact's app accepts the invitation at once and acknowledges it | `ApplyMembershipChanged` (own membership `INVITED` → `ACTIVE`, `Ack`), `ApplyAck` (owner sets `ACTIVE` on the `Ack` matching the invitation) |
| Retry until acknowledged: 60 s for ten attempts, then 10 min; withdrawn after 50 attempts or 12 h | `RetryPendingInvites` (from `Tick` and `RequestSync`), `WithdrawInvite`, notification `InviteNotDelivered` |
| Admin who is not the owner sends the invite link in chat; the recipient joins from the chat | `InviteByChat(teamId, userId)`, `ChatPage` "Join the team" button |
| Team page: "Add from contacts" (owner) / "Send invite link" (admin), pending members marked "Waiting for confirmation" | `TeamPage`, `AddMemberPage` |
| Snapshot built before the acceptance does not downgrade my own active membership | `ApplySyncSnapshot` guard |
| Removing a member drops a pending invitation | `RemoveMember` |
| Strings in the six languages | `L.AddFromContacts`, `InvitePending`, `NoAddableContacts`, `MemberAdded`, `InviteSent`, `SendInviteLink`, `JoinFromChat`, `InviteNotDelivered` |
| Scenarios | `IN01`–`IN06` in `TeamToDo.Scenarios/Cases.Invites.cs` |
