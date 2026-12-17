using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Morysoft.MorySnip.Classes;
using Morysoft.MorySnip.Classes.Layers;
using Morysoft.MorySnip.Draw;
using Morysoft.MorySnip.Modules;

namespace Morysoft.MorySnip;

public partial class Editor
{
    private readonly Stack<EditorStep> previousSteps = new();
    private readonly Stack<EditorStep> nextSteps = new();
    private readonly List<Layer> Layers = [];
    private Point imagePosition = new(0, 0);

    private MouseButtons LastButton = MouseButtons.None;
    private int lastNumber = 1;

    private EditorPaintMode paintMode = EditorPaintMode.Arrow;
    private EditorPaintMode paintModeLast = EditorPaintMode.Arrow;

    private Point startPoint;

    private Layer? newLayer;
    private Layer? selectedLayer;
    private Rectangle selectedLayerBounds;

    private readonly Pen selectionPen1 = new(Color.White, 1);
    private readonly Pen selectionPen2 = new(Color.Black, 1) { DashStyle = DashStyle.Custom, DashPattern = new float[] { 3, 3 } };

    public event EventHandler? LastNumberChanged;
    public event EventHandler? CurrentPenWidthChanged;

    /// <summary>
    /// Occurs when the layers, their order or visibility, or the selected layer is changed.
    /// </summary>
    public event EventHandler? LayersChanged;

    /// <summary>
    /// Completed layers in the drawing order, the topmost layer is the last one.
    /// </summary>
    public IReadOnlyList<Layer> CurrentLayers => this.Layers;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Layer? SelectedLayer
    {
        get => this.selectedLayer;
        set
        {
            if (this.selectedLayer == value)
            {
                return;
            }

            this.selectedLayer = value;
            this.selectedLayerBounds = value is null ? Rectangle.Empty : this.GetPaintedBounds(value);

            this.OnLayersChanged();
        }
    }

