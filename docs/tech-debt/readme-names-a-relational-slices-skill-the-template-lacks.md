---
title: "The README names a relational slices skill that the template does not have"
status: open
effort: XS
priority: P3
scope: docs
area: hygiene
---

# The README names a relational slices skill that the template does not have

Found by the standards reviewer while the modules and business processes were brought in (ADR 0033, 0034).

The README's **Agent tooling** line lists skills for "Aspire, Wolverine, relational slices, screenshots, PRs, permission tests,
user docs and ClickUp". `.claude/skills/` has no relational slices skill; bcc-ateam has one (`relational-slice`), written for its
ChangeHistory rows. An agent or a developer who looks for it finds nothing.

Fix: drop "relational slices" from the README, or bring a skill for the template's module tables (`Models/<Module>Db.cs`, a schema
per module, storage actions) into `.claude/skills/`, and list it in AGENTS.md's skills table.
