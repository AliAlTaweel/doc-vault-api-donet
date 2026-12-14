namespace Exercises.Classes;

public class Document
{
    public const int MaxTitleLength = 200;
    public const int MaxTags = 10;

    // Private list: only this class can add to it.
    private readonly List<string> _tags = new();

    public Guid Id { get; }
    public string Title { get; private set; }
    public DocumentType Type { get; }
    public IReadOnlyList<string> Tags => _tags.AsReadOnly();
    public DateTimeOffset CreatedAt { get; }

    public Document(string title, DocumentType type)
    {
        Title = CheckTitle(title);
        Type = type;
        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Rename(string newTitle)
    {
        Title = CheckTitle(newTitle);
    }

    public void AddTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            throw new ArgumentException("Tag cannot be empty.", nameof(tag));

        var cleanTag = tag.Trim().ToLowerInvariant();

        // A duplicate is not an error. We just do nothing.
        if (_tags.Contains(cleanTag))
            return;

        if (_tags.Count >= MaxTags)
            throw new ArgumentException($"A document can have at most {MaxTags} tags.", nameof(tag));

        _tags.Add(cleanTag);
    }

    public DocumentSummary ToSummary() => new(Id, Title, Type);

    // static: this method does not use any data of one document.
    private static string CheckTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title is required.", nameof(title));

        var cleanTitle = title.Trim();

        if (cleanTitle.Length > MaxTitleLength)
            throw new ArgumentException($"Title can be at most {MaxTitleLength} characters.", nameof(title));

        return cleanTitle;
    }
}
