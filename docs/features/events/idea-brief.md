---
status: Confirmed
owner: "Mykhailo Smereka"
reviewers: []
updated_at: "2026-12-12"
feature_size:                    # set by sdlc:classify-size
stage: "01"
depth: medium
ticket: ""
value_score:
  rice: 80
  state: confirmed
  confirmed_at: "2026-12-12"
feasibility_state: confirmed
---

# Idea Brief — Events

## 1. Raw idea
"Each user can create one or more events and become their owner. Each event represents an occasion (wedding party, conference, birthday party, special occasion, etc). It should be possible to see the list of owned events, create the new ones, edit the existing ones or open the event's detail page."

## 2. Problem
An account can do nothing useful in SeatingPlanner without an event: attendees, seating plans and the Seating Assistant all belong to one. Today the event is a stub with only a name: it has no owner, date or location, and there are no screens for it. So no host can start planning, and no other context has a real parent to build on.

## 3. Users
- **Primary: one-off hosts.** Private people planning a single occasion (wedding, birthday, dinner). They create one event, rarely go back to the list, and care most about getting started fast. Often the date or location isn't fixed yet when they sign up.
- **Secondary (later): professional planners.** They run many events and need sorting, archive and duplicate. Most of their value lands after this feature and with paid tiers.
- **Frequency:** every new account goes through "create event" once. After that, the owner visits the detail page every time they plan.

## 4. Why now
It unblocks the other modules. Attendees, Seating Plans and the Seating Assistant all attach to an owned event, and none of them can be built properly against a stub. There's no external deadline; the pressure is internal sequencing inside SPEC's ~2-month MVP.

## 5. Out of scope
- Archive (read-only final state): a separate feature, later.
- Duplicate with copy options: later, once Attendees and Seating Plans exist.
- Paid tiers, upgrade flows, more than one event on the Free tier.
- Occasion types and tailored onboarding (parked approach B).
- Attendees and seating plans themselves: the hub only shows placeholders for them.
- Undo or restore after a delete.

## 6. Competitive analysis
| # | Product · URL | Features | Value per feature (1-5) | Gap |
|---|---|---|---|---|
| 1 | Social Tables · socialtables.com/pricing | Free plan: 3 events, 2 layouts per event, 150 attendees per list; tool for professional planners | Limit clarity 4; host fit 3 | Built and priced for professionals; free terms differ from source to source; heavy for a one-off host[^1] |
| 2 | PerfectTablePlan · perfecttableplan.com | Trial with no time limit; plans over 30 guests can't be saved, printed or exported; desktop licence | Limit clarity 2; model 3 | The paywall hits late, after the work is done; desktop install, no event hub[^2] |
| 3 | Zola seating chart · zola.com | Free up to 15 guests; needs a Zola account; PDF/Excel export | Limit clarity 2; export 4 | The guest cap is too small for a real wedding; sits inside a wedding suite, not a standalone hub[^3] |
| 4 | WeddingWire seating chart · weddingwire.com | Free; synced with the suite's guest list | Price 4; scope 2 | Weddings only; no event hub for birthdays or dinners[^3] |

[^1]: 2026-12-12 · "Social Tables free plan events limit seating chart pricing"
[^2]: 2026-12-12 · "PerfectTablePlan wedding seating planner features trial limit guests"
[^3]: 2026-12-12 · "Zola free wedding seating chart tool create event"

Onboarding, list, hub and delete behaviour couldn't be verified for any of these; only the free-tier limits are confirmed. **Key gap:** competitors gate the free tier late (at save or export) or by guest count. None of the verified products lets you start an event with nothing but a name and tells you the limit up front.

## 7. Strategic approaches

### Approach A — Plain Event Essentials
- **Thesis:** a list of your events, one form with name, date and location all required, edit, a confirmed delete, and a hub with "coming soon" sections; the limit is shown as a clear message.
- **For whom:** hosts who already know the date and location.
- **Outcome metric:** median time from sign-up to first event: no path today → ≤ 2 min.
- **Key trade-off:** a host with no location yet stalls on a required field.
- **Effort signal:** S
- **Recommended?** ◯

