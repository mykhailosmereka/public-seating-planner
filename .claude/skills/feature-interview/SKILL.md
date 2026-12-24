---
name: feature-interview
description: >
  14-phase ideation skill — Socratic interview, autonomous
  competitive research, 3 strategic approaches via parallel sub-agents,
  multi-perspective review (Engineer/Executive/UX), devil's advocate,
  Claude-proposed RICE/Feasibility. Single entry-point for ideation phase.
  Produces idea-brief.md (15 sections, ≤5 pages). Triggers on "raw idea",
  "capture an idea", "interview a feature X", "brief for X", "new feature X",
  "idea brief", "intake feature X", "start new feature", "ideation for {slug}",
  "/feature-interview {slug}". Has a depth regulator (easy / medium / hard; easy =
  3-4 checkpoints for a quick pass). Does not write ADRs — the
  architecture-design skill does, at gate 04-05. Bound to the SDLC ideation phase;
  writes an artifact into docs/features/.
---

# Skill: feature-interview (SDLC ideation phase — single entry-point)

14-phase ideation runner. Single entry-point for the ideation phase: Claude does the research (competitive analysis, strategic approaches, multi-perspective review, devil's advocate, RICE/Feasibility proposals) and the user confirms via AskUserQuestion. Output: a single `docs/features/<slug>/idea-brief.md` with 15 sections (≤5 pages).

## Owner

Idea author (PM / Eng / CTO / anyone). Tech Lead joins at multi-perspective review (phase 6) if asked.

## When to use

- «capture an idea <slug>», «new brief for <feature>», «raw idea for <feature>».
- «interview a feature <slug>», «ideation for <slug>», «brief for <feature>».
- «intake feature <slug>», «start new feature with CONTEXT», «full intake for <slug>».
- `/feature-interview <slug>` as explicit invocation.
- User drops a raw idea in prose and asks «format this per SDLC» / «run ideation for <slug>».
- Glossary-aware: on start the skill reads `CONTEXT.md` if it exists (repo root or `docs/features/<slug>/`), keeps the glossary as session state, and triggers `sdlc:fix-term` inline for new domain terms.
- Skip if `docs/features/<slug>/idea-brief.md` already exists with `status: Confirmed` and is fresh (≤2 weeks) — update it first, don't rewrite.

## Inputs

- `<slug>` — kebab-case, short (`seat-constraints`, `location-handout`). If the user didn't give one — suggest 2-3 options based on the idea.
- (Optional) prior notes / links / ticket the user already has.

## Depth regulator (first checkpoint)

The first AskUserQuestion of every run is the interview depth. It is recorded in the brief's frontmatter (`depth:`).

- **easy** — 3–4 checkpoints, a quick pass: Phase 1 (idea), Phase 2 in one batch (2–3 questions: user/pain · success criterion · scope), Phases 9–11 merged into one final confirm (Claude proposes RICE + recommendation together). Claude runs Phases 4–8 itself without sub-agents: 1–2 quick searches for §6, three approaches of one paragraph each, devil's advocate as its own list of 3–5 risks. All 15 sections are filled, but compactly.
- **medium** (default) — the full 14-phase protocol below, as is.
- **hard** — the full protocol + an extra Socratic batch in Phase 2.

Easy does not relax the honesty of the checkpoints: its 3–4 AskUserQuestions are real, and fabricating answers is just as unacceptable as in medium/hard.

## Mode handling

**This skill is planning-mode-native.** Phases 0-11 run entirely in read-only mode (Read, WebSearch, Agent, AskUserQuestion). Only on the transition 11 → 12 is `ExitPlanMode` called with the synthesized plan, after which Phase 12 copies the template and writes `idea-brief.md` to disk.

**Why:** the AskUserQuestion checkpoints in Phases 1, 2, 9, 10, 11 are not «clarifying questions» but a **mandatory data-input protocol**. The user has to actually go deep into the idea; without that the artifact is a reconstruction from the model's memory, not an interview.

**Auto Mode override:** if an `Auto Mode` system-reminder is active in the session, it does **not** cancel the AskUserQuestion checkpoints in this skill. Auto Mode is about «pause to check whether I should proceed» moments between phases, not data input. Fabricating the raw idea, Socratic answers, RICE/Feasibility/Recommendation confirms = nullifies the whole interview.

## AskUserQuestion style — junior-friendly English (mandatory)

Every `AskUserQuestion` in this skill (Phases 1, 2, 9, 10, 11) is phrased so that **a PM without a technical background or a first-year junior developer** can answer it without a helper next to them.

**Mandatory shape:**

1. **Plain English everywhere** — labels + descriptions. Technical identifiers (RICE, R/I/C/E score, Feasibility ☑/☐) stay as they are — they are names; but option «actions» are spelled out as full phrases («Accept the balanced approach: Static quota with self-serve config», «Adjust E lower», «Mark as TBD», «Confirm + move on to Phase 11»).

   **Never refer to an approach by its bare letter.** «A», «B» and «C» are internal labels and mean nothing to the user. Every mention, in questions and in the brief, gives the kind and the name: «C (balanced) — Static quota with self-serve config». When approaches are compared, say what the kind means in one clause the first time («the balanced option, which keeps the core of the simple one and adds the most valuable part of the ambitious one»).

2. **`question` field — 3-4 sentences** made of three blocks:
   - **CONTEXT** — where this question comes from, which Phase we are in, what has been collected so far (1-line recap)
   - **WHY IT MATTERS** — what breaks if the answer is wrong (e.g. «RICE without understanding Effort = a decision based on wishful thinking; Phase 11 will stand on a crooked foundation»)
   - **WHAT OPINION IS NEEDED** — what to look at before choosing; whether to re-read a prior phase's output

3. **Option `description` — 3-5 sentences** with three elements:
   - **What will technically happen**: which line in the idea-brief changes, which later phases this answer affects
   - **What the option means in plain words** — no jargon:
     - Not «RICE score 80, Approach C» → «the RICE formula (Reach × Impact × Confidence / Effort) gave 80 for the balanced option (Static quota with self-serve config); this means it looks better justified for its cost than the simple option (60 — cheap, but does not solve X) or the ambitious one (45 — strongest result, but costs the most) — but this is Claude's forecast, not facts»
     - Not «Feasibility 3/3 ☑» → «Claude marked all three feasibility blocks (Skills, Time, Tech) as «confirmed» — this means the team has the expertise, the release windows have room, and the tech stack is not a blocker. If any of these is TBD — the Phase 11 Recommendation will carry a warning»
     - Not «strategic vector» → «the main direction we are heading in: e.g., «seating is planned within a single event» — anything that suggests expanding scope beyond this direction (e.g. sharing one plan across several events) will be flagged as scope creep in Phases 8-9»
   - **Hidden trade-off** — if the option has a consequence a junior might not see (e.g. «Mark recommendation as TBD» → «all downstream skills (write-prd, architecture-design) hard-refuse until status is Confirmed — this blocks the whole SDLC pipeline for this feature») — state it directly in the description

**Forbidden:** terse labels («Confirm», «Adjust», «TBD»); one-line descriptions; technical terms without explanation; trade-offs hidden in a follow-up.

**Why:** the PM audience of this skill works in product language, not engineering jargon; the junior audience lacks the full context of the SDLC pipeline.

**Planning mode compatibility:** since all Write operations are concentrated in Phase 12 (post-ExitPlanMode), the skill starts correctly in any permission mode (default / acceptEdits / plan / Auto). If ExitPlanMode is unavailable (i.e. the session was not started in plan mode) — Phase 12 runs right after Phase 11, with no transition.

## Protocol

**14 phases. Phases 0-11 read-only. Phase 11.5 = ExitPlanMode. Phases 12-14 execute writes + self-check + commit propose.**

Numbering: «Phase N» is a step of this protocol; «§N» is always section N of the brief (`templates/idea-brief.md`), e.g. Phase 5 produces the approaches that go into §7.

### 0. Pre-plan setup (read-only)

- **Read** `./templates/idea-brief.md` — load the skeleton into session memory (NO copy yet).
- **Read** `CONTEXT.md` (root and `docs/features/<slug>/` if exists) — load `## Glossary` into session state.
- **Verify** `docs/features/<slug>/idea-brief.md` does not exist with `status: Confirmed` (else: skip, update existing).
- **NO Write / Edit / mkdir.** Setup becomes one of the steps of the plan, executed in Phase 12.

### 0.25. Depth checkpoint (AskUserQuestion — mandatory)

One question: depth (see «Depth regulator»). easy → shortened phase route; medium/hard → full.

### 1. Idea capture (AskUserQuestion — mandatory)

One AskUserQuestion for the raw paragraph: «describe the idea in 1-3 sentences in your own words». Persist verbatim in session memory as the §1 Raw idea draft. Don't edit it — it's the baseline.

### 2. Socratic deep dive (AskUserQuestion — mandatory)

Pick 3-5 questions from 5 categories based on idea-shape:
- **Problem clarity** (what exactly hurts, for whom, how often).
- **Solution validation** (why this particular solution, what was tried before).
- **Success criteria** (what «it worked» means — a concrete metric).
- **Constraints** (timeline, budget, team capacity, dependencies).
- **Strategic fit** (how it fits the roadmap / OKR / business outcome).

Delivery: AskUserQuestion in batches of 2-3 (not all-at-once).

### 3. Glossary capture (deferred fix-term)

On every new domain word in the user's answers — add the term to the session-state list `pending_glossary_terms`. **Do NOT call** `sdlc:fix-term` now — it would write to CONTEXT.md, which is not allowed in planning mode. Skip generic tech terms (HTTP, JSON, queue, cache, database). Terms are applied in Phase 12 (post-ExitPlanMode) before writing idea-brief.md.

### 4. Competitive research (Claude-driven, read-only)

Claude autonomously:
- WebSearch for 2-3 competitors / adjacent solutions.
- Builds a table: **Product · URL · Features · Value (1-5 per feature) · Gap** in session memory.
- Each row with a footnote: date and search query used.
- If it's an internal tool with no market — `N/A — internal tool` with reason.

NO user input in this phase — Claude does the research, the user only reviews afterwards.

### 5. Strategic approaches (3 parallel Agent tool calls, read-only)

Shared prompt template, 3 personas run in parallel as separate sub-agents:
- **Variant-A (simple):** shortest path, MVP-style, minimum moving parts. In plain words: the smallest thing that solves the core problem — cheapest and fastest, but nothing beyond that.
- **Variant-B (ambitious):** differentiation — wow-factor / strategic moat / unique angle. In plain words: the most ambitious version, the one that would make the product stand out from competitors — the biggest payoff, but the highest cost and risk.
- **Variant-C (balanced):** trade-off between A and B. In plain words: the core of the simple option plus the one or two most valuable parts of the ambitious one — the «middle» means middle in cost and in payoff, not a vague compromise. The C sub-agent must name what it takes from B and what it leaves out.

The three kinds are a way to spread the options, not a ranking: none is better by default, and the recommendation (Phase 11) can pick any of them. Whenever an approach is shown to the user, follow the naming rule in «AskUserQuestion style» (kind + name, never a bare letter).

Each sub-agent returns a 1-paragraph approach with:
- **Name** (3-5 word).
- **Thesis** (1 sentence, product language — NO tech terms like PostgreSQL/EF Core/React).
- **For whom** (which segment from §3 Users).
- **Outcome metric** (1 KPI: baseline → target).
- **Key trade-off** (1 line).
- **Effort signal**: S / M / L.

### 6. Multi-perspective review (3 parallel Agent tool calls, read-only)

Three personas run in parallel as sub-agents, each sees all 3 approaches from Phase 5:
- **Engineer** — concerns / risks / blockers. Explicitly told in the prompt: «no library/DB names — abstract concerns only (latency, throughput, complexity, integration surface)».
- **Executive** — business value / opportunity cost / strategic fit.
- **UX-researcher** — user friction / discoverability / onboarding curve.

Each returns 3-5 bullets of concerns / value / risks for **each** of the 3 approaches.

Build the §8 Synthesis matrix (3 personas × 3 approaches) with 6-word justifications per cell (+/0/-) in session memory.

### 7. Trade-offs + edge cases (synthesis, read-only)

Claude synthesizes in session memory (no user input — review/edit only):
- Trade-offs per approach: pros / cons table.
- 5-8 edge cases that any approach must handle, in this product's terms. Typical sources: event size (a 10-guest dinner vs a 500-guest wedding), late changes (an attendee added, removed or moved on the day), relationships between attendees (a Couple or Group split across tables, a seating Rule broken), two people editing the same plan at once, and the Subscription tier's limits.

### 8. Devil's advocate (1 Agent tool call with clean context, read-only)

Spawn 1 sub-agent with clean context (NO upstream session memory), prompt: «find how this can fail. 5-10 attack vectors with production signals (what exactly breaks, how it shows up in monitoring / customer churn / incidents)».

The most critical attack vector → reserved for §10 Risks. The rest — for §9 Edge cases.

### 9. Claude-proposed RICE (AskUserQuestion — mandatory)

Claude computes R/I/C/E from upstream sections:
- **Reach** ← §3 Users (number of users / quarter affected).
- **Impact** ← §2 Problem severity + Executive perspective bullets.
- **Confidence** ← number of TBDs / open questions; many unresolved → 0.5; all facts concrete → 1.0.
- **Effort** ← Effort signal from §7 approaches (S = 1-2 person-weeks, M = 3-5, L = 6-12).

Compute `R × I × C / E`. AskUserQuestion per number (4 separate checkpoints or 1 multiSelect batch) with options: `Confirm N` / `Adjust higher` / `Adjust lower` / `Mark TBD`. The rationale in the idea-brief cites the upstream section.

### 10. Claude-proposed Feasibility (read-only repo scan + AskUserQuestion — mandatory)

Claude scans the project repo (read-only `find`/`ls`/`Glob`/`grep`) for adjacent features which already shipped similar tech / workflow. Where to look:
- `docs/bc-map.md` — which bounded context the idea belongs to, and that context's vocabulary and integration events.
- `docs/features/` — briefs, PRDs and designs of earlier features.
- `src/SeatingPlanner.Modules.{Name}/Features/` — backend feature slices already built in the module (and its `*.Contracts` for what other modules can already ask it).
- `src/frontend/apps/web/src/features/` and `src/frontend/packages/ui` — existing screens and reusable UI components.
- `docs/architecture-map.md` — the module inventory and known tech debt.

Proposes 3 checkboxes:
- **Tech** ☑/☐ — with justification («similar to <existing feature> in <module>»).
- **Skills** ☑/☐ — with justification («team already shipped <X>, same skill applies»).
- **Time** ☑/☐ — with justification («similar feature <X> shipped in <N> weeks»).

AskUserQuestion per checkbox (3 separate or 1 multiSelect batch): `Confirm ☑` / `Flip to ☐ — <reason>` / `TBD`.

### 11. Recommendation synthesis (AskUserQuestion — mandatory)

Claude picks one of the 3 approaches from Phase 5 + writes a 3-5 sentence rationale in session memory.

Rationale MUST explicitly cite:
- RICE score from §11.
- Feasibility state from §12.
- ≥1 multi-perspective synthesis matrix cell from §8.
- ≥1 competitive gap from §6.

AskUserQuestion for user confirm: `Accept recommendation` / `Pick different approach` / `Mark recommendation as TBD`.

### 11.5. ExitPlanMode handoff (planning → execute)

Everything above is session memory only. Now the skill **calls `ExitPlanMode`** with a plan that contains:

1. Create directory `docs/features/<slug>/` (if absent).
2. Copy template `./templates/idea-brief.md` → `docs/features/<slug>/idea-brief.md`.
3. Apply pending glossary terms (Phase 3 list) via `sdlc:fix-term` to `CONTEXT.md`.
4. Fill 15 sections + Related + DoD self-check in the new file from all session memory (Phases 1-11).
5. Update frontmatter: `status: Confirmed`, `value_score.{rice,state,confirmed_at}`, `feasibility_state: confirmed`.
6. Run Phase 13 self-check (regex, length, citations).
7. Propose commit + next owner.

If the ExitPlanMode tool is unavailable (the skill did not start in plan mode) — skip this step and run Phase 12 directly. The plan in session memory stays the same.

### 12. Execute: fill expanded idea-brief

After `ExitPlanMode` (or right away, if plan mode is not active):

- **mkdir** `docs/features/<slug>/` if absent.
- **Copy** template → `docs/features/<slug>/idea-brief.md`.
- **Apply** pending glossary terms (call `sdlc:fix-term` for each, if any).
- **Edit/Write** all sections 1-15 + Related + DoD self-check from session memory. Update frontmatter:
  - `status: Confirmed`
  - `value_score.rice: <N>`, `value_score.state: confirmed`, `value_score.confirmed_at: <today YYYY-MM-DD>`
  - `feasibility_state: confirmed`
  - `updated_at: <today>`

Parked approaches (the 2 non-recommended from Phase 5) — go in §14 with reason + revisit trigger.

### 13. Self-check vs DoD

Run all checks (Read + grep over the file just written):
- **15 sections present.** All of 1-15 + Related + DoD self-check filled.
- **No anti-pattern terms in body.** Regex check (excluding DoD self-check meta-line): `\b(PostgreSQL|Postgres|JSONB|EF Core|Entity Framework|Npgsql|ASP\.NET|Aspire|React|Vite|Tailwind|shadcn)\b` + `p99`, case-sensitive. **Word boundaries matter**: `vite` as a substring of «invite» is a false positive; keep `\b` and case-sensitivity.
- **Length ≤ 5 pages** (~2200 words ±10%). If over — compress §7 Approaches paragraphs and §6 Competitive table.
- **Rationale citations.** §13 Recommendation cites §6 (1 gap) + §8 (1 cell) + §11 (RICE) + §12 (Feasibility).

If any check fails → identify offending section, re-Edit it, then re-check.

### 14. Propose commit + next owner

Suggest commit (do not auto-execute):

```
01: idea-brief for <slug>
```

Next owner: PM + Tech Lead → `sdlc:write-prd <slug>` (its gate: idea-brief.md with `status: Confirmed`).

ADR (`sdlc:architecture-design`) is NOT called at gate 1 — it's a gate 3 concern (after sad.md (architecture-design) §Trade-offs). If the recommendation in §13 looks like a hard-to-reverse technical choice — note that in §15 Open questions, but don't open an ADR thread here.

## Questions for discussion

- What's the slug — kebab-case, short, no date?
- Which user segment suffers most from this problem?
- Why now — what's the trigger (incident / contract / deadline)?
- Which metric do we use to measure that it worked?
- Which of the 3 strategic approaches is closest to how the team usually solves similar problems?
- Do you agree with the Claude-proposed RICE numbers — or do they need adjusting?
- Are all 3 Feasibility checkboxes really closed, or is there an unknown somewhere?

## Definition of Done

- `docs/features/<slug>/idea-brief.md` created and committed.
- All 15 sections filled (no empty H2, `<!-- TBD -->` allowed where honestly missing).
- No anti-pattern tech terms in the body (verified by internal regex check, word-boundaries on).
- Length ≤ 5 pages (~2200 words ±10%).
- Frontmatter `status: Confirmed`, `value_score.state: confirmed`, `feasibility_state: confirmed`, `confirmed_at: <date>`.
- §13 Recommendation rationale cites RICE (§11) + Feasibility (§12) + ≥1 multi-perspective cell (§8) + ≥1 competitive gap (§6).
- **AskUserQuestion checkpoints actually fired** in Phases 1, 2, 9, 10, 11 (verify via the user-message trail). If even one was fabricated → artifact NOT DoD-valid.
- Next-stage owner assigned (PM + Tech Lead → `sdlc:write-prd`).

## Anti-patterns

- **Inventing competitors because «we need to write something».** Better `N/A — internal tool` with reason than fake research. Competitors = «all the same» without links — that's not research, that's laziness. Phase 4 must produce real URLs + features + value ratings.
- **User-input RICE («calculator game»).** Asking the user for Reach/Impact/Confidence/Effort — they have no grounding to answer. Instead, Claude proposes from upstream sections (Users → Reach, Executive perspective → Impact, TBDs → Confidence, Effort signal → Effort). User only confirms or adjusts.
- **Tech terms in idea-brief body** (PostgreSQL, EF Core, Aspire, React, JSONB, table schemas, p99 latency). This is a PRODUCT brief. Tech lives in PRD §6 + sad.md (architecture-design) + ADR (gate 3+). Phase 13 self-check enforces this.
- **Single approach in §7.** Strategic approaches MUST be 3 (simple / ambitious / balanced). One approach = decision already taken, nothing to evaluate.
- **Skip multi-perspective review.** Engineer-only view → blind to business / UX risks. Executive-only view → blind to implementation cost. Need all 3 perspectives in §8 to balance.
- **Devil's advocate from same session context.** Phase 8 MUST spawn a sub-agent with clean context, otherwise it's biased by all the optimism upstream.
- **Skip Feasibility repo scan.** Phase 10 must do `find`/`ls` over feature dirs and cite adjacent shipped features. «Tech: ☑ — we know how» without citation = guess.
- **Recommendation without rationale citing 4 upstream sections.** Phase 11 rationale MUST cite §6 (competitive gap), §8 (multi-perspective cell), §11 (RICE), §12 (Feasibility). Otherwise it's «I feel like A».
- **Propose ADR at end of phase 14.** ADR belongs to gate 3 (after sad.md (architecture-design)). Gate 1 is pure product — no tech locks-in.
- **Brainstorm-style transcript dump.** §14 Parked & rejected is structured (table with status / reason / revisit trigger), not raw chat log.
- **Solution-mode prose in §2 Problem.** «We need a new PostgreSQL table» → wrong section. §2 is the problem only; solutions live in §7 Approaches.
- **Fabricating user answers under Auto Mode.** The `Auto Mode Active` system-reminder says «work without stopping for clarifying questions» — that applies to pause-to-check moments, not to this skill's in-flow AskUserQuestion checkpoints. Phases 1, 2, 9, 10, 11 MUST fire real AskUserQuestions; generating the raw idea / Socratic answers / RICE confirms / Feasibility confirms / recommendation accept without user input = a reconstruction artifact, not an interview. If AskUserQuestion is rejected by a permission denial — stop and tell the user, don't work around it.
- **Writing files inside planning mode.** Phases 0-11 are read-only. If the skill started in plan mode and you try Write/Edit/mkdir before ExitPlanMode (Phase 11.5) — permission deny. Keep the whole artifact in session memory until Phase 12.

## Template

→ [./templates/idea-brief.md](./templates/idea-brief.md)

## Example invocation

> **User:** «interview a feature: three organisers asked this month for something they can hand to the location staff on the day — who sits at which table»
>
> **Skill behavior (planning-mode-friendly flow):**
>
> **— Plan mode (read-only) —**
> 1. **Phase 0** — suggests slug `location-handout`. User confirms. **Read** template and root `CONTEXT.md`. NO copy yet.
> 2. **Phase 1** — AskUserQuestion: «describe the idea in 1-3 sentences». Captures the raw paragraph verbatim in session memory as the §1 draft.
> 3. **Phase 2** — Socratic batch 1 (AskUserQuestion): «who uses the handout — ushers, caterers, the organiser?» «how big are the events where this hurts?» Batch 2 (AskUserQuestion): «what do organisers do today — screenshots, spreadsheets?» «what does 'it worked' mean — which metric?»
> 4. **Phase 3** — the term «location handout» shows up in the answers → added to `pending_glossary_terms` (fix-term is called in Phase 12, because it writes CONTEXT.md).
> 5. **Phase 4** — Claude runs WebSearch for seating-chart tools with printouts or staff views (e.g. AllSeated, Social Tables, Planning Pod). Builds the §6 table in session memory.
> 6. **Phase 5** — 3 parallel sub-agents (single message):
>    - A (simple): «Printable table list» — one page per table with attendee names, S effort.
>    - B (ambitious): «Live location view for staff» — a share link staff open on their phones that follows last-minute changes, L effort.
>    - C (balanced): «Printable floor plan with guest index» — the table layout plus an alphabetical attendee → table index, M effort. Takes from B: finding a guest fast; leaves out: live updates.
> 7. **Phase 6** — 3 sub-agents (Engineer / Executive / UX) review all 3 in parallel. Engineer abstract (no PostgreSQL/EF Core). Synthesis matrix in session memory.
> 8. **Phase 7** — Claude synthesizes trade-offs + 6 edge cases in session memory (500-attendee event, a guest moved after printing, a Couple split across tables, …).
> 9. **Phase 8** — sub-agent with clean context: «how does this fail?» Returns 7 attack vectors. Top → reserved for §10 Risks («the printout is outdated by the time guests arrive, staff seat people wrongly»).
> 10. **Phase 9** — Claude proposes RICE: R=300, I=1, C=0.8, E=3 → 80. AskUserQuestion per number; user adjusts Effort to 4 → Score = 60.
> 11. **Phase 10** — Claude scans repo (read-only): finds `src/SeatingPlanner.Modules.SeatingPlans` (Seating plan, Table, Assignment) and «Share link» in the Seating Plans vocabulary in `docs/bc-map.md`. Proposes 3 ☑. AskUserQuestion per checkbox; user confirms all 3.
> 12. **Phase 11** — Claude picks **C (balanced) — Printable floor plan with guest index**. Rationale cites: RICE=60, Feasibility 3/3 ☑, the UX bullet on finding a guest fast, a §6 gap. AskUserQuestion: user accepts.
>
> **— ExitPlanMode handoff —**
> 13. **Phase 11.5** — `ExitPlanMode` with plan: «create dir, copy template, apply fix-term location handout, fill 15 sections, run self-check, propose commit».
>
> **— Execute (post-plan) —**
> 14. **Phase 12** — `mkdir docs/features/location-handout/`, copy template, `sdlc:fix-term location handout`, Write idea-brief.md with all sections. Frontmatter `status: Confirmed`, `confirmed_at: 2026-12-12`.
> 15. **Phase 13** — self-check: 15 sections ✓, no PostgreSQL/EF Core in body ✓, 4.2 pages ✓, citations ✓.
> 16. **Phase 14** — Commit message proposed: `01: idea-brief for location-handout` (user executes). Next: PM + Tech Lead → `sdlc:write-prd location-handout`.
