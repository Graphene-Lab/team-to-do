# User guide — Team To Do

Team To Do is a collaborative task manager for small teams. Every device keeps its own copy of the data in a local file and exchanges messages with the other members through an encrypted channel. There are no accounts, no application server and no third-party services: the cloud router forwards packets without being able to read them.

[Versione italiana](user-guide.it.md)

## 1. Installing and opening the app

### Windows

The [Releases](https://github.com/Graphene-Lab/team-to-do/releases) page offers two Windows packages:

- `TeamToDo-windows-x64-setup.exe` — the recommended installer. It installs Team To Do for the current user and creates the Start Menu shortcut and, if you want, a desktop shortcut. When installation ends you can open the app from the Start Menu or from the desktop icon, without looking for the exe file.
- `TeamToDo-windows-x64.zip` — the portable version: unpack it into a folder and run `TeamToDo.App.exe`. If you use this version and want a shortcut, right-click `TeamToDo.App.exe`, choose **Send to → Desktop (create shortcut)** and, if you like, pin the shortcut to Start.

### Android

Download `TeamToDo-android.apk` from the Releases page and install it on Android 7 or later. Allow installation from unknown sources if the system asks. The Team To Do icon will appear among your applications.

## 2. First start and identity

On first start enter your display name (the app proposes the operating system account name), the router address (default `server.tc0.it`) and press **Generate new identity**.

The app creates a key pair and a twelve-word passphrase on the device. The passphrase is the only way to regenerate the same identity on another device: there are no accounts and no recovery service. Write it down and keep it secret. You can show or copy it at any time from **Settings → Your identity → Passphrase** or **Copy Passphrase**.

On another device choose **Recover with passphrase** and enter the same twelve words to recover your identity, teams and tasks.

The router address can be changed in **Settings → Your identity → Server**. The router forwards messages only to recipients connected at that moment, so both sides must be online to exchange updates. The app retries delivery and keeps a packet for about two minutes; when a device rejoins a team or reconnects, the other members send it an up-to-date copy of the data.

## 3. Main interface

The five tabs are:

- **My Tasks** — every task assigned to you, from every team. Below "Tasks assigned to you, from every team" you can filter by team and state and search the title or description. The **New task** button creates a task; the calendar icon opens the internal calendar. Each card shows the team colour, the state, the due date, the "X of Y completed" summary and due-soon or overdue badges.
- **Teams** — your teams. From here you create a team or join one with an invite code or link. Tapping a team opens its page with invite link, members, projects, lists, templates, reputation, broadcast and team rules.
- **Inbox** — workflow-mode tasks waiting for your acceptance. For each one you can accept or reject with a reason.
- **Contacts** — the list of your contacts (team members and the paired agent); tap a contact to open the chat with them. Unread messages are shown next to the name.
- **Scan** — the camera reads contact QR codes and the PhoneMissionTool pairing code; on devices without a camera the tab is **Settings**.

In the top bar the **bell** on the left opens the notification history and shows how many notifications are unread; the gear on the right opens **Settings** — identity, router connection, contacts and QR code, language, Boss/Employee mode, notifications and SMTP server, reputation visibility, maximum voice note duration, restore, log out and local data deletion.

## 4. Teams, roles and modes

A team has three roles: **Owner**, **Admin** and **Member**. Owners and admins can invite and remove members, send broadcast messages and change team rules. The owner cannot be removed.

To invite someone, open the team and copy or share the **Invite link**: the other person pastes it in **Teams → Join team**. On joining, they receive a copy of the team data.

If the person is already one of your **contacts** (address book), the owner can add them directly: in the **Members** card tap **Add from contacts**, search the name and tap **Add contact**. The team arrives in their app; until their device confirms, the member is shown as **Waiting for confirmation** and the invitation is sent again (for up to 12 hours). An admin who is not the owner finds **Send invite link** instead: the link reaches the contact in the chat, where they tap **Join the team** under the message.

Each team runs in one of two modes chosen at creation:

- **Simple** — direct assignment: the task goes straight into the assignee's list with no formal acceptance. The due date is optional and approval is not required.
- **Workflow** — the task sent by the requester enters the assignee's inbox, where it must be accepted or rejected. The due date and time are mandatory. The assignee cannot change the due date; the requester can only postpone it. On completion the task goes back to the requester for approval, and Thank You points can be given only after approval.

The **Team rules** (visible to owners and admins on the team page) let you enable or disable:

- invite by requesters;
- list creation by members;
- task creation by members;
- due date changes by assignees in Simple mode;
- task transfer by assignees;
- checklist item creation by assignees;
- immediate return to the requester when a task is rejected;
- reputation visibility for the whole team.

## 5. Lists, projects and templates

**Lists** organise tasks inside a team. Create them from the team page with **New list** and archive them with **Archive list**: an archived list is no longer in the foreground but its tasks are kept.

**Projects** group lists and tasks and have a name, code, manager, status (Planned, Active, On hold, Completed, Cancelled), period and colour. Create them from the team page with **New project**. Opening a project shows progress, completed and overdue tasks, estimated and actual minutes; you can change its status, rename it, create new lists and see the project summary.

**Templates** are reusable task models. From the team page you can save a template with **Save as template**, use it to create tasks in a list with **Use template**, export it to the clipboard with **Export** and import it by pasting with **Import**. Shared templates are visible to every team member.

## 6. Creating a task

The **+** button in **My Tasks**, or the **+** inside a list, opens the **New task** screen. The fields are:

- **Team** and destination **List** (the project is shown when the list belongs to one);
- **Title** (required), **Description** and **Priority** (Low, Medium, High, Urgent);
- **Reference contacts** (optional, names separated by commas): the people the task is about. The agent turns them into phone numbers from its address book, so a call from that person finds the task (see [The agent and the ecosystem](architecture.md#13-the-agent-and-the-ecosystem));
- **Due date** with date and time; in Workflow mode it is mandatory when assigning the task;
- optional **Start date**: the task spans a period and appears on every day of the calendar and in the `.ics` export;
- **Estimated minutes** and **Recurrence** (Daily, Weekly or Monthly, with interval and "Repeat until" date); the recurrence creates the next occurrence when the current one is completed;
- **Visible from**: the task does not appear before that date and time;
- **Assignees**: choose the members or turn on **Assign to all**;
- **Checklist**: add subtasks and mark them as **Required** (shown with a star); an unchecked required subtask blocks completion;
- **Reminders**: add a reminder 1 day or 3 hours before the due date.

Press **Create** to save. In Simple mode the task goes straight into the assignees' list; in Workflow mode it goes into their inbox.

## 7. Task lifecycle

Opening a task from a list shows its full card: state, team, list, project, dates, priority, completion summary, description, assignees, history and every action allowed by your role and the current state.

In **Simple** mode the assignee can start work, complete the task with a completion note and see the updated state. The requester or an admin can cancel the task; after approval (when required) the task can be archived.

In **Workflow** mode the flow is:

1. The requester creates and sends the task: it appears in the assignee's inbox.
2. The assignee **Accepts** or **Rejects** with a reason. On rejection the task returns to the requester (or stays open for the other assignees, according to the team rules).
3. After accepting, the assignee can **Start work** and then **Complete** with a note. Open required subtasks block completion.
4. The requester or an admin **Approves** or **Rejects completion** with a reason. Rejection reopens the task and increments the rework counter; after three reworks an escalation warning appears.
5. After approval the task can be **Archived**. An approved or archived task can no longer be modified or transferred; cancelled and archived tasks are final.

With multiple assignees each one has their own state and the summary shows "X of Y completed". The task moves to approval when all active assignees have completed.

The **Transfer** button hands the task to another team member (when your role and the team rules allow it). The due date is changed from the task card according to the mode rules: in Workflow the assignee cannot touch it and the requester can only postpone it.

## 8. Collaborating on a task

The task card contains:

- **Checklist**: tick subtasks; required ones are marked with a star;
- **Comments**: write a comment and mention a member with `@Name` to send them a dedicated notification;
- **Attachments**: pick a file from the device; the content travels encrypted to the other members;
- **Voice notes**: pick an audio file, enter its duration in seconds and, optionally, a transcription. The maximum duration is set in **Settings** (0 = no limit);
- **Stopwatch**: the assignee starts and pauses the stopwatch to measure actual time, which feeds the reports;
- **Reminders**: requesters and admins can add reminders (1 day or 3 hours before);
- **Add to calendar**: generates an `.ics` file of the task to share with any calendar (Google Calendar, Outlook, Apple Calendar) without the app connecting to an external service.

## 9. Internal calendar

The calendar icon in **My Tasks** opens the internal calendar with a **Month** or **Week** view. At the top you choose whether to see your tasks or a team's tasks. Tasks are coloured with the team colour; a task with a start date spans every day of the period. Below the calendar is the agenda of the selected day: tap a task to open it. Archived and cancelled tasks do not appear.

## 10. Reports and progress

From the team page, **Reports** shows the team summary: for every project the progress percentage, completed and overdue tasks, estimated and actual minutes; for every member open and completed tasks, overdue, on-time and late completions and actual minutes. Tapping a project opens its detailed card.

## 11. Thank You points and reputation

In Workflow mode, after a task is approved, the requester (or an admin) can give the member who completed it a **Thank You** score from 1 to 5 with an optional comment. If the task was completed late only scores 1 and 2 are available. Each task can be scored once per assignee.

Reputation is shown as a flower: **bloomed** for a positive reputation, **neutral** for zero and **withered** for a negative reputation. The recipient sees their aggregate score and the total points received today; the detail of individual points is reserved to owners and admins. Reputation visibility towards the team can be turned off in the settings.

## 12. Notifications and email

Tapping the **bell** on the left of the top bar opens the history of in-app notifications (new tasks, acceptances, rejections, completions, approvals, comments, mentions, new members, broadcast messages, reminders, overdue tasks); the red number on the bell is how many of them are unread. **Mark all as read** clears the counter.

In **Settings** you configure the channels: in-app notifications, push notifications (recorded but not delivered by the operating system) and email notifications. Email requires your own SMTP server (host, port, user, password and sender address) and a delivery cadence from 10 minutes to 24 hours. The SMTP password is stored outside the state file.

## 13. Contacts and QR code

The **Contacts** tab lists your contacts: tapping one opens the chat with that person or with the paired agent. In **Settings** the **My contact** section shows your contact code, also as a QR code, with buttons to copy or share it. Another person can add you as a contact with **Add contact**: on Android, iOS and macOS they can scan the QR code with the camera, on Windows they paste the code. Known contacts are listed there as well. The contact code contains your ID and public key, not the passphrase.

## 14. Employee mode and PIN

In **Settings → Mode** you can set a PIN and switch from **Boss** to **Employee**. In employee mode the device only executes the assignments it receives: you cannot create teams, invite or remove members, send broadcasts, create lists or tasks, assign, transfer, change due dates, create reminders or give Thank You points. To return to Boss mode enter the PIN. If you forget the PIN, the only way out is to delete the local data and recover the identity with the passphrase.

## 15. Backup, restore and changing device

Data lives on the members' devices, not on a server. To move to another device, install the app, choose **Recover with passphrase** and enter your twelve words: the identity is recreated and the team members, when online, send an up-to-date copy of the data. In **Settings** the **Restore (Backup)** button asks the online members again to send the team data.

**Log out** disconnects the identity on this device without deleting the shared data; **Delete** erases all local data on the device (identity, teams, tasks and settings). The data of the other members is not touched.

## 16. Language

The app automatically selects the device language among Italiano, English, Français, Español, Deutsch and Русский, with English as fallback. You can change it at any time from **Settings → Language**.

## 17. Privacy and limits

Messages are encrypted and signed: the router only sees that a device connects, its IP address, the connection time and the recipient id, never the content. There is no Google, Firebase, analytics or crash reporter; the only network endpoint is the configured router. Data is kept in a local file: anyone with access to the device storage can read it. Notifications with the app closed require the configured email channel; there are no operating system push notifications. The router forwards only to connected recipients, so exchange works while both devices are online.

## 18. Common problems

- **I cannot find the icon after installing** — the Windows installer creates the Start Menu shortcut and, if selected, the desktop shortcut. With the portable version create the shortcut as explained in section 1.
- **The shortcut does not open** — move the portable folder only after updating the shortcut, or use the installer.
- **A task does not arrive** — check that both devices are connected and that the contact or invite link is correct; the router does not keep messages for switched-off devices.
- **I lost the passphrase** — without the passphrase the identity cannot be recovered; on a device still connected you can copy it from **Settings → Your identity → Copy Passphrase**.
- **I forgot the employee mode PIN** — delete the local data and recover the identity with the passphrase.