### Approach B — Guided Occasion Onboarding
- **Thesis:** after sign-up, ask "what are you planning?". The occasion type pre-fills the event and shapes the hub (countdown, occasion checklist); hitting the limit becomes an upgrade moment.
- **For whom:** anxious first-time hosts who want to be guided.
- **Outcome metric:** share of new accounts with a first event within 2 min and no errors: no baseline → target TBD.
- **Key trade-off:** a new concept (occasion type) and tailored content for modules that don't exist yet; delays unblocking Attendees.
- **Effort signal:** L
- **Recommended?** ◯

### Approach C — Name-First, Fill-In-Later
- **Thesis:** an empty account lands straight in create, where only the name is required; date and location are added when known. The hub shows a short "next steps" checklist (complete details, add attendees, build a plan), with the parts not built yet marked "coming soon".
- **For whom:** early-stage hosts with no date or location fixed.
- **Outcome metric:** median time from sign-up to first event: no path today → ≤ 1 min.
- **Key trade-off:** an event may lack a date or location; the list and later contexts must handle incomplete events.
- **Effort signal:** M
- **Recommended?** ●

## 8. Multi-perspective feedback

### Engineer
- A: smallest surface; the event is always complete, so downstream contexts need no special cases.
- B: occasion type touches the domain, onboarding and hub, with no glossary entry or owner; the boundary drifts before the core is stable.
- C: slightly larger than A, but date and location become optional across the event's public contract; later readiness logic and duplicate must handle partial events.
- All: per-owner unique names, the 1-event limit and the delete notification to other contexts are the same work in every approach.

### Executive
- A ships fastest and unblocks the dependent contexts right away.
- B has the best upgrade story but is large, so it delays the very work it should unblock.
- C costs a little more than A, protects the 2-minute metric, and gives later contexts a ready-made place on the hub.

### UX-researcher
- A: familiar, but "location unknown" is exactly the validation dead-end the metric rules out.
- B: the most personal start, but it adds a question before any value; "coming soon" readiness items may look like broken promises.
- C: lowest friction; the checklist helps people find what to do next, though hosts may forget to fill in the details without a nudge.

### Synthesis matrix
|         | Engineer | Executive | UX |
|---------|:--------:|:---------:|:--:|
| App. A  | + minimal, event always complete | + fastest unblock of roadmap | − required location is a dead-end |
| App. B  | − new concept, larger surface | − L-size delays dependents | 0 delightful, front-loaded friction |
| App. C  | 0 simple, but partial-event contract | + metric-safe, small extra cost | + lowest friction, clear next steps |

## 9. Trade-offs and edge cases

### Trade-offs per approach
| Approach | Pros | Cons |
|---|---|---|
| A | Smallest; complete events everywhere; fastest unblock | Fails hosts with no location yet; plain first run |
| B | Personal, guided; clear upgrade moment | Large; new concept; tailored content for unbuilt modules |
| C | Fastest first event; checklist guides the next step | Incomplete events in the list and downstream; needs nudges to fill in details |

### Edge cases
- Free account with one event tries to create a second → clear limit message; nothing saved.
- Two creates at the same moment (double-click, two tabs) must not produce two events or bypass the limit.
- A name that differs only in case or spaces from one of the owner's events → rejected with a message that names the clash.
- Events with no date: the list order must still be stable (for example undated last, then by name).
- Opening another account's event, or a deleted one, by link → "not found", never a hint that it exists.
- Deleting an event that already has data in other contexts → that data goes too, without the owner having to do anything.
- A past date is allowed (an event can be planned after the fact or kept for records).

