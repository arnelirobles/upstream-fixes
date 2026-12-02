# Marten: three verified defects, two still parked

Found 15 August 2026 during a reading pass.

> **Status, 2 December 2026. Nothing is parked any more.** Findings 1 and 2 were filed as
> [#5501](https://github.com/JasperFx/marten/issues/5501) and
> [#5502](https://github.com/JasperFx/marten/issues/5502) on 24 September 2026 and fixed the same
> day in [#5506](https://github.com/JasperFx/marten/pull/5506) and
> [#5507](https://github.com/JasperFx/marten/pull/5507), shipped in 9.39.1. Finding 3 was closed as
> #5302. The notes below are kept as the record.

**Re-verified against `upstream/master` at 9.30.0 on 27 August 2026. All three were still present.
Finding 3 is now filed as [PR #5302](https://github.com/JasperFx/marten/pull/5302); findings 1 and
2 remain unfiled.** Evidence for the re-check, so it does not have to be redone:

- **Finding 1:** `loadWithSkipAheadAsync` still ends `return await loadNormalAsync(adjustedRequest, ...)`,
  and `loadNormalAsync` still builds `new EventPage(request.Floor)` from the adjusted floor. The
  sibling window-step loader still carries its `// Use original floor for page tracking` comment,
  so the "a neighbour got it right" opener still holds.
- **Finding 2:** `AssertsOnCallback` appears exactly once in `OperationPage.cs`, in the index-0
  branch, and zero times inside the `for (var i = 1; ...)` loop. `UpdateProjectionProgress` is still
  declared with both marker interfaces. Note the file moved to
  `src/Marten/Events/Daemon/Progress/UpdateProjectionProgress.cs`.
- **Finding 3:** was `BeforeCommitAsync` zero times in `AmbientTransactionLifetime.cs`. Fixed in #5302. The full original report with reproductions
is `marten-findings.md` in the session 95fbaec5 scratchpad, which is ephemeral. This file is the
durable version and carries everything needed to file without redoing the analysis.

Three earlier findings from the same pass are now closed: #5234 (cross-tenant event destruction),
#5239 (window-step ceiling), and #5240 (store-level `CompactStreamAsync`, merged as a PR).

## How to file these

The observed pattern across the five contributions so far: **a filed issue gets fixed by the
maintainer within hours**, so the code never carries your name. A PR gets merged with your commit.
If the portfolio object matters, open the PR.

Recommended split:

- **Finding 3 (F5 below): SPENT.** Filed as PR #5302 on 27 August 2026, closed by jeremydmiller the
  same day: "I do not want to support ambient transactions inside of projections, full stop." His
  use-case question was left unanswered, deliberately. The test pair held up (1 passed 1 failed on
  `b6f6f81` before, 2 passed after); what failed was the slating. "Needs no design judgement" was
  scored by code symmetry, but the real fork was whether participants under `TransactionScope`
  should be supported at all, and that fork belonged to the maintainer. It should have been an
  issue. Before slating anything as a PR here, also ask whether the fix sits in a feature area the
  maintainer wants to exist; ambient transactions were a grudging 2.4.0 addition, and this finding's
  consequence was argued, never run, so no real user stood behind it. The receipt is
  [marten#814](https://github.com/JasperFx/marten/issues/814) (2017): "I'm not planning to take this
  on, but I will take pull requests", "I'm not actually a fan of your 2 up there" (Marten plus
  another tool in one transaction, which is exactly what #5302 proposed), then "Done. Will be in
  2.4.0" to end the argument. The silently ignored participants list is the edge of how far he was
  willing to go; the asymmetry against the other three lifetimes was the point, not an oversight.
- **Findings 1 and 2 as issues, still to do.** Both have a real design fork that belongs to the
  maintainer, and neither should be opened as a PR that picks a side.

---

## Finding 1: skip-ahead loader returns a page floor above the requested floor

**Status on master: PRESENT.** `src/Marten/Events/Daemon/Internals/EventLoader.cs`

`loadWithSkipAheadAsync` rebuilds the request from the MIN probe (line 377-385):

```csharp
var adjustedRequest = new EventRequest
{
    Floor = nextMatchingSeqId.Value - 1,
    ...
};
return await loadNormalAsync(adjustedRequest, token).ConfigureAwait(false);   // line 391
```

`loadNormalAsync` then builds the page from whatever floor it was handed (line 233):
`var page = new EventPage(request.Floor);`, which is the *adjusted* floor.

`UpdateProjectionProgress` is an optimistic update keyed on the range floor
(`Progress/UpdateProjectionProgress.cs:41-50`, `parameters[2].Value = Range.SequenceFloor`), and
`SubscriptionAgent.loadNextAsync` asks for `Floor = LastEnqueued`. So `page.Floor` must come back
equal to the requested floor. `nextMatchingSeqId` is `MIN(seq_id) WHERE seq_id > request.Floor`, so
the adjusted floor equals the requested floor only when the very next sequence is a match. Any gap
moves it, and a gap is the entire premise of skip-ahead.

**The tell, and it is new since the original report.** The window-step loader, in the same file and
the same class, gets this right and says so (line 412):

```csharp
var page = new EventPage(request.Floor); // Use original floor for page tracking
```

That comment arrived with #5242. One sibling path preserves the requested floor and explains why;
the other does not. That is the same "a neighbour got it right" argument that made #5234 land in
under four hours, and it is worth leading the issue with.

**Consequence.** On the ordinary non-composite path the progression operation is `_operations[0]`,
so the guard does run, `RecordsAffected` is 0, and the shard dies with
`ProgressionProgressOutOfOrderException`. The fallback that exists to rescue a projection that is
timing out instead stops it, and the exception name points the investigation at daemon split-brain
rather than at the loader. On the composite path it is silent instead; see finding 2.

**Reproduction:** loader half executed and fails.
`src/DaemonTests/Internals/zz_skip_ahead_floor_probe.cs`, five non-matching events then one
matching, `Floor = 0`, driven through the existing `LoadWithSkipAheadAsync` seam:

```
Shouldly.ShouldAssertException : page.Floor
    should be  0L
    but was    5L
```

The existing regression test cannot catch it: `Bug_4744_skip_ahead_min_query_joins_streams.cs:46-48`
uses `Floor = 0` with the first match at seq 1, so `nextMatchingSeqId - 1 == 0 == request.Floor` and
the floor never moves.

**Design fork to hand to the maintainer.** `EventPage.Floor` lives in JasperFx.Events and it is not
visible from outside whether "floor" there means *what was requested* or *the lowest sequence that
could have matched*. If the latter, the defect is arguably on the `UpdateProjectionProgress` side
instead. Do not pick for him.

---

## Finding 2: `OperationPage` runs the `AssertsOnCallback` guard only at index 0

**Status on master: PRESENT, and now confirmable from source alone.**
`src/Marten/Internal/Sessions/OperationPage.cs:74-104`

The original report rated this "partly confirmed, composite reachability from decompiled IL". That
caveat can be dropped. The declaration is readable in the tree:

```csharp
internal class UpdateProjectionProgress: IStorageOperation, AssertsOnCallback, NoDataReturnedCall
```

It is **both** marker types, and that is the whole bug. At index 0:

```csharp
var first = _operations[0];
if (first is not NoDataReturnedCall) { ... }
else if (first is AssertsOnCallback)
{
    await first.PostprocessAsync(reader, exceptions, token).ConfigureAwait(false);   // guard runs
}
```

From index 1 onward:

```csharp
for (var i = 1; i < _operations.Count; i++)
{
    var operation = _operations[i];
    if (operation is NoDataReturnedCall)
    {
        continue;               // returns before any AssertsOnCallback check exists
    }
    ...
}
```

There is no `AssertsOnCallback` branch in the loop at all. Ordinary projections are unaffected
because progress is recorded first and lands at index 0. Composite projection members all land at
index >= 1, so **their out-of-order progression check is dead code**.

**Design fork.** `RecordsAffected` is cumulative, so the obvious change (add the same `else if` to
the loop) is not obviously safe. Deliberately leave the fix shape to the maintainer.

---

## Finding 3: `AmbientTransactionLifetime` accepts transaction participants and never invokes them

**Status on master: PRESENT.** `src/Marten/Internal/Sessions/AmbientTransactionLifetime.cs:284-315`

`ExecuteBatchPagesAsync` takes `IReadOnlyList<ITransactionParticipant>? participants = null` and
never reads it. Verified by grep on master: `participant.BeforeCommitAsync` occurs **0 times** in
the file, and it does not delegate to an inner lifetime either.

The asymmetry is exactly three against one:

| Lifetime | invokes `BeforeCommitAsync` |
|---|---|
| `TransactionalConnection` | yes |
| `ExternalTransaction` | yes |
| `AutoClosingLifetime` | yes |
| `AmbientTransactionLifetime` | **no, and does not delegate** |

`EventTracingConnectionLifetime` looks like a fourth offender by grep but is a decorator that passes
`participants` through to `InnerConnectionLifetime` correctly. Exclude it from the argument.
`RlsAmbientTransactionLifetime` and `RlsAutoClosingLifetime` do not mention participants at all.

**Consequence, argued not yet demonstrated.** Inline EF-Core-backed projections running under a
`TransactionScope` silently drop their writes.

**This is the PR candidate**, but it needs the missing half first: the original pass was reading
only. Before opening it, write a test that puts a participant on a session inside a
`TransactionScope` and asserts `BeforeCommitAsync` fires. Watch it fail on master. The fix is then
to mirror what the other three lifetimes already do, which is why no design judgement is needed.

---

## Also parked, from the same pass

Six consumer traps for barakoCMS that are not upstream defects but will bite. Two worth carrying
here without opening the original file: session-level `CompactStreamAsync` only **queues**, and
`QueueSqlCommand` reproduces the #5210 failure mode by hand if the SQL returns rows.

## One more opening, not from this pass

[JasperFx/jasperfx#667](https://github.com/JasperFx/jasperfx/issues/667),
`EventPage.CalculateCeiling` can claim an unscanned bound when a whole batch is skipped. Filed by
jeremydmiller himself on 16 August, split out of #5239, **unassigned and deliberately left
unfixed**. Same family as finding 1, one level down the stack, and it reaches `loadNormalAsync` too.
He left it because forcing progress there is a real trade: the alternative is a shard re-reading
undeserializable rows forever. That design question is why it is still open.
