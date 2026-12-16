# 0034. Business processes are chapters of Wolverine's Event Model

- Status: Proposed
- Date: 2026-12-15
- Drafted with AI assistance; a person must review it before it is accepted.
- As in BCC Event Planner and the BCC system landscape (business processes). How to declare one is the `business-processes` skill.

## Context

A business process is what the business does from start to end, such as *Edit a note*. In the BCC system landscape every core
system describes its business processes the same way, so the business can see what a system does, and who owns each process
can approve a change to it. A description written next to the code drifts away from it. Wolverine derives an Event Model from
the endpoints and handlers (slices, and the messages that link them), and Bobcat projects integration tests as specifications of
its slices. BCC Event Planner built its business processes on them first.

## Decision

- **A business process is a chapter of the Event Model**, declared once as a `BusinessProcess` (name and owner) in the module that
  owns it, in `Models/<Module>EventModel.cs`. The owning module is the module of the step that starts it.
- **Every endpoint and handler is a step of a business process**, most the only step. A new endpoint comes with its business
  process in the same change.
- **Only what the code cannot say is written:** the role that takes each step, the trigger, the screen and the rules. Wolverine
  derives the steps and the links between them through messages.
- **Every rule has an example:** an integration test marked `[BobcatSpec]`, in a class marked `[BobcatFeature("<business
  process>")]`, with its steps as `// Given`, `// When` and `// Then` comments in the business's words.
- **The owner is a role in BCC** (Producer, COO) that decides how the business process should go. It gives no access in the app.
  Until the business names one, it is `Not named yet`.
- **The version is the first eight characters of a hash of what the business process says**, without where its code is, so an
  approval can name the version it approved.
- **`EventModelTests` keeps it.** It fails for an endpoint or handler in no business process, a rule without an example, a step no
  code takes, a step in no module and a declaration the code contradicts, and writes `docs/event-model.md` and the examples the
  app shows; it fails until both are committed.
- **`/processes` shows them**, for administrators (`GET /api/admin/business-processes`): each as a diagram by module and its steps
  with the role, rules, examples and code. Who may take a step is decided by its endpoint, never by the business process.

## Consequences

| | |
|---|---|
| Positive | What the page and `docs/event-model.md` show is what runs, and a change to a business process shows as a diff in the pull request. The same words and pages as BCC Event Planner. |
| Negative | Wolverine 7 and EF Core 11, which it needs, and Bobcat in the integration tests. `BusinessProcess`, the catalog and the checks come from the `BccCode.BusinessProcesses` and `.Testing` packages in bcc-platform-sdks, shared with BCC Event Planner (its ADR 0011): a change to them is made there. Bobcat ties a test class to one business process, so the examples of a rule are in a class of their own. Every new endpoint needs a declaration and, for each rule, an example. |
| Not built | The owner's approval of a version, and a check in CI that refuses a change without it. Business processes that span several core systems or outside systems, and whether BCC Privacy's process (a purpose that keeps personal data) is the same as a business process: open questions in the landscape. |

## Alternatives considered

- **A process engine** (Camunda, Temporal). The drawing would be the running process, but it is another platform to host and own,
  and the steps stay code in the core system. The landscape keeps it out until processes need long orchestration across systems.
- **Business processes as prose in `docs/`.** Easy to write, and nothing keeps it true.