## 10. Risks
- **Top (devil's advocate): delete leaves other contexts' data behind.** The "event deleted" notification can be lost in a crash (an accepted risk until a reliable delivery mechanism exists), or a context can fail on it. Attendee personal data and share links would outlive the event: a privacy and erasure problem. Signal: "I deleted it but the link still works" tickets; orphaned data found in an audit.
- **The limit is beaten by two creates at once:** free accounts silently end up with two or more events.
- **Delete-to-reset:** the limit counts events at the same time, not events ever, so a planner can create, use, delete and repeat on the Free tier.
- **Irreversible delete:** with no undo, a mistaken delete days before the occasion can't be recovered; the confirmation must be explicit.
- **Incomplete events stay incomplete (C):** many events with no date after 30 days; anything date-based later (sorting, reminders, archive) has to cope.
- **Empty-hub dead end:** "coming soon" sections where the host expects to add guests → drop-off after the first event; "where do I add guests?" tickets.

## 11. RICE — Claude proposed
- **Reach (R)**: 100 accounts/quarter: every new account passes through "create event" (§3); sign-up volume is an early-launch estimate.
- **Impact (I)**: 3: without an event the product does nothing (§2); the Executive review (§8) ties a fast, error-free start to the success metric.
- **Confidence (C)**: 0.8: product decisions are firm; three open questions remain (§15).
- **Effort (E)**: 3 person-weeks: the M signal of the chosen approach C (§7). The user first set 2 (A-sized), then picked C knowing it brings E back to 3.
- **RICE = 100 × 3 × 0.8 / 3 = 80**
- **State**: confirmed

## 12. Feasibility — Claude proposed
- [☑] **Tech**: extends the existing Events stub (entity, create with case-insensitive name check, get, list) and the shared event transport and current-account identity already in the repo; nothing new.
- [☑] **Skills**: the team has already built this repo's module and vertical-slice pattern, the architecture tests and the new component-library frontend workspace.
- [☑] **Time**: about a month took the repo from empty to modules, decisions and a frontend workspace; 3 weeks fits the ~2-month MVP with no external date.
- **State**: confirmed

## 13. Recommendation
**Selected: Approach C — Name-First, Fill-In-Later.** The user picked C over Claude's initial pick, A, to protect the success metric. A host who hasn't booked a location can still create an event in under a minute, which removes the gap the UX review flagged for A ("− required location is a dead-end", §8). C also scores "+ metric-safe, small extra cost" with the Executive lens. It targets the competitive gap in §6: competitors gate the free tier late or by guest count, and none lets you start with just a name and states the limit up front. RICE is 80 (§11) at 3 person-weeks, and Feasibility is 3/3 ☑ confirmed (§12), so the extra week over A fits the MVP window. The cost is the Engineer's "0 partial-event contract" (§8): date and location become optional, and the glossary has been updated to match.

**Locked-in pointer:** the PRD must specify name-only create, a filled-in-later date and location, the hub's next-steps checklist, the list order for undated events, a delete that cascades to other contexts, and the 1-event limit message.

## 14. Parked & rejected approaches
| # | Approach | Status | Reason | Revisit trigger |
|---|---|:---:|---|---|
| A | Plain Event Essentials | parked | Required location blocks early-stage hosts, the main segment | Downstream contexts find events with no date or location too costly to handle |
| B | Guided Occasion Onboarding | parked | L effort and a new concept; delays the work Events exists to unblock | Paid tiers ship, and upgrade conversion or occasion-specific content becomes a goal |

## 15. Open questions
- [x] Update bc-map § Events and SPEC AC-4 to say date and location are optional until known (done 2026-12-12, with the glossary).
- [ ] How should delete guarantee that other contexts' data is gone if a notification is lost (privacy)? Owner: Mykhailo Smereka, due: architecture design.
- [ ] Should the hub or list nudge owners to add a missing date or location, and when? Owner: Mykhailo Smereka, due: write-prd.
- [ ] Reach of 100 per quarter is a guess; revisit after the first month of sign-ups. Owner: Mykhailo Smereka, due: 1 month after launch.

## Related
- Glossary: [`CONTEXT.md`](CONTEXT.md) (event, owner, delete, archive, duplicate)
- Domain rules: [`docs/bc-map.md` § Events](../../bc-map.md#events); [`SPEC.md`](../../../SPEC.md) AC-3, AC-4, AC-5
- Decisions: ADR-0003 (integration events), ADR-0005 (current account), ADR-0007 (event access verdict), ADR-0008 (limits)

## DoD self-check
- [x] 15 sections present
- [x] No anti-pattern terms (datastore, broker or library names)
- [x] Length ≤ 5 pages (~2200 words)
- [x] Frontmatter status: Confirmed
- [x] RICE confirmed (state: confirmed)
- [x] Feasibility confirmed (state: confirmed)
- [x] Recommendation present with rationale citing 4 upstream sections (§6, §8, §11, §12)
