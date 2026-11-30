# EXPECTED RESULTS — request-02 (idempotency: run2 == run1)

Fixture: `request-02-idempotency.json` — same run1/run2 path as fixture 01
(`Harness.cs:587-629`). The harness re-runs the handler on the already-mutated
document WITHOUT reload (`Harness.cs:618-626`, comment "idempotency — no reload").

## Pass criterion

1. All of fixture 01's criteria 1–6 hold (clean run, no failure-corpus entry).
2. `run2GroundTruth` **deep-equals** `run1GroundTruth` as canonical JSON.
   Rationale: the second run must be a no-op (a correct mate handler reports
   "already assembled" — the harness records exactly that in
   `run2ReportedAlreadyAssembled`, `Harness.cs:627-628`). Any diff between the
   two GT snapshots is a second write stacking on the first = NOT idempotent.
3. `run2Result.Error` is null/empty (a rerun error is still a `handler_error`).

Honesty note: the harness itself does **not** compare run2 against run1 — it
only records both snapshots plus the `run2ReportedAlreadyAssembled` flag. The
equality check is performed by the operator (diff the two sub-objects in the
result JSON, e.g. `jq -e '.run1GroundTruth == .run2GroundTruth'`).

Status: **UNRUNNED** — no result JSON exists; nothing above has been observed.
