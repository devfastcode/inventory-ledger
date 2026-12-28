# Inventory Ledger

A .NET inventory ledger for receiving, shipping, and transferring stock between warehouses. Each command records an immutable event with an external ID for idempotent retries. Transfers are saved as one atomic transaction, and no operation can produce negative stock.

Build with .NET 10, then run:

```sh
dotnet run -- inventory.json receive SKU-1 east 20 receipt-001
dotnet run -- inventory.json transfer SKU-1 east west 5 move-001
dotnet run -- inventory.json balance SKU-1 west
dotnet run -- inventory.json history SKU-1
dotnet run -- inventory.json low-stock 6
dotnet run -- inventory.json export stock.csv
dotnet run -- self-test
```

The JSON ledger is suitable for a single process. A multi-user deployment should use a transactional database with unique constraints on external IDs and locking around balance checks.

The low-stock report lists SKU and warehouse pairs below a chosen quantity. CSV export provides a sorted inventory snapshot and escapes spreadsheet formulas in text fields.
