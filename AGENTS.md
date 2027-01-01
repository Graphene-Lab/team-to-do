# Team To Do — notes for coding agents

> Read this file first. It points at the documents that keep a change from breaking the app or
> the ecosystem it is part of. It is short on purpose: this file is loaded on every turn.

## What this repo is

The Team To Do app (`TeamToDo.App`, .NET MAUI) and its core (`TeamToDo.Core`: domain, state
machine, permissions, protocol, identity, localisation). The app is **privacy-first**: its own
address book holds only what a contact exchange needs; the rich contact data (phones, e-mails,
notes) lives in the agent's address book (PhoneMission/AIOrchestrator).

## Read before you edit (in this order)

| If you touch… | Read first |
|---|---|
| anything | [docs/architecture.md](docs/architecture.md) — layers, invariants, how to change the code safely |
| a protocol command or payload | [docs/protocol.md](docs/protocol.md) and `TeamToDo.Core/Protocol/` |
| a task field or rule | `TeamToDo.Core/Domain/Entities.cs`, `Domain/Rules.cs`, `Domain/TaskStateMachine.cs` |
| the agent side of the app (mirror, chat, reference contacts) | [docs/architecture.md](docs/architecture.md) §13 and the cross-repo map in the sibling PhoneMission repo: `docs/ecosystem.md` (plain words), `docs/ecosystem-technical.md` (technical) and `docs/mes.md` (the ecosystem as a basic AI-run MES) |
| the user-facing behaviour | [docs/user-guide.md](docs/user-guide.md) and [docs/user-guide.it.md](docs/user-guide.it.md) |
| a release | `.github/workflows/release.yml`; a `v*` tag publishes Windows, Android APK/AAB and the NuGet package |

## Non-negotiables

1. **The ecosystem documentation lives in six repositories and changes in all of them
   together**: PhoneMission `docs/ecosystem.md` + `docs/ecosystem-technical.md` (the cross-repo
   map) + `docs/mes.md` (the ecosystem as a basic AI-run MES), AIOrchestrator
   `docs-dev/CONTACTS_TASKS_EMAIL.md`, PhoneMissionTool `README.md`, this
   repo's `docs/architecture.md` + `docs/user-guide.md`/`user-guide.it.md`, OperatorPanelTool
   `README.md` + `CHECKLIST_COMPLIANCE.md`, Operator-Panel `README.md` + `project.md`. A change to
   the loop (a finished call becoming a task, the caller/contact context, the Team To Do mirror or
   chat, the task index, the journal, reference contacts, a production job on a station) updates
   every one of them in the same change.
2. A task field added to an entity is additive with a default (older state files and older peers
   get the default); the whole entity travels in `TaskUpsert`, so no payload change is needed.
3. Every user-visible string goes in `L` and in all six `Strings.*` files (`TeamToDo.SelfCheck`
   fails on a missing key).
4. The user guides are in English (`user-guide.md`) and Italian (`user-guide.it.md`) and are
   updated together.

## Keeping this true

When a change implements or alters an architecture, update `docs/` in the same commit — a rule
that is not written down is a rule the next agent will break.
