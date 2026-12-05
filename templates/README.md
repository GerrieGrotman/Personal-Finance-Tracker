# Templates

```bash
dotnet new install templates/finance-slice
dotnet new finance-slice --module Ledger --name CloseAccount --kind command
dotnet new finance-slice --module Ledger --name ListCards --kind query
dotnet new finance-slice --module Categorisation --name OnTransactionsRecorded --kind event
```

Run the command from the repo root so the files land in the existing projects. The generated test throws until the slice is implemented. Then:

```bash
dotnet run --project tools/SpecCheck -- --fix-index
```
