# `AskUserQuestion` examples — explanatory pattern for create-prd

How step 7 (Socratic batch loop) and step 8 (critic resolution) phrase questions and options. The contract from [socratic-loop.md](./socratic-loop.md) and [critic.md](./critic.md) is normative; this file shows the **shape** of the dialogue so options *describe what the skill will do*, not just *what they're labelled*.

Notation used below: §N = PRD section N, ¶N = its Nth paragraph; US / AC / NFR / KPI = user story / acceptance criterion / non-functional requirement / success metric; an Open Question goes to §8 with an owner and a due date; [F1 · …] is a critic finding with its class name (legend in [`../../_shared/critic.md`](../../_shared/critic.md)).

## Shape

- **Question**: inline the full item content verbatim (US text, AC Given/When/Then, NFR row, KPI line, critic finding) + context and what to decide — 3-4 sentences (see «Junior-friendly explanations» below).
- **Each option**:
  - `label` — 1-5 words, action-form: «Approve as-is», «Reword», «Drop», «Save as Open Question», «Add another AC», «Override».
  - `description` — 3-5 plain sentences: the mechanical next step, what it means, and any hidden trade-off (no PRD philosophy, no design rationale).

The descriptions in the examples below are shortened to show the mechanics; at run time write each one in full, 3-5 sentences.

All four item-types (US / AC / NFR / KPI) share the same 4-state machine. AC has one extra optional 5th option (`Add another AC`). `Cancel` and `Reject` are synonyms for `Drop`.

## User-story validation (step 7)

```
Question:
  US-03 (As an owner, I want to share a seating plan, so that attendees can find their seat).
  Is this story right as written, needs a tweak, should be deferred, or dropped?

Options:
  - label: "Approve as-is"
    description: "Skill keeps US-03 verbatim and moves to the next item."
  - label: "Reword"
    description: "You type the new wording in one go; skill regenerates US-03 with your wording and asks once more (last call — second answer is final)."
  - label: "Save as Open Question"
    description: "Skill removes US-03 from §4 and adds «- [ ] US-03 (text) — is it valid? — owner: <you-type>, due: <you-type>» to §8. Skill asks owner+due next. Without both, the resolution downgrades to Drop with a warning."
  - label: "Drop"
    description: "Skill deletes US-03, renumbers later stories (US-04 → US-03), and AC tagged with US-03 are reassigned or dropped — skill will ask which."
```

After `Save as Open Question`, the follow-up `AskUserQuestion`:

```
Question:
  US-03 is migrating to §8 Open Questions. Provide owner and due (YYYY-MM-DD or stage trigger like "before /sdlc:architecture-design"). Both are mandatory — without them the migration downgrades to Drop.

Options:
  - label: "Provide owner + due"
    description: "You type «owner: <name/role>, due: <date or stage>» in one line; skill applies it to the §8 entry."
  - label: "Cancel — Drop instead"
    description: "Skill abandons the OQ migration and applies Drop to US-03 (deletes + renumbers)."
```

## Acceptance-criterion validation (step 7)

The skill first renders the full proposed AC list (step 7a: show the whole list), then issues one question per AC (step 7b: one question per item):

```
Question:
  AC-04 (US-03, domain invariant) — Given an owner has a seating plan with no
  tables, When the owner attempts to share the seating plan, Then the system
  blocks the sharing and tells the owner that the plan needs at least one
  table first.
  Is this criterion right as written, needs a tweak, should be deferred, or
  dropped? You can also request one more AC for this US.

Options:
  - label: "Approve as-is"
    description: "Skill keeps AC-04 verbatim in §5 and moves to the next AC."
  - label: "Reword Given/When/Then"
    description: "You type the new Given/When/Then in one go; skill regenerates AC-04 with your wording and asks once more (last call)."
  - label: "Save as Open Question"
    description: "Skill removes AC-04 from §5 and adds «- [ ] AC-04 (text) — is this AC valid? — owner: <you-type>, due: <you-type>» to §8. Skill asks owner+due next. If coverage gate breaks (this was the only domain-invariant AC), skill regenerates a replacement of the same type."
  - label: "Drop"
    description: "Skill deletes AC-04 and renumbers later AC. If AC-04 was the only domain-invariant for US-03, skill regenerates a replacement of the same coverage type and asks about it as an extra item."
  - label: "Add another AC"
    description: "Skill generates one more AC for US-03 in a coverage type not yet present on this US (e.g. cross-context if happy + error + invariant are already covered), then asks about the new AC."
```

