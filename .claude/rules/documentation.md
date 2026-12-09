---
paths:
  - "docs/**"
---

# Documentation in `docs/`

## Layout

| Folder | Holds | File name |
|---|---|---|
| `docs/product/` | Product requirements | `<topic>.md` (e.g. `coinly-prd.md`) |
| `docs/features/YYYY-###-<topic>/` | One folder per backlog feature, holding its whole chain | see below |
| `docs/changes/YYYY-MM-DD-<topic>/` | One folder per piece of work with no feature: a standalone story, a technical change with a spec, an item of a review | `story.md`, `design.md`, `plan.md` |
| `docs/architecture/` | Architecture references and templates | `<topic>.md` |
| `docs/architecture/adr/` | Architecture decision records | `NNNN-<topic>.md` (4-digit sequence) |
| `docs/reviews/` | Code reviews, gap analyses and remediation plans | `<topic>.md` |
| `docs/templates/` | Templates for the documents above | — |

Inside a feature folder, flat (no subfolders):

| File | Holds |
|---|---|
| `feature.md` | The feature: problem, value, scope, candidate stories |
| `<topic>.story.md` → `COI-NN-<topic>.story.md` | A user story. It is created without a code and renamed with its work item code once the user creates it in Flowboard |
| `<topic>.design.md` | A design spec. One spec may cover several stories of the feature |
| `<topic>.plan.md` | The implementation plan of the spec with the same `<topic>` |

- `<topic>` is lowercase kebab-case in English (`savings-goals`), matching the branch name (`feature/savings-goals`). Inside a feature folder it can drop what the folder already says (`goal-progress`, not `savings-goal-progress`).
- **Feature folder number** (`YYYY-###`): the year the feature is created and a 3-digit sequence that restarts every year (`2026-001`, `2026-002`...). The `backlog` skill takes the highest number of that year plus one. Two branches can pick the same number: the one merged later renumbers its folder and fixes the links before merging.
- A story that joins or changes feature moves to that feature's folder.
- When a document moves, update the links in the documents that are still live (headers, indexes, skills). Steps inside plans that were already executed are a historical record: leave them alone.
- Keep `docs/README.md` (the index) in sync when adding, moving or retiring a document. Features and changes get **one row per folder**, never one row per document.
- The root `README.md` (features, roadmap) is the public description of the API. Update it when a feature ships, not from a spec.

## Language

New documents are written in **Spanish**. Identifiers, code, paths, routes, error codes and technical terms with no established translation stay in English (`AssignToSavingsHandler`, `Wallet.NotFound`, `outbox_messages`).

## Header

Every feature, story, spec, plan and ADR starts with this header right after the title, in this order. Use `—` for a field that does not apply yet.

```markdown
**Fecha:** YYYY-MM-DD
**Estado:** Borrador
**Tickets:** COI-12
**Rama:** `feature/savings-goals` · **PR:** #15
**Plan:** `docs/features/.../<topic>.plan.md`      ← in a spec (a plan has **Spec:**, an ADR has **Relacionado:**)
```

A feature and a story have no **Rama:** (they precede any branch) and replace the lines after **Estado:**

| Document | Header after **Estado:** |
|---|---|
| Feature | **Milestone:** (Flowboard milestone name, or `No aplica` for a size-S feature) · **Historias:** (story paths, comma-separated) |
| Story | **Tickets:** (work item code, `COI-NN`) · **Feature:** (feature path, or `—`) · **Spec:** (spec path, or `No aplica (acotado)`) |

Paths in headers are repo-relative, even between documents of the same folder.

`Estado` lifecycle:

| Estado | Meaning |
|---|---|
| `Borrador` | Being written or under review |
| `Aprobado` | Approved by the user; implementation may start |
| `Implementado` | Merged into `staging`. Set it (and fill `**PR:**`) once the user confirms the merge, never in the PR itself |
| `Obsoleto` | Replaced or abandoned; add a line saying why and what replaces it |

For a feature, `Aprobado` means prioritized and ready for stories, and `Implementado` means all its stories are. For a story, `Implementado` means its spec (or bounded change) is merged.

## Content

Start from the templates in `docs/templates/` (`feature.md`, `story.md`, `spec.md`, `plan.md`, `adr.md`). Sections that don't apply are kept with a one-line reason, not deleted, so a reader can tell "not considered" from "not applicable".

The chain is `feature → story → spec → plan`, each one optional depending on size: a bug or a bounded change needs no feature, and a bounded story needs no spec.

- **Feature:** the *what* and *why* of a backlog item (problem, users, value, scope, priority, size, candidate story titles), never the *how*. Created with the `backlog` skill. It maps to a Flowboard `Milestone` only when it has size M/L or a target date.
- **Story:** a lightweight user story ("Como… quiero… para…" and 2–5 Dado/Cuando/Entonces acceptance criteria, observable behavior only). Created with the `story` skill. It maps to a work item of type `Story`; its code goes in **Tickets:** and from there into the spec's **Tickets:**. Plan tasks never become work items, and a bug goes straight to a `Bug` work item with no story.
- **Flowboard records:** Coinly's work is tracked in its Flowboard project. `backlog` and `story` end with a "Registro en Flowboard" section holding the fields to copy by hand; they never call the Flowboard API.
- **Spec:** design and decisions, no step-by-step code. Created with the `spec` skill. When it comes from a story, every acceptance criterion has an answer in the design and a check (test or manual step) in the Tests section.
- **Plan:** the executable steps derived from an approved spec. Written with the `write-plan` skill and executed with `execute-plan`. Every task carries a `**Skill:**` line naming the repo skill that implements it (`domain-entity`, `create-feature`, `unit-testing`, or `—`), and the global constraints say each task follows its skill: the executor may start without context and only loads a skill the plan names.
- **Approving a plan** (`Estado: Aprobado`) authorizes one commit per task while it is executed. It never authorizes push or a PR; those wait for the user.
- **ADR:** one decision that outlives a single feature (a cross-cutting pattern, a library choice), with the alternatives that were rejected.
- A bounded change (approved in chat) does not get a spec or a plan.
