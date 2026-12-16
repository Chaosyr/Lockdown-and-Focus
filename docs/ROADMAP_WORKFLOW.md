# Roadmap continuation rules

The original 100-proposal handoff, the owner's explicit revisions, this document and the full AGENTS.md govern each pass. Read them directly every time. The backlog is Lockdown_and_Focus_Feature_Backlog.md in saved files, SHA-256 8e9f0b8da4ebcbdf38c9c7e8051c60b437b2a50d84231d2a2ec73e58a523737a. A changed baseline needs explicit reconciliation. A conversation summary cannot supersede a requirement. Never weaken a criterion, tax, test or policy to count more completions.

## Exclusive implementation

All manual and scheduled continuations must consult the same saved Lockdown-Roadmap-State.json before source edits. Verify the authoritative source ZIP, SHA-256 and parent commit against that record. Never use an older remote branch or another archive as a fallback. Check for unfinished work, unmerged paths, conflict markers, merge or rebase state, or an overlapping run. A busy run means skip. An interrupted or ambiguous pass needs reconciliation. Never assume expiration.

Claim a ready record with a unique owner token and running status using an optimistic version-checked replacement. The expected version is the record's current version. Increment its embedded version for the replacement. Check the server version and reread ownership before editing. If concurrency protection is unavailable or the update conflicts, do no work. Only the token owner may release it, with a fresh version check. Require the same token and base before commit and final handoff. Keep running until integration, acceptance ledger, source checks, one cluster commit, verified archive and breakdown are durable. Never skip an unfinished pass. If delivery is interrupted leave the lock in place for explicit reconciliation.

## Incremental handoff

Select one coherent cluster from the open roadmap, using dependencies and overlap. Make one local commit for that cluster with its tests, docs and every applicable tax. Stage named paths only. Do not combine unrelated roadmap clusters or collect an entire roadmap in one commit. Carry every preceding commit forward using the saved Git bundle. Supply the complete source ZIP, incremental patch and updated bundle. Verify commit ancestry, archive contents, checksums and a clean working tree before advancing the record. Include a per-feature breakdown with user actions, affected files, limitations, before and after counts, and code-drawn visuals or actual screenshots.

Use source-only inspection, deterministic independent calculations, syntax/data checks and archive verification. No restore, compilation, test execution, packaging builds, Windows automation, CI runs, remote pushes, PRs or merges under this mandate. Preserve owner-run Windows, build and regression instructions. Record pending evidence. Never treat a source check as runtime evidence.

On unresolved merge conflicts, significant regressions, uncertain ancestry, missing safeguards or corruption, stop and pause the recurrence. Preserve the last good artifact, record the reason and identify recovery work. Examples include data loss, weakened recovery, task isolation failures, known build failures and lost functionality. Never automatically discard changes or hide failures.

## Acceptance gate

ROADMAP_ACCEPTANCE.json is the live ledger. For each ID compare both the full feature description and acceptance boundary to the original. Split compound obligations into individually evidenced checks before acceptance. Include applicable cross-cutting requirements from the handoff and AGENTS.md, including persistence, compatibility, accessibility, user consent and recovery. Preserve the original text when adding checks. Evidence must identify the relevant revision, procedure, observation, scope and result. Runtime-dependent behavior requires actual Windows or owner evidence tied to the revision. Reopen affected checks after later changes.

Use distinct statuses unassessed, partial, awaiting-windows, blocked, deferred, and complete. Keep an explicit reason and outstanding actions for every incomplete item. A complete item requires all applicable criteria passed with traceable evidence, no pending work, no unresolved defects and any non-applicability explicitly justified. A deferred or blocked proposal stays incomplete. Never treat source presence, test code, duplicate coverage, an ID count or a pending validation as acceptance.

Stop automatically only as completed when 001 through 100 are unique, exhaustive, independently reconciled against the original, and each satisfies that gate. Record completed and disable the recurring task. If no implementable work remains but evidence, decisions or fixes are pending, record paused-awaiting-evidence or blocked, disable the recurring task and report the outstanding list. If disabling is unavailable, the terminal record still forbids further implementation. No repeated no-op commits.
