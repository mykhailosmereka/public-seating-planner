---
name: import-skill
argument-hint: <skill-name>
description: >
  Adapt a skill that was copied into .claude/skills/ from somewhere else (a
  plugin, another project, a colleague) so it fits SeatingPlanner: translate it
  to English, drop "how it used to work" history, fix stale names and paths,
  replace foreign examples, tools and tech terms, make confusing labels clear,
  tailor examples to this project, check consistency, look for other issues,
  then update the rest of the repo that still points at the old name or old
  outputs. Works step by step: each step proposes its changes, waits for the
  user's verification, then commits. Use it whenever the user wants to "import",
  "adapt", "localize", "clean up", "translate" or "make fit our project" a skill
  in .claude/skills, even if they only name the skill ("fix up the
  feature-interview skill", "this skill is from another repo, adapt it").
---

# Skill: import-skill

Adapts an existing skill in `.claude/skills/<name>/` to this repository. The skill's files are already in place (someone copied them in); this skill changes their **content**, not their structure.

The user verifies every step. That is the point of the skill: an imported skill is full of small judgment calls (is this example foreign? is this sentence history or a rule?), and the user knows the answers better than you. Your job is to find every candidate, propose a concrete change, explain why in one line, and ask about anything you are not sure of.

Project facts (stack, docs, vocabulary, git rules) are in [references/project.md](references/project.md). Read it before step 1.

## Ground rules

- **Keep the structure.** Don't add, remove, rename or reorder sections, phases or template headings unless the user asks. Change wording inside them. If a whole section becomes empty or meaningless (e.g. a section that only described history), propose removing it and say why, but let the user decide.
- **Scope:** steps 1-8 edit only the files of the skill being imported (`SKILL.md`, `templates/`, `references/`, `scripts/`, …); other repo files are read for context. Step 9 is the only step that edits files outside the skill.
- **Ask, don't guess.** When a change depends on intent (a term may be the project's or may be foreign; a reference may be to a skill that exists elsewhere), list it as a question with your recommendation instead of applying it. Questions must stand on their own: quote the line and say where it is.
- **Explain the why** in every proposal, in one line, in plain words. The user said "I don't understand your comment" once in the session this skill came from because a proposal used shorthand; show the concrete line and the concrete problem.
- **Edit with the Edit tool**, not shell rewrites — files may have CRLF line endings, and shell tools silently change them. Note that the sandbox denies Bash writes under `.claude/skills/`, so Edit/Write are the only way anyway.
- **Never commit without the user's OK**, never on `main` or `release/*`. If the current branch is `main`, propose `chore/import-<name>-skill` before step 1.

## Start

1. The skill to adapt is the argument: `$ARGUMENTS` (e.g. `/import-skill feature-interview`); it is `<name>` everywhere below. If the argument is empty, or the user named the skill in prose instead, use that name; ask only if there is none. Confirm the folder `.claude/skills/<name>/` exists and list its files; if it doesn't, show the folders that do exist in `.claude/skills/` and ask.
2. Read every file of the skill in full, and `references/project.md`.
3. Note where the skill came from, if visible (plugin name in commands like `/sdlc:…`, paths in comments, the original skill name). Many later findings are leftovers of that origin.
4. Show the user the step list below with a one-line forecast per step ("Step 1: ~120 lines in Ukrainian", "Step 3: 6 references to /sdlc:interview", "Step 6: nothing found — skip?") and ask whether to run all steps or skip some. Skipping a step with no findings is fine; say so.

## The step loop

Run the steps in order. For each step:

1. **Find.** Search the skill's files for the step's targets (grep plus a careful read — many findings are not greppable).
2. **Propose.** Show a compact list: location (`file:line`), current text (short quote), proposed text, one-line reason. Group trivial repeats ("6 × `/sdlc:interview` → `/feature-interview`"). Put uncertain items in a separate **Questions** list with your recommendation.
3. **Ask for verification** with AskUserQuestion: «Apply and commit» / «Apply, I'll review the diff first» / «Change something» (the user explains in Other). Answer the questions in the same call when there are few.
4. **Apply** the approved changes only.
5. **Verify.** Re-grep for what the step removed (e.g. no Cyrillic left, no old skill name left) and report the result in one line. If something remains on purpose, say what and why.
6. **Commit** the step's files, staged by name, with a message like `Translate the <name> skill to English` (plain sentence, as in this repo's history) and the co-author line. If the user chose to review first, show `git diff --stat` and ask again before committing.

Then move to the next step. If a later step finds something an earlier step missed, fix it in the current step and mention it.

## Steps

### 1. Translate to English

Every non-English word or sentence: prose, headings, option labels, quoted examples, comments in templates, trigger phrases in the description.
- Translate meaning, not word by word; keep technical identifiers as they are.
- Rules that require a language ("questions must be in Ukrainian") become the English equivalent ("plain English everywhere") — keep the rest of the rule.
- Trigger phrases in the `description` change how the skill is matched; translating them may stop it from firing on requests in the old language. Mention this.
- A verbatim quote of user feedback: translate it and mark it «(translated)», or propose dropping it if it adds nothing.
- Verify: `grep -nP '[^\x00-\x7F]'` and check the hits — arrows, «», ☑, § and similar symbols are fine; letters from other alphabets are not.

