using Exercises.Classes;

// 1. Create 3 documents and add tags.
var invoice = new Document("March invoice", DocumentType.Invoice);
invoice.AddTag("Tax");
invoice.AddTag(" tax ");   // same tag after cleaning, so it is ignored
invoice.AddTag("2026");

var contract = new Document("Office rent contract", DocumentType.Contract);
contract.AddTag("Legal");

var report = new Document("  Q4 report  ", DocumentType.Report);   // spaces are removed
report.AddTag("Finance");
report.AddTag("Q4");

foreach (var document in new[] { invoice, contract, report })
{
    Console.WriteLine($"{document.Type,-8} | {document.Title,-22} | tags: {string.Join(", ", document.Tags)}");
}

// 2. Bad data gives a clear error, not a crash.
Console.WriteLine();
TryRun("Empty title", () => new Document("   ", DocumentType.Report));
TryRun("Title too long", () => new Document(new string('x', 201), DocumentType.Report));
TryRun("Eleventh tag", () =>
{
    var full = new Document("Many tags", DocumentType.Report);
    for (var i = 1; i <= 11; i++)
        full.AddTag($"tag{i}");
});

// 3. Records are compared by value.
Console.WriteLine();
var summary1 = invoice.ToSummary();
var summary2 = invoice.ToSummary();
Console.WriteLine($"Two summaries of the same document are equal: {summary1 == summary2}");
Console.WriteLine(summary1);

// A local function: a small helper that only Program.cs can use.
static void TryRun(string name, Action action)
{
    try
    {
        action();
        Console.WriteLine($"{name}: no error (unexpected)");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"{name}: {ex.Message}");
    }
}
