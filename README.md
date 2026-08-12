# Upstream fixes, and how to check them

Bug fixes I contributed to .NET libraries I use in production, each with a runnable
reproduction so the claim can be checked rather than taken on trust.

Every reproduction here runs against **published NuGet packages**, not a branch or a local
build. Two `dotnet add package` commands and a database is the whole setup.

| Fix | Project | Merged | Verification |
|---|---|---|---|
| [#5215](https://github.com/JasperFx/marten/pull/5215) `HardDeleteWhere` could not remove already soft-deleted rows | [Marten](https://github.com/JasperFx/marten) | 9.23.0 | [marten-5215](./marten-5215) |
| [#5202](https://github.com/JasperFx/marten/pull/5202) cursor-paged endpoints published no response schema | [Marten](https://github.com/JasperFx/marten) | 9.23.0 | |
| [#1731](https://github.com/testcontainers/testcontainers-dotnet/pull/1731) MongoDB replica set init was not idempotent under reuse | [Testcontainers for .NET](https://github.com/testcontainers/testcontainers-dotnet) | merged | |
| [#1735](https://github.com/testcontainers/testcontainers-dotnet/pull/1735) readiness check counted log lines instead of probing the server | [Testcontainers for .NET](https://github.com/testcontainers/testcontainers-dotnet) | merged | |

---

## marten#5215: a purge that reports success and deletes nothing

### What was wrong

`HardDeleteWhere<T>` could not remove a row that had already been soft-deleted.

A retention sweep would run, return cleanly, and leave behind exactly the rows it existed
to remove. Nothing threw. `HardDelete` by id was unaffected, so spot-checking the API
suggested everything worked.

From the [Marten 9.23.0 release notes](https://github.com/JasperFx/marten/releases/tag/V9.23.0):

> **`HardDeleteWhere<T>` could not remove already soft-deleted rows.** It inherited the
> soft-delete exclusion filter, so a retention or purge sweep returned cleanly while
> leaving behind exactly the rows it existed to remove. `HardDelete` by id was unaffected,
> which made the API look correct when spot-checked.

### Why

`DocumentSessionBase.HardDeleteWhere` builds its operation through
`StatementOperation.ApplyFiltering`, which routes to `IDocumentStorage.FilterDocuments`.
For any type configured `DeleteStyle.SoftDelete`, `DocumentStorage.extraFilters` appends
`ExcludeSoftDeletedFilter`, so the generated hard `DELETE` carried `mt_deleted = false`.

`ApplyFiltering` has four callers, and the exclusion is right for half of them:

| caller | wants the exclusion |
|---|---|
| `DeleteWhere` | yes |
| `PatchExpression` | yes |
| `UndoDeleteWhere` | no, strips it back off explicitly |
| `HardDeleteWhere` | no, and never did |

`UndoDeleteWhere` removed the filter after the fact, with a comment calling the workaround
"hokey". `HardDeleteWhere` had the same need and had not been revisited.

### Reproducing it

[`marten-5215/Program.cs`](./marten-5215/Program.cs) stores two documents matching one
predicate, soft-deletes one, then runs `HardDeleteWhere` over both and counts what
survives. Run it twice, changing only the package version.

```bash
mkdir before && cd before
dotnet new console
dotnet add package Marten --version 9.22.6
cp ../marten-5215/Program.cs Program.cs
dotnet run

cd .. && mkdir after && cd after
dotnet new console
dotnet add package Marten --version 9.23.0
cp ../marten-5215/Program.cs Program.cs
dotnet run
```

It expects Postgres on `localhost:5432`, database `marten_testing`, user `postgres`,
password `postgres`. Adjust the connection string at the top otherwise.

### Result

Measured 2026-08-12 against PostgreSQL 17:

```
Marten 9.22.6.0   schema verify_9_22_6_0
  before purge, rows in table: 2   (1 soft-deleted, 1 live)
  after  purge, rows in table: 1
  RESULT: 1 row(s) survived the purge. The soft-deleted row was skipped.

Marten 9.23.0.0   schema verify_9_23_0_0
  before purge, rows in table: 2   (1 soft-deleted, 1 live)
  after  purge, rows in table: 0
  RESULT: both rows removed. HardDeleteWhere reached the soft-deleted row.
```

**Neither run throws.** That is the part worth keeping. On 9.22.6 the purge reports success
and silently leaves a row behind, so the only way to see the bug is to count rows
afterwards. It is why this survived in a library with 18 million downloads.

### How it was found

It was not found by looking for it. Marten issue
[#5212](https://github.com/JasperFx/marten/issues/5212) asked for two regression tests to
be ported from Polecat, a sibling project, pinning behaviour Marten was expected to already
have. One of the two ports went red.

The maintainer's summary on closing that issue:

> `hard_delete_where_still_removes_already_soft_deleted_rows` — this one *failed* on
> master. `HardDeleteWhere` inherited the soft-delete exclusion filter, so a purge sweep
> left behind exactly the rows it existed to remove. Fixed in the same PR.
