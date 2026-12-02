# Upstream fixes, and how to check them

Bug fixes I contributed to .NET libraries I use in production, and the bug reports the
maintainers fixed. Every row links to the merged change, so you can check it rather than
take my word for it.

Where a fix has a reproduction here, it runs against **published NuGet packages**, not a
branch or a local build. Two `dotnet add package` commands and a database is the whole setup.

All merged in 2026. Twenty so far.

| Fix | Merged | Verification |
|---|---|---|
| **Umbraco CMS** | | |
| [#23599](https://github.com/umbraco/Umbraco-CMS/pull/23599) Instances sharing a database failed each other's requests registering the same OpenIddict application | Aug 21, shipped in 17.7 and 18.2 |  |
| [#23727](https://github.com/umbraco/Umbraco-CMS/pull/23727) Follow-up to #23599, compare consent and application type only when the descriptor sets them | Aug 21, shipped in 17.7 and 18.2 |  |
| [#23995](https://github.com/umbraco/Umbraco-CMS/pull/23995) A disabled or locked out user kept a valid back-office cookie and got fresh tokens | Oct 6, shipped in 17.8 and 18.3 |  |
| [#24514](https://github.com/umbraco/Umbraco-CMS/pull/24514) Delivery API returned create and update dates on SQLite with no UTC marker | Nov 9 |  |
| [#24515](https://github.com/umbraco/Umbraco-CMS/pull/24515) Saving rich text cleared the media path from every image attribute, not just `src` | Nov 9 |  |
| [#24516](https://github.com/umbraco/Umbraco-CMS/pull/24516) On a load-balanced site the security stamp check read a user from a stale cache | Nov 16 |  |
| [#23968](https://github.com/umbraco/Umbraco-CMS/pull/23968) Sites with their own OpenIddict endpoints had those requests skipped. Adds `OpenIddictAdditionalPathsOptions` | Nov 24, for 17.10 |  |
| **Testcontainers for .NET** | | |
| [#1731](https://github.com/testcontainers/testcontainers-dotnet/pull/1731) MongoDB replica set init was not idempotent under reuse | Aug 11 |  |
| [#1735](https://github.com/testcontainers/testcontainers-dotnet/pull/1735) MongoDB readiness check counted log lines instead of probing the server | Aug 11 |  |
| [#1736](https://github.com/testcontainers/testcontainers-dotnet/pull/1736) A reused Couchbase container stalled configuring a cluster that was already configured | Aug 28 |  |
| [#1772](https://github.com/testcontainers/testcontainers-dotnet/pull/1772) Confluent Platform 8.x exited on a trailing comma in the advertised listeners | Sep 25 |  |
| [#1775](https://github.com/testcontainers/testcontainers-dotnet/pull/1775) Confluent Platform 8.x still defaulted to ZooKeeper, which 8.x removed | Sep 27 |  |
| [#1770](https://github.com/testcontainers/testcontainers-dotnet/pull/1770) Docs. How builder configurations combine, so a startup callback stops silently replacing a module's | Sep 27 |  |
| [#1816](https://github.com/testcontainers/testcontainers-dotnet/pull/1816) `WithEnvironment` overload that can replace the variables a module set | Nov 27 |  |
| **Marten** | | |
| [#5202](https://github.com/JasperFx/marten/pull/5202) Cursor-paged endpoints published no response schema | Aug 11, shipped in 9.23.0 |  |
| [#5215](https://github.com/JasperFx/marten/pull/5215) `HardDeleteWhere` could not remove already soft-deleted rows | Aug 11, shipped in 9.23.0 | [marten-5215](./marten-5215) |
| [#5240](https://github.com/JasperFx/marten/pull/5240) Store-level `CompactStreamAsync` threw `NullReferenceException` | Aug 16 |  |
| [#5289](https://github.com/JasperFx/marten/pull/5289) The parameterised `MatchesJsonPath` overload threw on every call | Aug 26 |  |
| [#5467](https://github.com/JasperFx/marten/pull/5467) pgvector docs still described a recall cap the library had removed | Sep 21 |  |
| **JasperFx core** | | |
| [#670](https://github.com/JasperFx/jasperfx/pull/670) The event loader claimed a ceiling it never scanned, so a skipped batch could lose events | Aug 17 |  |

### Reported, then fixed by the maintainers

| Report | Fixed in |
|---|---|
| [marten#5222](https://github.com/JasperFx/marten/issues/5222) an audit reported a check as passing that it never ran | [#5231](https://github.com/JasperFx/marten/pull/5231) |
| [marten#5234](https://github.com/JasperFx/marten/issues/5234) event masking and stream compaction wrote across tenants | [#5236](https://github.com/JasperFx/marten/pull/5236) |
| [marten#5239](https://github.com/JasperFx/marten/issues/5239) a projection's event loader skipped events for good | [#5242](https://github.com/JasperFx/marten/pull/5242), then [jasperfx#670](https://github.com/JasperFx/jasperfx/pull/670) at the source |
| [marten#5501](https://github.com/JasperFx/marten/issues/5501) the skip-ahead loader reported a floor above the one requested | [#5506](https://github.com/JasperFx/marten/pull/5506), 9.39.1 |
| [marten#5502](https://github.com/JasperFx/marten/issues/5502) only the first progress write in a batch had its row count checked | [#5507](https://github.com/JasperFx/marten/pull/5507), 9.39.1 |
| [umbraco#23598](https://github.com/umbraco/Umbraco-CMS/issues/23598) the Delivery API's subscriber guard could never match | [#23801](https://github.com/umbraco/Umbraco-CMS/pull/23801), 17.8 and 18.3 |
| [testcontainers#1732](https://github.com/testcontainers/testcontainers-dotnet/issues/1732) MongoDB readiness either hung or reported ready too early | [#1735](https://github.com/testcontainers/testcontainers-dotnet/pull/1735) |
| [testcontainers#1773](https://github.com/testcontainers/testcontainers-dotnet/issues/1773) Kafka could not start Confluent 8.x images | [#1775](https://github.com/testcontainers/testcontainers-dotnet/pull/1775) |

### Open right now

| Item | What it is |
|---|---|
| [Umbraco.UI#1568](https://github.com/umbraco/Umbraco.UI/pull/1568) | PR. `uui-tab` sets `aria-selected` on the active tab, for [#1565](https://github.com/umbraco/Umbraco.UI/issues/1565) |
| [Umbraco.UI#1569](https://github.com/umbraco/Umbraco.UI/issues/1569) | Issue. The tab group's More dropdown doesn't follow `active` when it's set from code |
| [testcontainers#1815](https://github.com/testcontainers/testcontainers-dotnet/pull/1815) | PR. Resolve the default Docker endpoint when a resource is created |

Only marten#5215 has a runnable reproduction in this repo so far. The rest link to the pull request, which carries its own tests.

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
