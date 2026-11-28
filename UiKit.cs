using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace YMH219_NotepadApp;

internal sealed class PaperCard : Panel
{
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 15;

    public PaperCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Padding = new Padding(16);
        BackColor = Color.White;
    }

    protected override void OnPaintBackground(PaintEventArgs e) =>
        e.Graphics.Clear(Parent?.BackColor ?? SystemColors.Control);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var bounds = new Rectangle(3, 3, Math.Max(1, Width - 7), Math.Max(1, Height - 8));
        for (var i = 3; i >= 1; i--)
        {
            using var shadow = new SolidBrush(Color.FromArgb(8 + i * 3, 27, 39, 48));
            using var shadowPath = Round(new Rectangle(bounds.X, bounds.Y + i, bounds.Width, bounds.Height), CornerRadius);
            g.FillPath(shadow, shadowPath);
        }
        using var fill = new SolidBrush(BackColor);
        using var shape = Round(bounds, CornerRadius);
        g.FillPath(fill, shape);
        using var border = new Pen(Color.FromArgb(224, 226, 221));
        g.DrawPath(border, shape);
        base.OnPaint(e);
    }

    private static GraphicsPath Round(Rectangle rect, int radius)
    {
        var r = Math.Clamp(radius, 1, Math.Min(rect.Width, rect.Height) / 2);
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, r * 2, r * 2, 180, 90);
        path.AddArc(rect.Right - r * 2, rect.Y, r * 2, r * 2, 270, 90);
        path.AddArc(rect.Right - r * 2, rect.Bottom - r * 2, r * 2, r * 2, 0, 90);
        path.AddArc(rect.X, rect.Bottom - r * 2, r * 2, r * 2, 90, 90);
        path.CloseFigure();
        return path;
    }
}

internal sealed class PaperButton : Button
{
    private bool _hover;
    private bool _pressed;

    public PaperButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
        Height = 42;
        Font = new Font("Segoe UI", 9, FontStyle.Bold);
        AccessibleRole = AccessibleRole.PushButton;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var rect = new Rectangle(1, 1 + (_pressed ? 1 : 0), Math.Max(1, Width - 3), Math.Max(1, Height - 5));
        if (!_pressed)
        {
            using var shadow = new SolidBrush(Color.FromArgb(35, 27, 39, 48));
            using var shadowPath = Shape(new Rectangle(rect.X, rect.Y + 3, rect.Width, rect.Height));
            g.FillPath(shadow, shadowPath);
        }
        var baseColor = Enabled ? BackColor : Color.FromArgb(214, 215, 211);
        using (var fill = new LinearGradientBrush(rect, _hover ? ControlPaint.Light(baseColor, .12f) : ControlPaint.Light(baseColor, .05f), baseColor, LinearGradientMode.Vertical))
        using (var shape = Shape(rect))
        {
            g.FillPath(fill, shape);
            using var edge = new Pen(Color.FromArgb(50, 255, 255, 255));
            g.DrawPath(edge, shape);
        }
        TextRenderer.DrawText(g, Text, Font, rect, Enabled ? ForeColor : Color.FromArgb(119, 122, 118),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues)
        {
            using var focus = new Pen(Color.FromArgb(230, 35, 47, 57), 2) { DashStyle = DashStyle.Dot };
            using var focusShape = Shape(Rectangle.Inflate(rect, -5, -5));
            g.DrawPath(focus, focusShape);
        }
    }

    private static GraphicsPath Shape(Rectangle rect)
    {
        var r = Math.Clamp(10, 1, Math.Min(rect.Width, rect.Height) / 2);
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, r * 2, r * 2, 180, 90);
        path.AddArc(rect.Right - r * 2, rect.Y, r * 2, r * 2, 270, 90);
        path.AddArc(rect.Right - r * 2, rect.Bottom - r * 2, r * 2, r * 2, 0, 90);
        path.AddArc(rect.X, rect.Bottom - r * 2, r * 2, r * 2, 90, 90);
        path.CloseFigure();
        return path;
    }
}
