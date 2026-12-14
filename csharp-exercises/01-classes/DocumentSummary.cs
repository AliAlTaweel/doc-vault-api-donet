namespace Exercises.Classes;

// A record: a small data type that is compared by value, not by reference.
public record DocumentSummary(Guid Id, string Title, DocumentType Type);
