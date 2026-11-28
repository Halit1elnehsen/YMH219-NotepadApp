namespace YMH219_NotepadApp;

public sealed class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "Yeni not";
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = "Kişisel";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
