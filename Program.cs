using InventoryLedger;

try
{
    if (args.Length == 1 && args[0] == "self-test") { SelfTest.Run(); return; }
    if (args.Length < 2) throw new ArgumentException("Usage: <ledger-file> receive|ship|transfer|balance|history ...");
    var ledger = Ledger.Load(args[0]);
    var command = args[1];
    switch (command)
    {
        case "receive" when args.Length == 6:
            Console.WriteLine(ledger.Receive(args[2], args[3], int.Parse(args[4]), args[5]) ? "recorded" : "already recorded");
            break;
        case "ship" when args.Length == 6:
            Console.WriteLine(ledger.Ship(args[2], args[3], int.Parse(args[4]), args[5]) ? "recorded" : "already recorded");
            break;
        case "transfer" when args.Length == 7:
            Console.WriteLine(ledger.Transfer(args[2], args[3], args[4], int.Parse(args[5]), args[6]) ? "recorded" : "already recorded");
            break;
        case "balance" when args.Length == 4:
            Console.WriteLine(ledger.Balance(args[2], args[3]));
            break;
        case "history" when args.Length == 3:
            foreach (var item in ledger.History(args[2])) Console.WriteLine($"{item.At:O} {item.Warehouse} {item.Delta:+#;-#;0} {item.ExternalId}");
            break;
        case "low-stock" when args.Length == 3:
            foreach (var item in ledger.LowStock(int.Parse(args[2]))) Console.WriteLine($"{item.Sku} {item.Warehouse} {item.Quantity}");
            break;
        case "export" when args.Length == 3:
            File.WriteAllText(args[2], ledger.ExportCsv());
            Console.WriteLine("exported");
            break;
        default: throw new ArgumentException("Invalid command or argument count");
    }
}
catch (Exception error)
{
    Console.Error.WriteLine(error.Message);
    Environment.ExitCode = 1;
}

static class SelfTest
{
    public static void Run()
    {
        var file = Path.Combine(Path.GetTempPath(), "inventory-ledger-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var ledger = Ledger.Load(file);
            Check(ledger.Receive("SKU-1", "east", 10, "order-1"), "receive");
            Check(!ledger.Receive("SKU-1", "east", 10, "order-1"), "idempotency");
            Check(ledger.Transfer("SKU-1", "east", "west", 4, "move-1"), "transfer");
            Check(ledger.Balance("SKU-1", "east") == 6, "source balance");
            Check(Ledger.Load(file).Balance("SKU-1", "west") == 4, "persisted destination");
            Check(ledger.LowStock(5).Single().Warehouse == "west", "low stock report");
            Check(ledger.ExportCsv().Contains("\"SKU-1\",\"east\",6"), "CSV export");
            try { ledger.Ship("SKU-1", "east", 7, "order-2"); throw new Exception("oversell was accepted"); }
            catch (InvalidOperationException) { }
            Check(ledger.Balance("SKU-1", "east") == 6, "failed transaction unchanged");
            Console.WriteLine("All inventory checks passed");
        }
        finally { if (File.Exists(file)) File.Delete(file); }
    }

    private static void Check(bool condition, string name) { if (!condition) throw new Exception($"Failed: {name}"); }
}