    public int LastNumber
    {
        get => this.lastNumber;
        set
        {
            this.lastNumber = value;

            LastNumberChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public float CurrentPenWidth
    {
        get => this.CurrentPen.Width;
        set
        {
            this.CurrentPen.Width = value;

            CurrentPenWidthChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool CanRedo => this.nextSteps.Count > 0;

    public bool CanUndo => this.previousSteps.Count > 0;

    public string QuickText { get; set; } = String.Empty;

    public EditorPaintMode PaintMode
    {
        get => this.paintMode;
        set
        {
            this.paintModeLast = this.paintMode;
            this.paintMode = value;
        }
    }

    public Editor()
    {
        this.InitializeComponent();
    }

    public void Redo()
    {
        if (this.CanRedo)
        {
            this.previousSteps.Push(this.CreateStep());

            this.ApplyStep(this.nextSteps.Pop());
        }
    }

    public void Undo()
    {
        if (this.CanUndo)
        {
            this.nextSteps.Push(this.CreateStep());

            this.ApplyStep(this.previousSteps.Pop());
        }
    }

    public EditorStep CreateStep() => new(this.BackgroundImage, this.imagePosition, this.Size, this.LastNumber, this.Layers.ToList());

    public void ApplyStep(EditorStep step)
    {
        ArgumentNullException.ThrowIfNull(step);

        this.Layers.Clear();
        this.Layers.AddRange(step.Layers);

        this.BackgroundImage = step.Image;
        this.Size = step.Size;
        this.imagePosition = step.ImagePosition;
        this.LastNumber = step.LastNumber;

        this.UpdateSelectionAfterLayersChange();
    }

    /// <summary>
    /// Opens another image, the layers and the history of the previous one are discarded.
    /// </summary>
    public void LoadImage(Image image)
    {
        this.previousSteps.Clear();
        this.nextSteps.Clear();
        this.Layers.Clear();

        this.BackgroundImage = image;

        this.UpdateSelectionAfterLayersChange();
    }

    public void DeleteLayer(Layer layer)
    {
        var index = this.Layers.IndexOf(layer);

        if (index < 0)
        {
            return;
        }

        this.CreateCheckpoint();
        this.Layers.RemoveAt(index);
        this.UpdateSelectionAfterLayersChange();
    }

    public void SetLayerVisible(Layer layer, bool visible)
    {
        var index = this.Layers.IndexOf(layer);

        if (index < 0 || layer.Visible == visible)
        {
            return;
        }

        this.CreateCheckpoint();
        this.Layers[index] = layer.WithVisible(visible);

        if (this.selectedLayer == layer)
        {
            this.selectedLayer = this.Layers[index];
        }

        this.OnLayersChanged();
    }

    /// <param name="offset">Positive values move the layer to the top.</param>
    public void MoveLayer(Layer layer, int offset)
    {
        var index = this.Layers.IndexOf(layer);
        var newIndex = index + offset;

        if (index < 0 || newIndex == index || newIndex < 0 || newIndex >= this.Layers.Count)
        {
            return;
        }

        this.CreateCheckpoint();
        this.Layers.RemoveAt(index);
        this.Layers.Insert(newIndex, layer);
        this.OnLayersChanged();
    }

    private void UpdateSelectionAfterLayersChange()
    {
        if (this.selectedLayer is not null && !this.Layers.Contains(this.selectedLayer))
        {
            this.selectedLayer = null;
        }

        this.OnLayersChanged();
    }

    private void OnLayersChanged()
    {
        this.Refresh();

        LayersChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Render()
    {
        var result = this.GetResult();

        this.BackgroundImage = result;

        this.Layers.Clear();
        this.imagePosition = new Point();
        this.UpdateSelectionAfterLayersChange();
    }

    public Bitmap GetResult()
    {
        var result = new Bitmap(this.Width, this.Height);

        var g = Graphics.FromImage(result);

        g.Clear(Color.White);

        if (this.EditableImage is not null)
        {
            g.DrawImage(this.EditableImage, this.imagePosition.X, this.imagePosition.Y, this.EditableImage.Size.Width, this.EditableImage.Size.Height);
        }

        foreach (var l in this.Layers)
        {
            if (l.Visible)
            {
                l.Render(g);
            }
        }

        return result;
    }

    /// <summary>
    /// Layers can paint outside of their <see cref="Layer.Bounds"/> (arrowheads, number badges, rotated texts), so measure the actual pixels.
    /// </summary>
    private Rectangle GetPaintedBounds(Layer layer)
    {
        using var image = new Bitmap(this.Width, this.Height, PixelFormat.Format32bppArgb);

        using (var g = Graphics.FromImage(image))
        {
            layer.Render(g);
        }

        var data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, image.PixelFormat);
        var row = new int[image.Width];
        int left = image.Width, top = -1, right = -1, bottom = -1;

        for (var y = 0; y < image.Height; y++)
        {
            Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);

            var first = Array.FindIndex(row, p => p != 0);

            if (first < 0)
            {
                continue;
            }

            left = Math.Min(left, first);
            right = Math.Max(right, Array.FindLastIndex(row, p => p != 0));
            top = top < 0 ? y : top;
            bottom = y;
        }

        image.UnlockBits(data);

        return top < 0 ? layer.Bounds : Rectangle.FromLTRB(left, top, right, bottom);
    }

    public Pen CurrentPen { get; private set; } = new Pen(Brushes.Red, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round, Alignment = PenAlignment.Inset };

    public Brush CurrentBrush { get; set; } = new SolidBrush(Color.Red);

    private Image? EditableImage
    {
        get => this.BackgroundImage;
        set
        {
            this.imagePosition.X = 0;
            this.imagePosition.Y = 0;
            this.BackgroundImage = value;
        }
    }

    public void SetLastPaintMode() => this.PaintMode = this.paintModeLast;

    public void RotateFlip(RotateFlipType value)
    {
        this.CreateCheckpoint();
        this.Render();
        this.EditableImage?.RotateFlip(value);
        this.ResetImageSizeAndPosition();
    }

    public bool FillObjects { get; set; } = true;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        var g = e.Graphics;

        g.Clear(Color.White);

        if (this.EditableImage is null)
        {
            g.DrawString("NO IMAGE !!!", this.Font, Brushes.Red, 5, 5);
        }
        else
        {
            g.DrawImage(this.EditableImage, this.imagePosition.X, this.imagePosition.Y, this.EditableImage.Size.Width, this.EditableImage.Size.Height);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;

        foreach (var l in this.Layers)
        {
            if (l.Visible)
            {
                l.Render(g);
            }
        }

        if (this.selectedLayer is not null)
        {
            var selection = Rectangle.Inflate(this.selectedLayerBounds, 4, 4);

            selection.Intersect(new Rectangle(0, 0, this.Width - 1, this.Height - 1));

            g.SmoothingMode = SmoothingMode.None;
            g.DrawRectangle(this.selectionPen1, selection);
            g.DrawRectangle(this.selectionPen2, selection);
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        this.newLayer?.Paint(g);
    }

    private void Editor_BackgroundImageChanged(object sender, EventArgs e) => this.ResetImageSizeAndPosition();

    public void ResetImageSizeAndPosition()
    {
        if (this.BackgroundImage is not null)
        {
            this.Size = this.BackgroundImage.Size;
            this.imagePosition = new Point();
            this.Refresh();
        }
    }

    private void Editor_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Control || e.Shift || this.newLayer is null)
        {
            return;
        }

        if (e.KeyCode == Keys.Escape)
        {
            this.newLayer = null;
            this.Refresh();
        }
        else if (e.KeyCode == Keys.Oem3) // `/~ key
        {
            this.SecondaryAction();
        }
        else if (e.KeyCode
            is Keys.D1 or Keys.D2 or Keys.D3 
            or Keys.D4 or Keys.D5 or Keys.D6
            or Keys.D7 or Keys.D8 or Keys.D9)
        {
            this.CurrentPenWidth = e.KeyCode switch
            {
                Keys.D1 => 1,
                Keys.D2 => 2,
                Keys.D3 => 3,
                Keys.D4 => 5,
                Keys.D5 => 8,
                Keys.D6 => 12,
                Keys.D7 => 15,
                Keys.D8 => 20,
                Keys.D9 => 30,
                _ => 1,
            };
            this.Refresh();
        }
        else if (e.KeyCode == Keys.S && this.newLayer.Pen is not null)
        {
            this.newLayer.SwitchPenDashStyle();
            this.Refresh();
        }
    }

    private void CreateCheckpoint()
    {
        this.previousSteps.Push(this.CreateStep());
        this.nextSteps.Clear();
    }

    private void Editor_MouseClick(object sender, MouseEventArgs e)
    {
        if (this.LastButton == MouseButtons.Left && e.Button == MouseButtons.Right
            || this.LastButton == MouseButtons.Right && e.Button == MouseButtons.Left)
        {
            this.SecondaryAction();
        }
    }

    private void SecondaryAction()
    {
        if (this.newLayer is null)
        {
            return;
        }

        this.newLayer.SecondaryAction();
        this.Refresh();
    }

    private void Editor_MouseDown(object sender, MouseEventArgs e)
    {
        if (this.LastButton != MouseButtons.None)
        {
            return;
        }

        this.LastButton = e.Button;

        switch (e.Button)
        {
            case MouseButtons.Left:
            case MouseButtons.Right:
                {
                    this.BeginLayer(e);

                    break;
                }

            case MouseButtons.Middle:
                {
                    this.startPoint = e.Location;
                    break;
                }

            default:
                {
                    this.LastButton = MouseButtons.None;
                    break;
                }
        }
    }

    private void BeginLayer(MouseEventArgs e)
    {
        this.SelectedLayer = null;

        switch (this.PaintMode)
        {
            case EditorPaintMode.Line:
                {
                    if (e.Button == MouseButtons.Right)
                    {
                        this.CurrentPen.DashStyle = DashStyle.Dash;
                    }

                    this.newLayer = new LayerLine(this.CurrentPen, e.Location);
                    break;
                }

            case EditorPaintMode.Ruler:
                {
                    if (e.Button == MouseButtons.Right)
                    {
                        this.CurrentPen.DashStyle = DashStyle.Dash;
                    }

                    this.newLayer = new LayerRuler(this.CurrentPen, e.Location);
                    break;
                }

            case EditorPaintMode.Rect:
                {
                    this.newLayer = new LayerRect(this.CurrentPen, this.CurrentBrush, e.Location) { Fill = e.Button == MouseButtons.Right ^ this.FillObjects };
                    break;
                }

            case EditorPaintMode.Number:
                {
                    this.newLayer = new LayerNumber(this.CurrentPen, this.CurrentBrush, e.Location, this.LastNumber) { Fill = e.Button == MouseButtons.Right ^ this.FillObjects };
                    break;
                }

            case EditorPaintMode.Oval:
                {
                    this.newLayer = new LayerOval(this.CurrentPen, this.CurrentBrush, e.Location) { Fill = e.Button == MouseButtons.Right ^ this.FillObjects };
                    break;
                }

            case EditorPaintMode.Free:
                {
                    this.newLayer = new LayerFree(this.CurrentPen, this.CurrentBrush, e.Location) { Fill = e.Button == MouseButtons.Right ^ this.FillObjects };
                    break;
                }

            case EditorPaintMode.Arrow:
                {
                    this.newLayer = new LayerArrow(this.CurrentPen, this.CurrentBrush, e.Location, arrowMode: e.Button == MouseButtons.Right ? ArrowModes.AtStart : ArrowModes.AtEnd);
                    break;
                }

            case EditorPaintMode.Magnifier:
                {
                    this.newLayer = new LayerMagnifier(
                        this.CurrentPen,
                        this.CurrentBrush,
                        (Bitmap)this.BackgroundImage!,
                        e.Location,
                        2,
                        50
                    )
                    { Offset = this.imagePosition };
                    break;
                }

            case EditorPaintMode.Text:
                {
                    this.newLayer = new LayerText(
                        this.QuickText, this.CurrentPen, this.CurrentBrush, e.Location, this.Font,
                        e.Button == MouseButtons.Right ? ArrowModes.AtStart : ArrowModes.AtEnd);
                    break;
                }

            case EditorPaintMode.Invert:
                {
                    this.newLayer = new LayerAction(e.Location, Actions.Invert, e.Button == MouseButtons.Right ? Zones.NotSelected : Zones.Selected);
                    break;
                }

            case EditorPaintMode.Blur:
                {
                    this.newLayer = new LayerAction(e.Location, Actions.Blur, e.Button == MouseButtons.Right ? Zones.NotSelected : Zones.Selected);
                    break;
                }

            case EditorPaintMode.Puzzle:
                {
                    this.newLayer = new LayerAction(e.Location, Actions.Puzzle, e.Button == MouseButtons.Right ? Zones.NotSelected : Zones.Selected);
                    break;
                }

            case EditorPaintMode.Grayscale:
                {
                    this.newLayer = new LayerAction(e.Location, Actions.Grayscale, e.Button == MouseButtons.Right ? Zones.NotSelected : Zones.Selected);
                    break;
                }

            case EditorPaintMode.Highlight:
                {
                    this.newLayer = new LayerAction(e.Location, Actions.Highlight, Zones.Selected);
                    break;
                }

            case EditorPaintMode.Crop:
                {
                    this.newLayer = new LayerAction(e.Location, Actions.Crop, Zones.Selected);
                    break;
                }
        }
    }

    private void Editor_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.Button == this.LastButton & !(this.LastButton == MouseButtons.None))
        {
            switch (e.Button)
            {
                case MouseButtons.Left:
                case MouseButtons.Right:
                    {
                        this.newLayer?.Step(e.Location);

                        break;
                    }

                case MouseButtons.Middle:
                    {
                        this.imagePosition.X += e.Location.X - this.startPoint.X;
                        this.imagePosition.Y += e.Location.Y - this.startPoint.Y;

                        this.startPoint = e.Location;

                        break;
                    }
            }

            this.Refresh();
        }
    }

