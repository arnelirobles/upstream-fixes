# marten#5215 verification

`Program.cs` is the whole reproduction. See the [root README](../README.md) for the bug,
the cause and the measured output.

Run it twice, changing only the package version:

```bash
dotnet new console -o before && cd before
dotnet add package Marten --version 9.22.6
cp ../Program.cs Program.cs && dotnet run

dotnet new console -o ../after && cd ../after
dotnet add package Marten --version 9.23.0
cp ../Program.cs Program.cs && dotnet run
```

Needs Postgres on `localhost:5432` (`marten_testing` / `postgres` / `postgres`). Adjust the
connection string at the top of `Program.cs` otherwise.

Expected: 9.22.6 leaves one row behind, 9.23.0 leaves none. Neither run throws.
