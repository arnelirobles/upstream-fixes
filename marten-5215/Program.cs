using Marten;
using Npgsql;

// Does HardDeleteWhere remove a row that is already soft-deleted?
//
// marten#5215, shipped in 9.23.0. Run this against 9.22.6 and 9.23.0 and compare.
// The point of the bug is that nothing errors either way: the purge returns cleanly,
// so the only way to see it is to count what is left in the table.

const string ConnectionString =
    "Host=localhost;Port=5432;Database=marten_testing;Username=postgres;password=postgres";

// One schema per version so the two runs cannot see each other's rows.
var schema = "verify_" + typeof(IDocumentStore).Assembly.GetName().Version!.ToString().Replace('.', '_');
var martenVersion = typeof(IDocumentStore).Assembly.GetName().Version;

Console.WriteLine($"Marten {martenVersion}   schema {schema}");

await using var store = DocumentStore.For(opts =>
{
    opts.Connection(ConnectionString);
    opts.DatabaseSchemaName = schema;
    opts.Schema.For<Invoice>().SoftDeleted();
});

await store.Advanced.Clean.DeleteAllDocumentsAsync();

// Two invoices that both match the purge predicate. One is soft-deleted first, which is
// the situation a retention sweep actually runs into: rows deleted weeks ago, now due
// for physical removal.
await using (var session = store.LightweightSession())
{
    session.Store(new Invoice { Id = "already-soft-deleted", Region = "north" });
    session.Store(new Invoice { Id = "still-live", Region = "north" });
    await session.SaveChangesAsync();
}

await using (var session = store.LightweightSession())
{
    session.Delete(new Invoice { Id = "already-soft-deleted" });
    await session.SaveChangesAsync();
}

Console.WriteLine($"  before purge, rows in table: {await CountRows()}   (1 soft-deleted, 1 live)");

// The retention sweep. No exception, no return value, nothing to check.
await using (var session = store.LightweightSession())
{
    session.HardDeleteWhere<Invoice>(x => x.Region == "north");
    await session.SaveChangesAsync();
}

var remaining = await CountRows();
Console.WriteLine($"  after  purge, rows in table: {remaining}");

Console.WriteLine(remaining == 0
    ? "  RESULT: both rows removed. HardDeleteWhere reached the soft-deleted row."
    : $"  RESULT: {remaining} row(s) survived the purge. The soft-deleted row was skipped.");

async Task<long> CountRows()
{
    await using var conn = new NpgsqlConnection(ConnectionString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand($"select count(*) from {schema}.mt_doc_invoice", conn);
    return (long)(await cmd.ExecuteScalarAsync())!;
}

public class Invoice
{
    public string Id { get; set; } = null!;
    public string Region { get; set; } = null!;
}
