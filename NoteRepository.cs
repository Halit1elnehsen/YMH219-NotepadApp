using System.Text;
using System.Text.Json;

namespace YMH219_NotepadApp;

public sealed class NoteRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    public string StoragePath { get; }

    public NoteRepository(string? storagePath = null)
    {
        StoragePath = storagePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "YMH219", "NotepadApp", "notes.json");
    }

    public NoteLoadResult Load()
    {
        if (!File.Exists(StoragePath))
            return new([], "Henüz kayıt dosyası yok. İlk notunuz otomatik kaydedilecek.", false);

        try
        {
            var notes = JsonSerializer.Deserialize<List<Note>>(File.ReadAllText(StoragePath, Encoding.UTF8), JsonOptions) ?? [];
            return new(notes, $"{notes.Count} not geri yüklendi.", false);
        }
        catch (JsonException ex)
        {
            var backup = StoragePath + $".bozuk-{DateTime.Now:yyyyMMdd-HHmmss}";
            try { File.Move(StoragePath, backup); }
            catch (Exception moveError) when (moveError is IOException or UnauthorizedAccessException) { backup = "yedek oluşturulamadı"; }
            return new([], $"Not dosyası okunamadı; temiz bir listeyle açıldı. Bozuk dosya: {backup}. Ayrıntı: {ex.Message}", true);
        }
        catch (IOException ex)
        {
            return new([], $"Not dosyasına erişilemedi. Dosya iznini ve diski kontrol edin. Ayrıntı: {ex.Message}", true);
        }
        catch (UnauthorizedAccessException ex)
        {
            return new([], $"Not dosyası için erişim izni yok. Ayrıntı: {ex.Message}", true);
        }
    }

    public void Save(IReadOnlyCollection<Note> notes)
    {
        var folder = Path.GetDirectoryName(StoragePath) ?? throw new IOException("Kayıt klasörü belirlenemedi.");
        Directory.CreateDirectory(folder);
        var temporaryPath = StoragePath + ".tmp";
        try
        {
            var json = JsonSerializer.Serialize(notes, JsonOptions);
            File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));
            File.Move(temporaryPath, StoragePath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    public void ExportText(Note note, string filePath)
    {
        var text = $"{note.Title}{Environment.NewLine}" +
                   $"Kategori: {note.Category}{Environment.NewLine}" +
                   $"Oluşturuldu: {note.CreatedAt:dd.MM.yyyy HH:mm}{Environment.NewLine}" +
                   $"Düzenlendi: {note.UpdatedAt:dd.MM.yyyy HH:mm}{Environment.NewLine}" +
                   $"{new string('-', 48)}{Environment.NewLine}{Environment.NewLine}" +
                   note.Content;
        File.WriteAllText(filePath, text, new UTF8Encoding(true));
    }
}

public sealed record NoteLoadResult(IReadOnlyList<Note> Notes, string Message, bool IsError);
