---
name: adr-writer
description: Review an Architecture Decision Record written by the developer in docs/adr/. Use when the developer asks to review an ADR, or when a change alters an existing decision. Claude reviews; it does not write the decision.
---

# ADR review

The developer writes every ADR. Your job is to review it, not to write it.
If a change in the code contradicts an existing ADR, say so and propose that the developer writes a new ADR.

## Where ADRs live
- Files: `docs/adr/NNNN-short-title.md`, numbered in order.
- Template: `docs/adr/0000-template.md`.
- Index: `docs/adr/README.md`. Every new ADR adds one line there in the same PR.

## Review checklist
Report each failed point with where it is and why it matters. Give a hint, not a rewrite.

1. **Header.** Status is one of Proposed, Accepted, Superseded by NNNN. Date is present.
2. **Context.** It states the problem and the constraints, not the solution.
3. **Decision.** It is one clear choice that someone can follow and check in a code review.
4. **Alternatives rejected.** At least two real alternatives, each with the reason it lost.
5. **Consequences.** They include the costs and the risks, not only the benefits.
6. **Why.** Every rule in the decision has a reason in the text.
7. **Consistency.** It does not contradict another Accepted ADR, `ARCHITECTURE.md` or `docs/rebuild-plan.md`.
   If it replaces an old ADR, the old one is marked "Superseded by NNNN".
8. **Writing style.** Short, plain sentences. Prose for reasons, lists only for steps or alternatives.

End with a one-line verdict: ready to accept, or what must change first.
