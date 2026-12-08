# Ledger Wallet API

Product context: `docs/product_brief.md`. Rules: `.specify/memory/constitution.md` (overrides everything).

## Agent workflow
Agents come from the `sdd-workflow` plugin (project scope). Project-specific settings and
rules for them: `.claude/sdd-workflow/config.json` and `.claude/sdd-workflow/notes/`.

For each feature, after speckit-specify (and speckit-clarify if needed):
1. **sdd-workflow:planner**: writes plan.md + tasks.md under specs/<feature>/.
2. For each task group, in tasks.md order:
   a. **sdd-workflow:test-writer** for the [TEST] tasks: tests must fail.
   b. **sdd-workflow:implementer** for the matching [IMPL] tasks: until the tests pass.
   c. **sdd-workflow:reviewer**: on REQUEST_CHANGES, send its findings back to the implementer,
      or to the test-writer if a finding is about the tests.
3. The main session commits after APPROVE, with the cleanup and refactor commits kept
   separate (Principle VII).
Subagents never commit or push.

To run all of this unattended for one feature: `/sdd-workflow:feature "<description>" [--assume]`.

## Branches and pull requests
- All work happens on a feature branch (Spec Kit's `NNN-short-name`), never on `main`.
- The main session commits and pushes feature branches and opens pull requests without asking.
- Never commit or push to `main`, never force-push, never merge a pull request: the user
  merges on GitHub after CI passes. Hooks enforce these rules.