## NFR-row validation (step 7)

```
Question:
  NFR row — Latency p95 for sharing a seating plan: target ≤ 250 ms, measured via
  the `seating_plans.share` endpoint metric.
  Is this row right as written, needs a tweak, should be deferred, or dropped?

Options:
  - label: "Approve as-is"
    description: "Skill keeps the row verbatim and moves to the next NFR row."
  - label: "Edit target"
    description: "You type the new numeric target (e.g. ≤ 400 ms); skill updates the row and asks once more (last call)."
  - label: "Save as Open Question"
    description: "Skill removes the row from §6 and adds «- [ ] NFR row «<aspect>» — is this target valid? — owner: <you-type>, due: <you-type>» to §8. Skill asks owner+due next. Without both, the resolution downgrades to Drop."
  - label: "Drop"
    description: "Skill deletes the row from §6. No replacement (NFR is recommended-list, not coverage-gated)."
```

## KPI validation (step 7)

```
Question:
  KPI — Adoption rate of seating-plan sharing: baseline 0, target ≥ 25% of active
  owners within 30 days.
  Is this KPI right as written, needs a tweak, should be deferred, or dropped?

Options:
  - label: "Approve as-is"
    description: "Skill keeps the KPI verbatim and moves to the next KPI."
  - label: "Edit baseline/target"
    description: "You type new baseline / target / timeframe; skill regenerates the KPI line and asks once more (last call)."
  - label: "Save as Open Question"
    description: "Skill removes the KPI from §7 and adds «- [ ] KPI «<name>» — is this KPI valid? — owner: <you-type>, due: <you-type>» to §8. Skill asks owner+due next. Without both, the resolution downgrades to Drop."
  - label: "Drop"
    description: "Skill deletes the KPI from §7. No replacement (KPIs are recommended-list with a ≥3 floor; if drop takes count under 3, skill regenerates one extra KPI from a remaining RICE driver)."
```

## Critic-finding resolution (step 8)

```
Question:
  [F1 · recommendation drift] Approach B drift after US-06 reject — §1 Context ¶3 still cites
  «Approach B: AI seating suggestions with manual fine-tuning», but US-06
  (ask for an AI suggestion) was dropped during Socratic.
  idea-brief §13 names Approach B as the Recommendation.
  Suggested: amend §1 ¶3 to drop the AI-suggestion claim, OR add US-06 back.
  How do you want to resolve it?

Options:
  - label: "Accept revert"
    description: "Skill applies the critic's suggested amendment verbatim — §1 ¶3 rewritten to drop the AI suggestions. US-06 stays dropped."
  - label: "Accept amendment (different wording)"
    description: "You type the alternative wording for §1 ¶3; skill applies your wording, US-06 stays dropped."
  - label: "Override"
    description: "Skill keeps §1 ¶3 unchanged and emits a bullet in §1 ¶4: «Approach B drift after US-06 drop — overridden by author, rationale: <your reason>», so downstream skills see the deliberate choice. You provide the rationale next."
```

```
Question:
  [F6 · implementation leak] AC-02 contains forbidden tokens — line: «When owner calls POST
  /seating-plans/{id}/share, Then API returns 409 with code seating_plan.no_tables».
  Hits: `POST`, `/seating-plans/{id}/share`, `409`, `seating_plan.no_tables`.
  Suggested: rewrite into business form (actor-observable outcome) — the
  HTTP/error/schema detail moves to the API-contract stage (`/sdlc:api-forge`).
  How do you want to resolve it?

Options:
  - label: "Rewrite into business form"
    description: "Skill rewrites AC-02 as «When the owner attempts to share the seating plan, Then the system blocks the sharing and names the at-least-one-table invariant», then asks once more on the new wording (last call)."
  - label: "Override"
    description: "Skill keeps AC-02 unchanged and emits a bullet in §1 ¶4: «AC-02 implementation-leak — overridden by author, rationale: <your reason>». Use this only for a quoted glossary term; technical mapping belongs in the API-contract stage (`/sdlc:api-forge`)."
```