    private void Editor_MouseUp(object sender, MouseEventArgs e)
    {
        if (e.Button == this.LastButton & !(this.LastButton == MouseButtons.None))
        {
            switch (e.Button)
            {
                case MouseButtons.Left:
                case MouseButtons.Right:
                    {
                        this.CompleteLayer(e);

                        break;
                    }

                case MouseButtons.Middle:
                    {
                        this.imagePosition.X += e.Location.X - this.startPoint.X;
                        this.imagePosition.Y += e.Location.Y - this.startPoint.Y;

                        this.startPoint = e.Location;
                        break;
                    }
            }

            this.LastButton = MouseButtons.None;

            this.Refresh();
        }
    }

    private void CompleteLayer(MouseEventArgs e)
    {
        if (this.newLayer is null)
        {
            return;
        }

        this.newLayer.Stop(e.Location);

        if (!this.newLayer.IsValid)
        {
            this.newLayer = null;
            return;
        }

        this.CreateCheckpoint();

        if (this.newLayer is LayerAction ActionLayer)
        {
            this.Render();
            this.BackgroundImage = Helpers.ApplyAction((Bitmap)this.BackgroundImage!, ActionLayer.Action, ActionLayer.Zone, ActionLayer.Bounds);
        }
        else
        {
            if (this.newLayer is LayerNumber)
            {
                this.LastNumber += 1;
            }

            this.CurrentPen.DashStyle = DashStyle.Solid;

            this.newLayer.Ordinal = this.Layers
                .Where(l => l.GetType() == this.newLayer.GetType())
                .Select(l => l.Ordinal)
                .DefaultIfEmpty()
                .Max() + 1;

            this.Layers.Add(this.newLayer);
        }

        this.newLayer = null;
        this.OnLayersChanged();
    }

    private void Editor_MouseWheel(object sender, MouseEventArgs e)
    {
        if (this.newLayer == null)
        {
            return;
        }

        if (e.Delta > 0)
        {
            if (this.CurrentPen.Width < 30)
            {
                this.CurrentPen.Width += 1;
            }
        }
        else if (this.CurrentPen.Width > 1)
        {
            this.CurrentPen.Width -= 1;
        }

        this.Refresh();

        if (e is HandledMouseEventArgs he)
        {
            he.Handled = true;
        }
    }
}
