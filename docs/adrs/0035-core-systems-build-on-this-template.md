# 0035. BCC's core systems are built on this template, and a system owner approves their changes

- Status: Proposed
- Date: 2026-12-15
- Drafted with AI assistance; a person must review it before it is accepted.
- From the BCC system landscape: rules for core systems (10.12.2026).

## Context

Claude and BCC's own AI agents reach the core systems only through their APIs and the MCP Platform. Agents are made and shut
down at any time; the core systems stay. For that to hold, the core systems must be built alike and changed with care, so a
developer who knows one knows the next, and nobody lets AI run away with a system.

## Decision

- **Every core system is built on bcc-app-reference, for as long as it lives.** A new one starts as a copy of the template;
  `scripts/init-app.ps1` turns the copy into the app.
- **A core system keeps the template's choices.** Where it departs from one, an ADR in the system says so and why.
- **A fix or an improvement in the template does not arrive by itself.** Each core system takes it in.
- **What the core systems try out comes back to the template.** bcc-core and BCC Event Planner run ahead of it, and what works
  is brought here in time, as the modules ([0033](0033-modules-in-domain-projects-with-a-schema-each.md)) and the business
  processes ([0034](0034-business-processes-as-chapters-of-the-event-model.md)) are.
- **Each core system has a system owner:** a developer in BCC Fellestjenester who knows the system, owns its technical solution
  and approves every change to it. The business processes have owners of their own in BCC.
- **An application a department builds follows the same rules:** on this template and by its rules, so a good one can move into
  the core systems, where it gets a system owner. The rules do not bind the AI agents and skills a department makes.

## Consequences

| | |
|---|---|
| Positive | One way to sign in, develop, test, deploy and lay out the code across the core systems. A department's application can become a core system without a rewrite. |
| Negative | The template has to stay a working application that the core systems can follow, and taking a template change into each system is work for its owner. |
| Not decided | The principles for custom AI agents and skills: when one may have a database of its own, which data and access it gets, who owns and runs it, and when an application is good enough for the core systems. |
