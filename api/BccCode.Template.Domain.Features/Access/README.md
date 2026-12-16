# Access

Who has signed in, and what the app has stored about what they may do: the identities people signed in with and the roles
granted to them. It is above every other module, so it may read any of them.

## Users

`GET /api/me`: the signed-in person's name and roles, which the frontend uses to show the pages they may open.

## People

The administrators' list of the people who have signed in, and the grant and revoke of the administrator role
(`/api/admin/people`). A revoke ends the person's sessions in the same transaction.

## Stats

The administrators' overview (`/api/admin/stats`): how many notes there are, active and archived, read from the notes module.

## BusinessProcesses

The business processes of every module (`/api/admin/business-processes`), as Wolverine's Event Model has them, with the examples
`EventModelTests` writes to `business-process-examples.json`, for the `/processes` page (the [`business-processes`](../../../.claude/skills/business-processes/SKILL.md) skill).
