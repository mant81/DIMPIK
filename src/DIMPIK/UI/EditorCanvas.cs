using DIMPIK.Models;
using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace DIMPIK.UI;

public sealed partial class EditorCanvas : Control
{
    public CaptureDocument Document { get; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public AnnotationKind? Tool { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Ink { get; set; } = Color.FromArgb(37, 99, 235);
    public Color? FillColor { get; private set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float Stroke { get; set; } = 3;
    public bool Filled { get; private set; }
    public bool Dashed { get; private set; }
    public float TextSize { get; private set; } = 24;
    public bool Bold { get; private set; }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowGrid { get; set; }
    public bool IsEditingText => textEditor?.ContainsFocus == true || numberEditor?.ContainsFocus == true;
    public Annotation? Selected => Document.Annotations.Find(a => a.Id == Document.Selection);
    public event EventHandler? Edited;
    public event EventHandler? SelectionChanged;
    public event EventHandler? RegionCopyRequested;
    private PointF start;
    private Annotation? draft;
    private List<PointF>? penPoints;
    private RectangleF original;
    private float originalFontSize;
    private int handle = -1;
    private int imageHandle = -1;
    private RectangleF originalImageBounds;
    private bool imageSelected;
    private bool imageHovered;
    private bool resizingImage;
    private bool movingImage;
    private bool imageChanged;
    private bool checkpointed;
    private TextBox? textEditor;
    private Annotation? editingAnnotation;
    private bool editingNew;
    private NumericUpDown? numberEditor;
    private Annotation? editingNumber;

    public EditorCanvas(CaptureDocument document)
    {
        Document = document; DoubleBuffered = true; TabStop = true; BackColor = Color.FromArgb(241, 245, 249);
        UpdateSize();
    }
    public void UpdateSize()
    {
        FinishTextEdit();
        Size = new Size(Math.Max(1, (int)Math.Round(Document.CanvasSize.Width * Document.Zoom)), Math.Max(1, (int)Math.Round(Document.CanvasSize.Height * Document.Zoom)));
        Invalidate();
    }
    private PointF ImagePoint(Point p) => new(Numeric.Clamp(p.X / Document.Zoom, 0, Document.CanvasSize.Width), Numeric.Clamp(p.Y / Document.Zoom, 0, Document.CanvasSize.Height));
    private PointF UnclippedCanvasPoint(Point p) => new(p.X / Document.Zoom, p.Y / Document.Zoom);
    private static PointF[] Handles(RectangleF b) => [new(b.Left, b.Top), new(b.Left + b.Width / 2, b.Top), new(b.Right, b.Top), new(b.Right, b.Top + b.Height / 2), new(b.Right, b.Bottom), new(b.Left + b.Width / 2, b.Bottom), new(b.Left, b.Bottom), new(b.Left, b.Top + b.Height / 2)];
    private int HitHandle(PointF p)
    {
        if (Selected is not { } a) return -1;
        var handles = Handles(a.Bounds);
        for (int i = 0; i < handles.Length; i++)
            if (Math.Abs(handles[i].X - p.X) <= 6 / Document.Zoom && Math.Abs(handles[i].Y - p.Y) <= 6 / Document.Zoom) return i;
        return -1;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var state = e.Graphics.Save();
        e.Graphics.ScaleTransform(Document.Zoom, Document.Zoom);
        using var composed = Document.Compose(editingAnnotation);
        e.Graphics.DrawImage(composed, 0, 0, Document.CanvasSize.Width, Document.CanvasSize.Height);
        PaintImageBounds(e.Graphics, false);
        draft?.Draw(e.Graphics);
        if (draft?.EffectKind != null)
        {
            using var effectOutline = new Pen(Color.FromArgb(37, 99, 235), 1 / Document.Zoom) { DashStyle = DashStyle.Dash };
            e.Graphics.DrawRectangle(effectOutline, draft.Bounds.X, draft.Bounds.Y, draft.Bounds.Width, draft.Bounds.Height);
        }
        if (ShowGrid) DrawGrid(e.Graphics);
        if (CropMode) PaintCrop(e.Graphics);
        else if (Selected is { } selected && textEditor == null)
        {
            var b = selected.Bounds;
            using var pen = new Pen(Color.FromArgb(37, 99, 235), 1 / Document.Zoom);
            pen.DashStyle = DashStyle.Dash;
            e.Graphics.DrawRectangle(pen, b.X, b.Y, b.Width, b.Height);
            pen.DashStyle = DashStyle.Solid;
            float h = 7 / Document.Zoom;
            foreach (var p in Handles(b))
            {
                e.Graphics.FillRectangle(Brushes.White, p.X - h / 2, p.Y - h / 2, h, h);
                e.Graphics.DrawRectangle(pen, p.X - h / 2, p.Y - h / 2, h, h);
            }
        }
        else if ((imageSelected || imageHovered) && Tool == null && PixelEffect == null && textEditor == null) PaintImageBounds(e.Graphics, true);
        e.Graphics.Restore(state);
    }
    private void PaintImageBounds(Graphics graphics, bool showHandles)
    {
        var b = Document.ImageBounds;
        using var pen = new Pen(showHandles ? Color.FromArgb(37, 99, 235) : Color.FromArgb(100, 116, 139), 1 / Document.Zoom);
        if (showHandles) pen.DashStyle = DashStyle.Dash;
        graphics.DrawRectangle(pen, b.X, b.Y, b.Width, b.Height);
        if (!showHandles) return;
        float h = 7 / Document.Zoom;
        foreach (var p in Handles(b))
        {
            graphics.FillRectangle(Brushes.White, p.X - h / 2, p.Y - h / 2, h, h);
            graphics.DrawRectangle(pen, p.X - h / 2, p.Y - h / 2, h, h);
        }
    }
    private int HitImageHandle(PointF point)
    {
        var handles = Handles(Document.ImageBounds);
        for (int i = 0; i < handles.Length; i++)
            if (Math.Abs(handles[i].X - point.X) <= 6 / Document.Zoom && Math.Abs(handles[i].Y - point.Y) <= 6 / Document.Zoom) return i;
        return -1;
    }
    private void DrawGrid(Graphics graphics)
    {
        float spacing = 10;
        while (spacing * Document.Zoom < 12) spacing *= 2;
        var bounds = RectangleF.Intersect(graphics.VisibleClipBounds, new RectangleF(0, 0, Document.CanvasSize.Width, Document.CanvasSize.Height));
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        var state = graphics.Save();
        using (var workspace = new Region(new RectangleF(0, 0, Document.CanvasSize.Width, Document.CanvasSize.Height)))
        {
            workspace.Exclude(Document.ImageBounds);
            graphics.SetClip(workspace, CombineMode.Intersect);
        }
        using var pen = new Pen(Color.FromArgb(55, 71, 85, 105), 1 / Document.Zoom);
        for (float x = (float)Math.Ceiling(bounds.Left / spacing) * spacing; x <= bounds.Right; x += spacing)
            graphics.DrawLine(pen, x, bounds.Top, x, bounds.Bottom);
        for (float y = (float)Math.Ceiling(bounds.Top / spacing) * spacing; y <= bounds.Bottom; y += spacing)
            graphics.DrawLine(pen, bounds.Left, y, bounds.Right, y);
        graphics.Restore(state);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        FinishTextEdit(); Focus(); start = ImagePoint(e.Location); checkpointed = false;
        if (CropMode) { BeginCropDrag(start); return; }
        if (Tool == null && PixelEffect == null && Selected == null && (imageSelected || imageHovered) && (imageHandle = HitImageHandle(start)) >= 0)
        {
            imageSelected = true; imageHovered = false;
            originalImageBounds = Document.ImageBounds; imageChanged = false; resizingImage = true; Capture = true; Cursor = imageHandle is 0 or 4 ? Cursors.SizeNWSE : imageHandle is 2 or 6 ? Cursors.SizeNESW : imageHandle is 1 or 5 ? Cursors.SizeNS : Cursors.SizeWE; return;
        }
        if (Tool == null && PixelEffect == null && Selected == null && Document.ImageBounds.Contains(start) && !Document.Annotations.Any(a => a.IsSelectable && a.Bounds.Contains(start)))
        {
            Document.Selection = null; imageSelected = true;
            originalImageBounds = Document.ImageBounds; imageChanged = false; movingImage = true; Capture = true; Cursor = Cursors.SizeAll; return;
        }
        if (PixelEffect is { } effect)
        {
            Document.Selection = null; imageSelected = false;
            draft = new Annotation { Kind = AnnotationKind.PixelPatch, EffectKind = effect, EffectStrength = EffectStrength, Bounds = new(start.X, start.Y, 1, 1) };
            Capture = true; Invalidate(); return;
        }
        if (Tool == AnnotationKind.Number && Document.Annotations.LastOrDefault(a => a.IsSelectable && a.Bounds.Contains(start)) is { Kind: AnnotationKind.Number } existing)
        {
            Document.Selection = existing.Id; Tool = null;
        }
        if (Tool is AnnotationKind.Rectangle or AnnotationKind.Ellipse or AnnotationKind.RoundedRectangle or AnnotationKind.Line or AnnotationKind.Arrow or AnnotationKind.Triangle &&
            Document.Annotations.LastOrDefault(a => a.IsSelectable && a.Bounds.Contains(start)) is { Kind: AnnotationKind.Rectangle or AnnotationKind.Ellipse or AnnotationKind.RoundedRectangle or AnnotationKind.Line or AnnotationKind.Arrow or AnnotationKind.Triangle } existingShape)
        {
            Document.Selection = existingShape.Id; Tool = null;
        }
        if (Tool is { } kind)
        {
            Document.Selection = null; imageSelected = false;
            draft = new Annotation { Kind = kind, Color = Ink, FillColor = FillColor, Width = Stroke, Filled = Filled, Dashed = Dashed, FontSize = TextSize, Bold = Bold, Bounds = new(start.X, start.Y, 1, 1) };
            if (kind == AnnotationKind.Pen) penPoints = [start];
            if (kind == AnnotationKind.Text)
            {
                draft.Bounds = new(start.X, start.Y, Math.Min(320, Document.CanvasSize.Width - start.X), Math.Min(100, Document.CanvasSize.Height - start.Y));
                var a = draft; draft = null; BeginTextEdit(a, true); return;
            }
            if (kind == AnnotationKind.Number)
            {
                draft.Text = Math.Min(9999L, Document.Annotations.Where(a => a.Kind == AnnotationKind.Number).Select(a => int.TryParse(a.Text, out var n) ? (long)n : 0).DefaultIfEmpty().Max() + 1).ToString();
                float size = Math.Min(36, Math.Min(Document.CanvasSize.Width, Document.CanvasSize.Height));
                draft.Bounds = new(Math.Min(start.X, Document.CanvasSize.Width - size), Math.Min(start.Y, Document.CanvasSize.Height - size), size, size);
                // WinForms captures the mouse before MouseDown; a stamp must not enter the drag path.
                Capture = false;
                CommitDraft(); return;
            }
        }
        else
        {
            // Clicking anywhere outside the image (including blank canvas or an
            // annotation) transfers selection away from the image.
            imageSelected = imageHovered = false;
            handle = HitHandle(start);
            if (handle < 0) Document.Selection = Document.Annotations.LastOrDefault(a => a.IsSelectable && a.Bounds.Contains(start))?.Id;
            if (Selected is { } a) { original = a.Bounds; originalFontSize = a.FontSize; }
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
        Capture = true; Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (Capture || !imageHovered) return;
        imageHovered = false; Cursor = Cursors.Default; Invalidate();
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button != MouseButtons.Left || Tool != null) return;
        Capture = false;
        if (Selected is { Kind: AnnotationKind.Text } a) BeginTextEdit(a, false);
        else if (Selected is { Kind: AnnotationKind.Number } number) BeginNumberEdit(number);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var p = ImagePoint(e.Location);
        if (CropMode) { MoveCropPointer(p); return; }
        if (!Capture)
        {
            int hit = HitHandle(p);
            bool overAnnotation = Document.Annotations.Any(a => a.IsSelectable && a.Bounds.Contains(p));
            bool canHoverImage = Tool == null && PixelEffect == null && Selected == null && !overAnnotation;
            bool nextImageHovered = canHoverImage && (Document.ImageBounds.Contains(p) || HitImageHandle(p) >= 0);
            if (imageHovered != nextImageHovered) { imageHovered = nextImageHovered; Invalidate(); }
            int imageHit = canHoverImage && (imageSelected || imageHovered) ? HitImageHandle(p) : -1;
            Cursor = Tool != null ? (Tool == AnnotationKind.Text ? Cursors.IBeam : Cursors.Cross) : hit is 0 or 4 || imageHit is 0 or 4 ? Cursors.SizeNWSE : hit is 2 or 6 || imageHit is 2 or 6 ? Cursors.SizeNESW : hit is 1 or 5 || imageHit is 1 or 5 ? Cursors.SizeNS : hit is 3 or 7 || imageHit is 3 or 7 ? Cursors.SizeWE : overAnnotation || (canHoverImage && (imageSelected || imageHovered) && Document.ImageBounds.Contains(p)) ? Cursors.SizeAll : Cursors.Default;
            return;
        }
        if (movingImage)
        {
            p = UnclippedCanvasPoint(e.Location);
            var next = new RectangleF(
                originalImageBounds.X + p.X - start.X,
                originalImageBounds.Y + p.Y - start.Y,
                originalImageBounds.Width, originalImageBounds.Height);
            imageChanged |= Document.SetImageBounds(next, checkpoint: !imageChanged); Invalidate(); return;
        }
        if (resizingImage)
        {
            p = UnclippedCanvasPoint(e.Location);
            float l = originalImageBounds.Left, r = originalImageBounds.Right, t = originalImageBounds.Top, b = originalImageBounds.Bottom;
            if (imageHandle is 0 or 6 or 7) l = Math.Min(p.X, r - 1);
            if (imageHandle is 2 or 3 or 4) r = Math.Max(p.X, l + 1);
            if (imageHandle is 0 or 1 or 2) t = Math.Min(p.Y, b - 1);
            if (imageHandle is 4 or 5 or 6) b = Math.Max(p.Y, t + 1);
            imageChanged |= Document.SetImageBounds(RectangleF.FromLTRB(l, t, r, b), checkpoint: !imageChanged); Invalidate(); return;
        }
        if (draft != null)
        {
            if (draft.Kind == AnnotationKind.Pen) { UpdatePenDraft(p); Invalidate(); return; }
            if ((ModifierKeys & Keys.Shift) != 0 && draft.Kind == AnnotationKind.Rectangle)
            {
                float side = Math.Min(Math.Abs(p.X - start.X), Math.Abs(p.Y - start.Y));
                p = new(start.X + Math.Sign(p.X - start.X) * side, start.Y + Math.Sign(p.Y - start.Y) * side);
            }
            draft.ReverseX = p.X < start.X; draft.ReverseY = p.Y < start.Y;
            draft.Bounds = RectangleF.FromLTRB(Math.Min(start.X, p.X), Math.Min(start.Y, p.Y), Math.Max(start.X, p.X), Math.Max(start.Y, p.Y));
        }
        else if (Selected is { } a)
        {
            RectangleF next;
            if (handle >= 0)
            {
                float l = original.Left, r = original.Right, t = original.Top, b = original.Bottom;
                if (handle is 0 or 6 or 7) l = Math.Min(p.X, r - 1);
                if (handle is 2 or 3 or 4) r = Math.Max(p.X, l + 1);
                if (handle is 0 or 1 or 2) t = Math.Min(p.Y, b - 1);
                if (handle is 4 or 5 or 6) b = Math.Max(p.Y, t + 1);
                next = RectangleF.FromLTRB(l, t, r, b);
            }
            else next = new(Numeric.Clamp(original.X + p.X - start.X, 0, Math.Max(0, Document.CanvasSize.Width - original.Width)), Numeric.Clamp(original.Y + p.Y - start.Y, 0, Math.Max(0, Document.CanvasSize.Height - original.Height)), original.Width, original.Height);
            if (next != a.Bounds)
            {
                if (!checkpointed) { Document.Checkpoint(); checkpointed = true; }
                a.Bounds = next;
                if (handle >= 0 && a.Kind == AnnotationKind.Text)
                {
                    float sx = next.Width / Math.Max(1, original.Width), sy = next.Height / Math.Max(1, original.Height);
                    float scale = handle is 3 or 7 ? sx : handle is 1 or 5 ? sy : Math.Min(sx, sy);
                    a.FontSize = Numeric.Clamp(originalFontSize * scale, 8, 144);
                }
            }
        }
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Capture || e.Button != MouseButtons.Left) return;
        if (movingImage)
        {
            movingImage = false; Capture = false; if (imageChanged) { Document.Changed(); NotifyEdit(); } Cursor = Cursors.Default; return;
        }
        if (resizingImage)
        {
            resizingImage = false; Capture = false; if (imageChanged) { Document.Changed(); NotifyEdit(); } Cursor = Cursors.Default; return;
        }
        if (CropMode)
        {
            MoveCropPointer(ImagePoint(e.Location)); Capture = false;
            if (RegionCopyMode && CanApplyCrop) RegionCopyRequested?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (draft?.Kind == AnnotationKind.Pen) UpdatePenDraft(ImagePoint(e.Location));
        Capture = false;
        if (draft != null) CommitDraft();
        else if (checkpointed) NotifyEdit();
    }
    private void CommitDraft()
    {
        if (draft is { } a && (a.Bounds.Width >= 2 || a.Bounds.Height >= 2))
        {
            a.Bounds = new(a.Bounds.X, a.Bounds.Y, Math.Max(1, a.Bounds.Width), Math.Max(1, a.Bounds.Height));
            Document.Checkpoint(); Document.Annotations.Add(a); Document.Selection = a.Id;
            Tool = null; PixelEffect = null; Cursor = Cursors.Default;
            NotifyEdit(); SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
        draft = null; penPoints = null; Invalidate();
    }
    private void UpdatePenDraft(PointF point)
    {
        if (draft == null || penPoints == null) return;
        if (penPoints[^1] != point)
        {
            if (penPoints.Count < 4096) penPoints.Add(point);
            else penPoints[^1] = point;
        }
        float left = penPoints.Min(p => p.X), top = penPoints.Min(p => p.Y);
        float width = Math.Max(1, penPoints.Max(p => p.X) - left), height = Math.Max(1, penPoints.Max(p => p.Y) - top);
        draft.Bounds = new RectangleF(left, top, width, height);
        draft.Points = penPoints.Select(p => new PointF((p.X - left) / width, (p.Y - top) / height)).ToList();
    }
    private void BeginTextEdit(Annotation a, bool isNew)
    {
        editingAnnotation = a; editingNew = isNew; Document.Selection = isNew ? null : a.Id;
        textEditor = new TextBox { Multiline = true, AcceptsReturn = true, Text = a.Text, BorderStyle = BorderStyle.FixedSingle, ForeColor = a.Color,
            Font = new Font("Segoe UI", Math.Max(6, a.FontSize * Document.Zoom), a.Bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel),
            Bounds = Rectangle.Round(new RectangleF(a.Bounds.X * Document.Zoom, a.Bounds.Y * Document.Zoom, Math.Max(30, a.Bounds.Width * Document.Zoom), Math.Max(30, a.Bounds.Height * Document.Zoom))) };
        var input = textEditor;
        input.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; FinishTextEdit(true); Focus(); }
            else if (e.Control && e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; FinishTextEdit(); Focus(); }
        };
        input.LostFocus += (_, _) => FinishTextEdit();
        Controls.Add(input); input.Focus(); input.SelectAll(); Invalidate();
    }
    public void FinishTextEdit(bool cancel = false)
    {
        FinishNumberEdit(cancel);
        if (textEditor is not { } input || editingAnnotation is not { } a) return;
        textEditor = null; editingAnnotation = null;
        string text = input.Text;
        Controls.Remove(input); var font = input.Font; input.Dispose(); font.Dispose();
        if (!cancel && !string.IsNullOrWhiteSpace(text) && (editingNew || text != a.Text))
        {
            Document.Checkpoint(); a.Text = text;
            using var measureFont = new Font("Segoe UI", a.FontSize, a.Bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            using var g = CreateGraphics();
            var measured = g.MeasureString(text, measureFont, Math.Max(1, (int)a.Bounds.Width), StringFormat.GenericTypographic);
            a.Bounds = new(a.Bounds.X, a.Bounds.Y, a.Bounds.Width, Math.Min(Document.CanvasSize.Height - a.Bounds.Y, Math.Max(a.Bounds.Height, measured.Height + 8)));
            if (editingNew) Document.Annotations.Add(a);
            Document.Selection = a.Id; Tool = null; NotifyEdit();
        }
        SelectionChanged?.Invoke(this, EventArgs.Empty); Invalidate();
    }
    private void BeginNumberEdit(Annotation a)
    {
        editingNumber = a;
        numberEditor = new NumericUpDown
        {
            Minimum = 1, Maximum = 9999,
            Value = int.TryParse(a.Text, out var number) ? Numeric.Clamp(number, 1, 9999) : 1,
            Location = new Point(Math.Max(0, Math.Min((int)(a.Bounds.X * Document.Zoom), Width - 90)), (int)(a.Bounds.Y * Document.Zoom)),
            Width = Math.Min(90, Width), AccessibleName = UiText.EditNumber
        };
        var input = numberEditor;
        input.KeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Enter or Keys.Escape)
            { e.SuppressKeyPress = true; FinishNumberEdit(e.KeyCode == Keys.Escape); Focus(); }
        };
        input.Leave += (_, _) => FinishNumberEdit();
        Controls.Add(input); input.Focus(); input.Select(0, input.Text.Length);
    }
    private void FinishNumberEdit(bool cancel = false)
    {
        if (numberEditor is not { } input || editingNumber is not { } a) return;
        numberEditor = null; editingNumber = null;
        var value = ((int)input.Value).ToString();
        Controls.Remove(input); input.Dispose();
        if (!cancel && value != a.Text)
        { Document.Checkpoint(); a.Text = value; NotifyEdit(); }
    }
    public void SetFillColor(Color? color)
    {
        FillColor = color;
        if (Selected is { } a && a.FillColor != color) { Document.Checkpoint(); a.FillColor = color; NotifyEdit(); }
    }
    public void SetStyleOptions(bool filled, bool dashed, float textSize, bool bold)
    {
        Filled = filled; Dashed = dashed; TextSize = textSize; Bold = bold;
        if (Selected is { } a && (a.Filled != filled || a.Dashed != dashed || a.FontSize != textSize || a.Bold != bold))
        {
            Document.Checkpoint(); a.Filled = filled; a.Dashed = dashed; a.FontSize = textSize; a.Bold = bold; NotifyEdit();
        }
    }
    public void DuplicateSelection()
    {
        FinishTextEdit();
        if (Selected is not { } a) return;
        Document.Checkpoint(); var copy = a.Copy(true); var b = copy.Bounds;
        copy.Bounds = new(Math.Min(b.X + 16, Math.Max(0, Document.CanvasSize.Width - b.Width)), Math.Min(b.Y + 16, Math.Max(0, Document.CanvasSize.Height - b.Height)), b.Width, b.Height);
        Document.Annotations.Add(copy); Document.Selection = copy.Id; NotifyEdit();
    }
    public void NotifyEdit() { Document.Changed(); Invalidate(); Edited?.Invoke(this, EventArgs.Empty); }
    public void SetTextSize(float size)
    {
        size = Numeric.Clamp(size, 8, 144);
        TextSize = size;
        if (Selected is not { Kind: AnnotationKind.Text } text || Math.Abs(text.FontSize - size) < .01f) return;
        Document.Checkpoint();
        float scale = size / Math.Max(1, text.FontSize);
        var bounds = text.Bounds;
        text.Bounds = new RectangleF(bounds.X, bounds.Y,
            Numeric.Clamp(bounds.Width * scale, 1, Math.Max(1, Document.CanvasSize.Width - bounds.X)),
            Numeric.Clamp(bounds.Height * scale, 1, Math.Max(1, Document.CanvasSize.Height - bounds.Y)));
        text.FontSize = size;
        NotifyEdit();
    }
    public void DeleteSelection()
    {
        if (Selected == null) return;
        Document.Checkpoint(); Document.Annotations.RemoveAll(a => a.Id == Document.Selection); Document.Selection = null; SelectionChanged?.Invoke(this, EventArgs.Empty); NotifyEdit();
    }
}