### 2. Remove history

Sentences that describe how things used to work instead of how they work now: "Replaces the prior trio…", "No more X", "Old skill asked…", "New flow:", "moves to gate 3", "mandatory from 2026-05-23", whole "Why this consolidation" sections.
- If the sentence carries a rule, rewrite it as the rule in present tense ("ADR belongs to gate 3"); only drop it when nothing is lost.
- If a section loses all content, propose removing it and say where its useful parts went.

### 3. Fix references

Anything that points at the skill's old home or old name:
- the skill's own name in the heading, description and commands (`/sdlc:interview` → `/<name>`);
- paths in comments or links (`SDLC/plugin/skills/…` → `.claude/skills/<name>/…`);
- names of other skills, files and documents: check each one exists — skills in `.claude/skills/` or installed plugins (`sdlc:*`), documents named by the downstream skills (e.g. PRD, `sad.md`). Old names (`write-spec`, `architecture-brief`) become the current ones;
- "Not to be confused with X" — keep only if X exists in this setup.

Ask when a reference might be valid elsewhere.

### 4. Replace foreign examples, tools and terms

Content from the project the skill was written for:
- examples naming other products or domains (BeerLMS, spaced repetition, rate limiting for an API that isn't ours);
- tech terms of another stack (Redis, Kafka, SQLAlchemy, gorm, SM-2) — replace with this project's stack from `references/project.md`, and keep lists, regexes and prose consistent with each other;
- tools that don't exist here (`mcp__plugin_qmd_qmd__query`) — check the available tools; remove or replace.

Keep things that look foreign but are legitimate: competitor names produced by a research step, generic industry terms.
If you rewrite a regex, test it on a few sample lines including a false-positive trap (e.g. `Vite` vs «invite») and report the result.

### 5. Make confusing labels clear

Places where the reader has to guess: bare letters or codes for options (A/B/C), unexplained scores, abbreviations, kinds named differently in different places (internal "Differentiation" vs user-facing "ambitious"). Propose a rule that the label always comes with a plain meaning, a one-line legend where the labels are introduced, and consistent names everywhere.

### 6. Tailor to this project

Generic content that would steer Claude better if it were concrete: example slugs, worked examples, edge-case hints, scan paths (`src/`, `app/`, `pkg/` → this repo's real folders), personas and user segments. Use the domain and folders from `references/project.md`; check every path you write exists. A full worked example is a bigger change — offer it as an option, with a one-line sketch of the scenario, before writing it.

### 7. Check consistency

Cross-references inside the skill: numbered sections vs numbered phases (e.g. «§5» meaning a phase in one place and a template section elsewhere), section counts ("15 sections"), names of fields between SKILL.md and templates, the description vs the body. When a convention is implicit, show the evidence (a short table of how each reference resolves) and propose stating it in one line where the numbering starts.

### 8. Look for other issues

A final open review. Give the user **2-5 options, one line each**, ranked by value: leftovers the earlier steps missed, rules that conflict with `AGENTS.md` or `.claude/rules/`, instructions that reference files that don't exist, wording a junior would misread. Apply only the ones the user picks. Things the user explicitly decided to keep earlier stay as they are — don't re-offer them.

### 9. Update the repo outside the skill

The rest of the repo may still point at the skill as it was before the import: its old name (`generate-data-model`, `/sdlc:generate-data-model`), its old outputs, or files it used to write. Run this step last, once the skill's name and outputs are settled.
- **Find.** Grep the old name and old command across `.claude/` (other skills, `_shared/`, agents, rules), `AGENTS.md`, `CLAUDE.md`, `ARCHITECTURE.md` and `docs/`, excluding the imported skill itself. Typical hits: handoff tables, size matrices, other skills that call it, architecture docs and feature SADs that tell it what to produce.
- **Propose** each hit as `file:line` → new text, as in the step loop. Recommend leaving accepted ADRs (`docs/adr/`, `docs/features/*/adr/`) as written: they record a decision as it was made. Never edit files outside the repo (the plugin's own copy).
- **Leftover outputs.** If the old skill wrote files or folders the adapted one no longer writes (e.g. `docs/features/<slug>/migrations/`), list them. Delete real content only after the user agrees. A folder holding only sandbox placeholders (`.claude/.cc-writes`, 0-byte read-only dotfiles) can't be deleted from the sandbox: give the user the command (`! rm -r <path>`).
- **Verify.** Re-grep and report what is left, and why (e.g. "ADR-0004 keeps the old name on purpose").
- **Commit.** Check `git diff -- <file>` first: a file that already had the user's own uncommitted changes would carry them into the commit, so leave such files uncommitted and say which ones, unless the user says otherwise. Commit the rest by name, e.g. `Point references at the <name> skill`.

## Finish

Summarize in a few lines: steps run, commits made (hashes), anything left on purpose or deferred, and that nothing was pushed. Offer one test run of the adapted skill on a small real case, since none of the steps executes it.
