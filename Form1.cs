using System.Drawing.Drawing2D;
using System.Text.Json;

namespace YMH219_NotepadApp;

public partial class Form1 : Form
{
    private readonly List<Note> _notes = [];
    private readonly NoteRepository _repository;
    private readonly System.Windows.Forms.Timer _autosave = new() { Interval = 650 };
    private TextBox _search = null!, _title = null!;
    private RichTextBox _content = null!;
    private ComboBox _category = null!;
    private ListBox _noteList = null!;
    private Label _status = null!, _dateInfo = null!, _noteCount = null!, _metrics = null!;
    private PaperButton _delete = null!, _export = null!;
    private Note? _selectedNote;
    private bool _loading;

    public Form1() : this(new NoteRepository()) { }

    public Form1(NoteRepository repository)
    {
        _repository = repository;
        InitializeComponent();
        BuildInterface();
        _autosave.Tick += (_, _) => SaveCurrentNote();
        var loaded = _repository.Load();
        _notes.AddRange(loaded.Notes);
        RefreshNoteList(_notes.OrderByDescending(n => n.UpdatedAt).FirstOrDefault()?.Id);
        if (_noteList.SelectedItem is Note first) LoadNote(first);
        if (loaded.IsError) SetStatus(loaded.Message, true);
        else if (_notes.Count == 0) SetStatus(loaded.Message);
        FormClosing += (_, _) =>
        {
            _autosave.Stop();
            SaveCurrentNote();
            _autosave.Dispose();
        };
    }