## Anti-pattern: terse option labels

```
# DON'T — option label = next mechanical step is opaque
Options:
  - Approve
  - Edit
  - Reject

# DO — option label is action-form, description names the next concrete step
Options:
  - label: "Approve as-is"
    description: "Skill keeps the item verbatim and moves on."
  - label: "Reword"
    description: "You type the new wording; skill regenerates and asks once more."
  - label: "Save as Open Question"
    description: "Skill removes the item, adds it to §8 with owner+due (asked next)."
  - label: "Drop"
    description: "Skill deletes the item and renumbers later items."
```

## Junior-friendly explanations

Every `AskUserQuestion` in this skill is phrased so that a **junior developer or a PM without a technical background** can understand what each PRD item (US / AC / NFR / KPI) means, how the options differ and what each choice leads to — without someone next to them to explain.

### Mandatory shape

1. **Plain English everywhere** — labels and descriptions. Technical identifiers (US-NN, AC-NN, NFR, KPI, GWT, AsyncAPI, OpenAPI) stay as they are — they are names; the option actions are plain words («Accept as is», «Rewrite», «Move to §8 Open Questions», «Delete», «Add another AC»).

2. **`question` field — 3-4 sentences** in three blocks:
   - **The FULL TEXT of the item** verbatim (US text, AC GWT, NFR row, KPI line, critic finding) — as it was
   - **CONTEXT + WHY IT MATTERS** — where the item came from (which source: idea-brief / interview / NFR), which user scenario or quality aspect it covers, what breaks if the item is wrong
   - **WHAT TO DECIDE** — what to look at before choosing (the wording? is the GWT correct? the number in the NFR? the KPI's owner?)

3. **Option `description` — 3-5 sentences** with three required parts:
   - **What happens in the PRD, concretely**: which line changes, which later items are affected (renumbering, AC tags reassigned, a KPI without an owner downgraded)
   - **What the option really means**, in plain words without jargon:
     - Not «GWT form» → «the Given/When/Then format: «Given: the owner has a seating plan; When: they press Share; Then: they get a share link»»
     - Not «AC tagged with US-03 are reassigned or dropped» → «every AC that currently points at US-03 (you can see them in the `### AC-NN (US-03)` headings) either moves to another US or is deleted along with it — the skill will ask you about each one»
     - Not «cursor pagination» → «handing the client the last ID it has seen»
     - Not «idempotent operation» → «the same action can be run several times with the same result — sharing an already-shared seating plan again does not change the data»
   - **Hidden trade-off** — if the option has a consequence a PM or junior might not see (e.g. «Drop on US-03 deletes 4 more AC; all of them belong to the core flow»), say it **directly in the description**

### Forbidden

- A bare label with a one-line description («Approve as-is» — «Skill keeps the item.»); a short label is fine, a short description is not
- Technical terms without an explanation (GWT, cursor, idempotent, NFR, SLA, RPO/RTO, etc.)
- Trade-offs hidden in a follow-up

### Counter-example (too terse)

```
- label: "Approve as-is"
  description: "Skill keeps US-03 verbatim and moves to the next item."
```

### Correct

```
- label: "Accept US-03 as is"
  description: "The skill keeps US-03 verbatim in PRD §4 and moves on to US-04 with no follow-up questions. This means the role (owner), the intent (share a seating plan) and the outcome (attendees find their seat) are fixed as the baseline — later changes only by re-running the skill or editing the file by hand. The AC linked to US-03 (through the `(US-03)` tag in the AC heading) stay valid. If the «owner» role in idea-brief §13 Recommendation turns out to be outdated, the step-8 critic raises it as strategic-vector drift."
```

### Why

The person answering in the PRD phase is most often a PM without a deep technical background, or a junior developer who has just joined the team. Terse questions make them stop and ask for clarification, which breaks the Socratic cadence and doubles the time spent on the PRD.
