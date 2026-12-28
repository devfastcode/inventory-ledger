using System.Text.Json;

namespace InventoryLedger;

public record StockEvent(string Id, string Sku, string Warehouse, int Delta, string ExternalId, DateTimeOffset At);
public record StockChange(string Sku, string Warehouse, int Delta, string ExternalId);

public sealed class Ledger
{
    private readonly string _file;
    private readonly List<StockEvent> _events;
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private Ledger(string file, List<StockEvent> events) { _file = file; _events = events; }

    public static Ledger Load(string file)
    {
        var events = File.Exists(file)
            ? JsonSerializer.Deserialize<List<StockEvent>>(File.ReadAllText(file)) ?? throw new InvalidDataException("Invalid ledger file")
            : new List<StockEvent>();
        return new Ledger(file, events);
    }

    public int Balance(string sku, string warehouse) => _events.Where(e => e.Sku == sku && e.Warehouse == warehouse).Sum(e => e.Delta);

    public IReadOnlyList<StockEvent> History(string sku) => _events.Where(e => e.Sku == sku).ToList();

    public bool Receive(string sku, string warehouse, int quantity, string externalId)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        return Apply([new StockChange(sku, warehouse, quantity, externalId)]);
    }

    public bool Ship(string sku, string warehouse, int quantity, string externalId)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        return Apply([new StockChange(sku, warehouse, -quantity, externalId)]);
    }

    public bool Transfer(string sku, string from, string to, int quantity, string externalId)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (from == to) throw new ArgumentException("Source and destination must differ");
        return Apply([
            new StockChange(sku, from, -quantity, externalId + ":out"),
            new StockChange(sku, to, quantity, externalId + ":in")
        ]);
    }

    public bool Apply(IReadOnlyList<StockChange> changes)
    {
        if (changes.Count == 0) throw new ArgumentException("At least one change is required");
        if (changes.Any(c => string.IsNullOrWhiteSpace(c.Sku) || string.IsNullOrWhiteSpace(c.Warehouse) || string.IsNullOrWhiteSpace(c.ExternalId) || c.Delta == 0))
            throw new ArgumentException("Each change needs SKU, warehouse, external ID, and a nonzero delta");
        if (changes.Select(c => c.ExternalId).Distinct().Count() != changes.Count) throw new ArgumentException("External IDs must be unique");
        var existing = changes.Count(c => _events.Any(e => e.ExternalId == c.ExternalId));
        if (existing == changes.Count) return false;
        if (existing > 0) throw new InvalidOperationException("Transaction is only partially present");

        var next = new List<StockEvent>(_events);
        foreach (var change in changes)
        {
            var balance = next.Where(e => e.Sku == change.Sku && e.Warehouse == change.Warehouse).Sum(e => e.Delta);
            if (balance + change.Delta < 0) throw new InvalidOperationException($"Insufficient stock for {change.Sku} at {change.Warehouse}");
            next.Add(new StockEvent(Guid.NewGuid().ToString("N"), change.Sku, change.Warehouse, change.Delta, change.ExternalId, DateTimeOffset.UtcNow));
        }
        var directory = Path.GetDirectoryName(Path.GetFullPath(_file))!;
        Directory.CreateDirectory(directory);
        var temp = _file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(next, Options));
        File.Move(temp, _file, true);
        _events.Clear();
        _events.AddRange(next);
        return true;
    }
}