    private void BuildInterface()
    {
        Text = "Not Defteri — YMH219";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(930, 650);
        ClientSize = new Size(1240, 820);
        BackColor = Color.FromArgb(237, 237, 230);
        Font = new Font("Segoe UI", 9.5f);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 2, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(29, 43, 57), Padding = new Padding(18) };
        root.Controls.Add(sidebar, 0, 0);
        var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, BackColor = Color.Transparent };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        sidebar.Controls.Add(left);

        var brand = new Panel { Dock = DockStyle.Fill };
        brand.Controls.Add(new NoteEmblem { Location = new Point(0, 8) });
        brand.Controls.Add(new Label { Text = "Not Defteri", Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Color.FromArgb(249, 247, 238), AutoSize = true, Location = new Point(58, 5) });
        brand.Controls.Add(new Label { Text = "Notların, düzenli ve güvende.", Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(181, 194, 199), AutoSize = true, Location = new Point(61, 43) });
        left.Controls.Add(brand, 0, 0);

        left.Controls.Add(new Label { Text = "NOTLARINDA ARA", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(199, 209, 207), Font = new Font("Segoe UI", 8, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        _search = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10), PlaceholderText = "Başlık, içerik veya kategori", BackColor = Color.FromArgb(241, 244, 239), BorderStyle = BorderStyle.FixedSingle, AccessibleName = "Notlarda ara" };
        _search.TextChanged += (_, _) =>
        {
            RefreshNoteList(null);
            if (_noteList.Items.Count > 0 && _noteList.Items[0] is Note firstMatch) LoadNote(firstMatch);
            else if (_search.Text.Length > 0) ClearEditor();
        };
        left.Controls.Add(_search, 0, 2);

        var add = new PaperButton { Text = "+   Yeni not", Dock = DockStyle.Fill, BackColor = Color.FromArgb(228, 187, 100), ForeColor = Color.FromArgb(48, 51, 48), Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = new Padding(0, 7, 0, 0) };
        add.Click += (_, _) => CreateNote();
        left.Controls.Add(add, 0, 3);

        var listPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(29, 43, 57), Padding = new Padding(0, 10, 0, 0) };
        _noteList = new ListBox { Dock = DockStyle.Fill, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 80, BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(29, 43, 57), ForeColor = Color.White, IntegralHeight = false, HorizontalScrollbar = false, AccessibleName = "Not listesi" };
        _noteList.DrawItem += DrawNoteItem;
        _noteList.SelectedIndexChanged += (_, _) => { if (!_loading && _noteList.SelectedItem is Note note) LoadNote(note); };
        listPanel.Controls.Add(_noteList);
        left.Controls.Add(listPanel, 0, 4);

        var sidebarFoot = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        _noteCount = new Label { Text = "0 not", ForeColor = Color.FromArgb(239, 205, 133), Font = new Font("Segoe UI", 9, FontStyle.Bold), Dock = DockStyle.Top, Height = 24 };
        sidebarFoot.Controls.Add(_noteCount);
        sidebarFoot.Controls.Add(new Label { Text = "Otomatik kayıt açık\nNotlar bu bilgisayarda tutulur.", ForeColor = Color.FromArgb(181, 194, 199), Font = new Font("Segoe UI", 8.5f), Dock = DockStyle.Bottom, Height = 38 });
        left.Controls.Add(sidebarFoot, 0, 5);

        var main = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 10, 2, 2), ColumnCount = 1, RowCount = 4 };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.Controls.Add(main, 1, 0);

        var header = new Panel { Dock = DockStyle.Fill };
        header.Controls.Add(new Label { Text = "Çalışma alanı", Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Color.FromArgb(39, 52, 60), AutoSize = true, Location = new Point(0, 0) });
        header.Controls.Add(new Label { Text = "Düşüncelerini yaz, ara ve dışa aktar.", Font = new Font("Segoe UI", 9), ForeColor = Color.FromArgb(104, 113, 112), AutoSize = true, Location = new Point(3, 38) });
        _export = new PaperButton { Text = "Dışa aktar", Width = 126, Height = 42, BackColor = Color.FromArgb(38, 112, 103), ForeColor = Color.White, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(700, 10) };
        _export.Click += (_, _) => ExportCurrentNote();
        header.Controls.Add(_export);
        header.Resize += (_, _) => _export.Left = header.ClientSize.Width - _export.Width - 2;
        main.Controls.Add(header, 0, 0);

        var metadata = new Panel { Dock = DockStyle.Fill };
        metadata.Controls.Add(new Label { Text = "BAŞLIK", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Color.FromArgb(101, 111, 108), AutoSize = true, Location = new Point(0, 1) });
        _title = new TextBox { Font = new Font("Segoe UI", 16, FontStyle.Bold), BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(237, 237, 230), ForeColor = Color.FromArgb(38, 50, 57), Location = new Point(0, 23), Width = 500, Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right, PlaceholderText = "Not başlığı" };
        _title.TextChanged += (_, _) => ScheduleSave();
        metadata.Controls.Add(_title);
        _delete = new PaperButton { Text = "Sil", Width = 76, Height = 38, BackColor = Color.FromArgb(230, 222, 213), ForeColor = Color.FromArgb(116, 63, 55), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(740, 22) };
        _delete.Enabled = false;
        _export.Enabled = false;
        _delete.Click += (_, _) => DeleteCurrentNote();
        metadata.Controls.Add(_delete);
        metadata.Resize += (_, _) => { _delete.Left = metadata.ClientSize.Width - _delete.Width; _title.Width = Math.Max(180, _delete.Left - _title.Left - 22); };
        main.Controls.Add(metadata, 0, 1);

        var editorCard = new PaperCard { Dock = DockStyle.Fill, BackColor = Color.FromArgb(255, 254, 249), Padding = new Padding(20), CornerRadius = 16 };
        var editorLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Color.Transparent };
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        editorCard.Controls.Add(editorLayout);

        var categoryRow = new Panel { Dock = DockStyle.Fill };
        categoryRow.Controls.Add(new Label { Text = "KATEGORİ", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Color.FromArgb(104, 112, 105), AutoSize = true, Location = new Point(0, 9) });
        _category = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 9), BackColor = Color.FromArgb(248, 248, 242), ForeColor = Color.FromArgb(54, 66, 62), Location = new Point(78, 3), Width = 190, Height = 30, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems, AccessibleName = "Not kategorisi" };
        _category.Items.AddRange(["Kişisel", "Ders", "Fikir", "İş"]);
        _category.TextChanged += (_, _) => ScheduleSave();
        categoryRow.Controls.Add(_category);
        _dateInfo = new Label { Text = "Oluşturma ve düzenleme tarihi burada görünür.", Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(112, 117, 109), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(430, 9) };
        categoryRow.Controls.Add(_dateInfo);
        categoryRow.Resize += (_, _) => _dateInfo.Left = Math.Max(290, categoryRow.ClientSize.Width - _dateInfo.Width - 2);
        editorLayout.Controls.Add(categoryRow, 0, 0);
        editorLayout.Controls.Add(new Label { Text = "NOT İÇERİĞİ", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Color.FromArgb(104, 112, 105), TextAlign = ContentAlignment.MiddleLeft }, 0, 1);

        _content = new RichTextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(255, 254, 249), ForeColor = Color.FromArgb(45, 54, 54), Font = new Font("Segoe UI", 11), DetectUrls = true, WordWrap = true, AcceptsTab = true, AccessibleName = "Not içeriği", Text = string.Empty };
        _content.TextChanged += (_, _) => { UpdateMetrics(); ScheduleSave(); };
        editorLayout.Controls.Add(_content, 0, 2);
        _status = new Label { Text = "Hazır", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(77, 115, 101), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        editorLayout.Controls.Add(_status, 0, 3);
        _metrics = new Label { Text = "0 kelime  ·  0 karakter  ·  ~1 dk okuma", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8), ForeColor = Color.FromArgb(134, 126, 106), TextAlign = ContentAlignment.MiddleLeft };
        editorLayout.Controls.Add(_metrics, 0, 4);
        main.Controls.Add(editorCard, 0, 2);

        var footer = new Label { Text = "Kaydetmek için beklemenize gerek yok · Değişiklikler kısa süre içinde otomatik saklanır.", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8), ForeColor = Color.FromArgb(107, 115, 107), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        main.Controls.Add(footer, 0, 3);
    }

    private void CreateNote()
    {
        if (!string.IsNullOrEmpty(_search.Text)) _search.Clear();
        _autosave.Stop();
        SaveCurrentNote();
        var note = new Note { Title = "Yeni not", Category = "Kişisel", CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now };
        _notes.Add(note);
        _selectedNote = note;
        RefreshNoteList(note.Id);
        LoadNote(note);
        _title.Focus();
        _title.SelectAll();
        PersistAll("Yeni not oluşturuldu ve yerel olarak kaydedildi.");
    }

    private void LoadNote(Note note)
    {
        _loading = true;
        _selectedNote = note;
        _title.Text = note.Title;
        _content.Text = note.Content;
        UpdateMetrics();
        _category.Text = note.Category;
        _dateInfo.Text = $"Oluşturuldu {note.CreatedAt:dd.MM.yyyy}  ·  Düzenlendi {note.UpdatedAt:dd.MM.yyyy HH:mm}";
        _delete.Enabled = true;
        _export.Enabled = true;
        _loading = false;
        SetStatus($"Açık · {note.Title}");
    }

    private void ScheduleSave()
    {
        if (_loading || _selectedNote is null) return;
        _status.Text = "Değişiklikler kaydediliyor…";
        _status.ForeColor = Color.FromArgb(160, 115, 47);
        _autosave.Stop();
        _autosave.Start();
    }

    private void SaveCurrentNote()
    {
        _autosave.Stop();
        if (_loading || _selectedNote is null) return;
        var title = _title.Text.Trim();
        if (string.IsNullOrWhiteSpace(title)) title = "Adsız not";
        var category = string.IsNullOrWhiteSpace(_category.Text) ? "Genel" : _category.Text.Trim();
        var content = _content.Text;
        var changed = _selectedNote.Title != title || _selectedNote.Category != category || _selectedNote.Content != content;
        if (!changed) return;

        _selectedNote.Title = title;
        _selectedNote.Category = category;
        _selectedNote.Content = content;
        _selectedNote.UpdatedAt = DateTime.Now;
        _dateInfo.Text = $"Oluşturuldu {_selectedNote.CreatedAt:dd.MM.yyyy}  ·  Düzenlendi {_selectedNote.UpdatedAt:dd.MM.yyyy HH:mm}";
        RefreshNoteList(_selectedNote.Id);
        PersistAll("Tüm değişiklikler bu bilgisayara kaydedildi.");
    }

    private void PersistAll(string successMessage)
    {
        try
        {
            _repository.Save(_notes);
            SetStatus($"Kaydedildi · {DateTime.Now:HH:mm:ss} · {successMessage}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            SetStatus($"Kayıt başarısız. {ex.Message}", true);
        }
    }

    private void DeleteCurrentNote()
    {
        if (_selectedNote is null) return;
        var answer = MessageBox.Show(this, $"‘{_selectedNote.Title}’ notu silinsin mi?", "Notu sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;
        RemoveCurrentNote();
    }

    private void RemoveCurrentNote()
    {
        if (_selectedNote is null) return;
        _notes.Remove(_selectedNote);
        _selectedNote = null;
        ClearEditor();
        RefreshNoteList(_notes.OrderByDescending(n => n.UpdatedAt).FirstOrDefault()?.Id);
        if (_noteList.SelectedItem is Note next) LoadNote(next);
        PersistAll("Not silindi.");
    }

    private void ClearEditor()
    {
        _loading = true;
        _selectedNote = null;
        _title.Clear(); _content.Clear(); _category.Text = string.Empty;
        UpdateMetrics();
        _dateInfo.Text = "Not seçilmedi.";
        _loading = false;
        _delete.Enabled = false; _export.Enabled = false;
        SetStatus("Arama sonucuna uygun not bulunamadı.");
    }

    private void ExportCurrentNote()
    {
        if (_selectedNote is null)
        {
            MessageBox.Show(this, "Dışa aktarmak için önce bir not seçin.", "Not seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        SaveCurrentNote();
        var safeName = string.Concat(_selectedNote.Title.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        using var dialog = new SaveFileDialog { Filter = "Metin dosyası (*.txt)|*.txt", DefaultExt = "txt", AddExtension = true, FileName = $"{safeName}.txt", Title = "Notu düz metin olarak dışa aktar" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _repository.ExportText(_selectedNote, dialog.FileName);
            SetStatus($"Dışa aktarıldı · {Path.GetFileName(dialog.FileName)}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Metin dosyası kaydedilemedi. Farklı bir klasör seçip yeniden deneyin.\n\n{ex.Message}", "Dışa aktarma başarısız", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RefreshNoteList(Guid? selectedId)
    {
        if (_noteList is null) return;
        var query = _search?.Text.Trim() ?? string.Empty;
        var visible = _notes.OrderByDescending(n => n.UpdatedAt)
            .Where(n => query.Length == 0 || n.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) || n.Content.Contains(query, StringComparison.CurrentCultureIgnoreCase) || n.Category.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .ToArray();
        _loading = true;
        _noteList.BeginUpdate();
        _noteList.Items.Clear();
        _noteList.Items.AddRange(visible);
        _noteList.SelectedIndex = selectedId is null ? -1 : Array.FindIndex(visible, n => n.Id == selectedId);
        _noteList.EndUpdate();
        _loading = false;
        _noteCount.Text = query.Length == 0 ? $"{_notes.Count} not" : $"{visible.Length} sonuç / {_notes.Count} not";
        _noteList.Invalidate();
    }

    private void DrawNoteItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0 || e.Index >= _noteList.Items.Count) return;
        if (_noteList.Items[e.Index] is not Note note) return;
        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var row = e.Bounds;
        using var fill = new SolidBrush(selected ? Color.FromArgb(55, 73, 88) : Color.FromArgb(29, 43, 57));
        e.Graphics.FillRectangle(fill, row);
        if (selected)
        {
            using var accent = new SolidBrush(Color.FromArgb(229, 187, 103));
            e.Graphics.FillRectangle(accent, row.X, row.Y + 10, 3, row.Height - 20);
        }
        var titleColor = Color.FromArgb(248, 247, 240);
        using var titleFont = new Font("Segoe UI", 10, FontStyle.Bold);
        using var previewFont = new Font("Segoe UI", 8.5f);
        using var metaFont = new Font("Segoe UI", 8);
        TextRenderer.DrawText(e.Graphics, note.Title, titleFont, new Rectangle(row.X + 14, row.Y + 9, row.Width - 25, 22), titleColor, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        var preview = string.IsNullOrWhiteSpace(note.Content) ? "Boş not" : note.Content.Replace("\r", " ").Replace("\n", " ");
        TextRenderer.DrawText(e.Graphics, preview, previewFont, new Rectangle(row.X + 14, row.Y + 34, row.Width - 25, 18), Color.FromArgb(190, 201, 202), TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        TextRenderer.DrawText(e.Graphics, $"{note.Category}   ·   {note.UpdatedAt:dd MMM HH:mm}", metaFont, new Rectangle(row.X + 14, row.Y + 54, row.Width - 25, 18), Color.FromArgb(232, 197, 129), TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        e.DrawFocusRectangle();
    }

    private void SetStatus(string text, bool isError = false)
    {
        if (_status is null) return;
        _status.Text = text;
        _status.ForeColor = isError ? Color.FromArgb(163, 65, 52) : Color.FromArgb(77, 115, 101);
    }

    private void UpdateMetrics()
    {
        if (_metrics is null || _content is null) return;
        var text = _content.Text;
        var words = text.Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries).Length;
        var minutes = Math.Max(1, (int)Math.Ceiling(words / 200d));
        _metrics.Text = $"{words} kelime  ·  {text.Length} karakter  ·  ~{minutes} dk okuma";
    }
}
