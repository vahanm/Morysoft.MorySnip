using System.Drawing;
using System.Windows.Forms;
using Morysoft.MorySnip.Classes;
using Morysoft.MorySnip.Classes.Layers;
using Morysoft.MorySnip.Modules;

namespace Morysoft.MorySnip;

public partial class FormEdit
{
    private void Form_Edit_BackgroundImageChanged(object sender, EventArgs e) => this.Editor_Main.BackgroundImage = this.BackgroundImage;

    private int LastNumberMax = 10;

    private void AddNumberInNumbersMenu(int num)
    {
        var item = new ToolStripButton(num.ToString())
        {
            Tag = num
        };

        item.Click += (lsender, le) => this.Editor_Main.LastNumber = Convert.ToInt32(((ToolStripButton?)lsender)?.Tag);

        this.Menu_Numbers.Items.Add(item);
    }

    private void Form_Edit_Load(object sender, EventArgs e)
    {
        try
        {
            this.Editor_Main.Cursor = new Cursor(new System.IO.MemoryStream(Properties.Resources.PENCIL));
        }
        catch
        {
        }

        for (int num = 1, loopTo = this.LastNumberMax; num <= loopTo; num++)
        {
            this.AddNumberInNumbersMenu(num);
        }

        this.InitializeLayerIcons();
        this.UpdateLayersList();

        if (this.Screenshot is not null)
        {
            this.BackgroundImage = this.Screenshot.Image;
        }
    }

    public Screenshot? Screenshot
    {
        get => this.Editor_Main.BackgroundImage;
        set
        {
            if (value is null)
            {
                return;
            }

            this.Editor_Main.LoadImage((Image)value.Image.Clone());
        }
    }

    private void RedToolStripMenuItem_Click(object sender, EventArgs e)
    {
        this.SetColor(Color.Red);
    }

    private void BlueToolStripMenuItem_Click(object sender, EventArgs e)
    {
        this.SetColor(Color.Blue);
    }

    private void BlackToolStripMenuItem_Click(object sender, EventArgs e)
    {
        this.SetColor(Color.Black);
    }

    private void WhiteToolStripMenuItem_Click(object sender, EventArgs e)
    {
        this.SetColor(Color.White);
    }

    private void CustomToolStripMenuItem_Click(object sender, EventArgs e)
    {
        using var tmp = new ColorDialog()
        {
            Color = this.Editor_Main.CurrentPen.Color
        };

        if (tmp.ShowDialog() == DialogResult.OK)
        {
            this.SetColor(tmp.Color);
        }
    }

    private void SetColor(Color color)
    {
        this.SetPenColor(color);
        this.SetBrishColor(color);
    }

    private void SetBrishColor(Color color)
    {
        if (this.Editor_Main.CurrentBrush is SolidBrush solidBrush)
        {
            solidBrush.Color = color;
        }

        this.ToolStrip_Standard_Palette.Color2 = color;
    }

    private void SetPenColor(Color color)
    {
        this.Editor_Main.CurrentPen.Color = color;
        this.Button_Color.Text = color.ToName();

        this.ToolStrip_Standard_Palette.Color1 = color;
    }

    private void Menu_Size_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
    {
        this.Editor_Main.CurrentPenWidth = Convert.ToSingle(e.ClickedItem.Text);
    }

    private void Button_Back_Click(object sender, EventArgs e)
    {
        this.Editor_Main.Undo();
        this.MoveResizerLayoutHolder();
        this.MoveResizers();
    }

    private void Button_Redo_Click(object sender, EventArgs e)
    {
        this.Editor_Main.Redo();
        this.MoveResizerLayoutHolder();
        this.MoveResizers();
    }

    private void Button_Rotate_Left_Click(object sender, EventArgs e) => this.Editor_Main.RotateFlip(RotateFlipType.Rotate270FlipNone);

    private void Button_Rotate_Right_Click(object sender, EventArgs e) => this.Editor_Main.RotateFlip(RotateFlipType.Rotate90FlipNone);

    private void Button_Flip_X_Click(object sender, EventArgs e) => this.Editor_Main.RotateFlip(RotateFlipType.RotateNoneFlipX);

    private void Button_Flip_Y_Click(object sender, EventArgs e) => this.Editor_Main.RotateFlip(RotateFlipType.RotateNoneFlipY);

    private void Button_OK_Click(object sender, EventArgs e)
    {
        this.Editor_Main.Render();
        this.DialogResult = DialogResult.OK;
    }

    private void Button_Exit_Click(object sender, EventArgs e) => this.Close();

    private void Menu_PaintMode_Blur_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Blur;

    private void Menu_PaintMode_Puzzle_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Puzzle;

    private void Menu_PaintMode_Invert_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Invert;

    private void Menu_PaintMode_Grayscale_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Grayscale;

    private void Timer_Update_Tick(object sender, EventArgs e)
    {
        // Tools
        this.Menu_PaintMode_Free.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Free;
        this.Menu_PaintMode_Line.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Line;
        this.Menu_PaintMode_Ruler.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Ruler;
        this.Menu_PaintMode_Arrow.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Arrow;
        this.Menu_PaintMode_Oval.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Oval;
        this.Menu_PaintMode_Rect.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Rect;
        this.Menu_PaintMode_Numbers.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Number;
        this.Menu_PaintMode_Magnifier.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Magnifier;
        this.Menu_PaintMode_Text.Checked
            = this.Menu_PaintMode_TextBox.Visible
            = this.Editor_Main.PaintMode == EditorPaintMode.Text;

        // Actions
        this.Menu_PaintMode_Highlight.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Highlight;
        this.Menu_PaintMode_Invert.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Invert;
        this.Menu_PaintMode_Grayscale.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Grayscale;
        this.Menu_PaintMode_Blur.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Blur;
        this.Menu_PaintMode_Puzzle.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Puzzle;
        this.Menu_PaintMode_Crop.Checked = this.Editor_Main.PaintMode == EditorPaintMode.Crop;

        if (this.Button_Size.Tag != (object)this.Editor_Main.CurrentPen.Width)
        {
            this.Button_Size.Text = $"{this.Editor_Main.CurrentPen.Width}px";
            this.Button_Size.Tag = this.Editor_Main.CurrentPen.Width;
        }

        // Special actions
        this.Button_Back.Enabled = this.Editor_Main.CanUndo;
        this.Button_Redo.Enabled = this.Editor_Main.CanRedo;

        //this.MoveResizers();
    }

    private void MoveResizers()
    {
        int w = this.Editor_Main.Width;
        int h = this.Editor_Main.Height;
        int l = w + 4 - this.Panel_Image.HorizontalScroll.Value; // 
        int t = h + 4 - this.Panel_Image.VerticalScroll.Value; // 

        this.Resizer_Both.Left = l;
        this.Resizer_Both.Top = t;
        this.Resizer_Right.Left = l;
        this.Resizer_Right.Height = h;
        this.Resizer_Bottom.Top = t;
        this.Resizer_Bottom.Width = w;
    }

    private void Menu_PaintMode_Free_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Free;

    private void Menu_PaintMode_Highlight_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Highlight;

    private void Menu_PaintMode_Line_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Line;

    private void Menu_PaintMode_Ruler_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Ruler;

    private void Menu_PaintMode_Arrow_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Arrow;

    private void Menu_PaintMode_Oval_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Oval;

    private void Menu_PaintMode_Rect_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Rect;

    private void Menu_PaintMode_Numbers_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Number;

    private void Menu_PaintMode_Select_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Invert;

    private void Menu_PaintMode_Fill_Click(object sender, EventArgs e) => this.Editor_Main.FillObjects = this.Menu_PaintMode_Fill.Checked;

    private void Menu_PaintMode_Crop_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Crop;

    private int ResizerX;
    private int ResizerY;

    public FormEdit()
    {
        this.InitializeComponent();
    }

    private void Resizers_MouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            this.ResizerX = e.X;
            this.ResizerY = e.Y;
        }
    }

    private void Resizer_Both_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        this.Resizer_Both.Location += new Size(e.X - this.ResizerX, e.Y - this.ResizerY);

        this.Resizer_Right.Location += new Size(e.X - this.ResizerX, 0);
        this.Resizer_Right.Size += new Size(0, e.Y - this.ResizerY);

        this.Resizer_Bottom.Location += new Size(0, e.Y - this.ResizerY);
        this.Resizer_Bottom.Size += new Size(e.X - this.ResizerX, 0);

        this.Editor_Main.Size += new Size(e.X - this.ResizerX, e.Y - this.ResizerY);
    }

    private void Resizer_Right_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            this.Resizer_Both.Location += new Size(e.X - this.ResizerX, 0);

            this.Resizer_Right.Location += new Size(e.X - this.ResizerX, 0);

            this.Resizer_Bottom.Size += new Size(e.X - this.ResizerX, 0);

            this.Editor_Main.Size += new Size(e.X - this.ResizerX, 0);
        }
    }

    private void Resizer_Bottom_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            this.Resizer_Both.Location += new Size(0, e.Y - this.ResizerY);

            this.Resizer_Right.Size += new Size(0, e.Y - this.ResizerY);

            this.Resizer_Bottom.Location += new Size(0, e.Y - this.ResizerY);

            this.Editor_Main.Size += new Size(0, e.Y - this.ResizerY);
        }
    }

    private void Resizer_MouseUp(object sender, MouseEventArgs e)
    {
        this.MoveResizerLayoutHolder();
    }

    private void MoveResizerLayoutHolder()
    {
        this.Resizer_LayoutHolder.Location = this.Resizer_Both.Location;
    }

    private void Save(PublishOptions options)
    {
        Screenshot? screenshot = this.Editor_Main.GetResult();

        if (screenshot is null)
        {
            MessageBox.Show("Image not found.", "Can not save image.", MessageBoxButtons.OK, MessageBoxIcon.Error);

            return;
        }

        try
        {
            Publisher.Publish(options, screenshot);

            this.Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Can not save image.", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Button_Save_Click(object sender, EventArgs e)
    {
        this.Save(PublishOptions.SaveToFile | PublishOptions.CopyPathOrULR);
    }

    private void Button_SaveAs_Click(object sender, EventArgs e)
    {
        this.Save(PublishOptions.SaveToFile | PublishOptions.SaveAs | PublishOptions.CopyPathOrULR);
    }

    private void Button_SaveCopy_Click(object sender, EventArgs e)
    {
        this.Save(PublishOptions.CopyImage);
    }

    private void Editor_Main_LastNumberChanged(object sender, EventArgs e)
    {
        if (this.LastNumberMax < this.Editor_Main.LastNumber)
        {
            for (int num = this.LastNumberMax + 1, loopTo = this.Editor_Main.LastNumber; num <= loopTo; num++)
            {
                this.AddNumberInNumbersMenu(num);
            }

            this.LastNumberMax = this.Editor_Main.LastNumber;
        }

        foreach (ToolStripItem item in this.Menu_Numbers.Items)
        {
            if (item.Tag != null)
            {
                ((ToolStripButton)item).Checked = (int)item.Tag == this.Editor_Main.LastNumber;
            }
        }
    }

    private void ToolStrip_Standard_Palette_ColorChanged(object sender, PaletteEventArgs e)
    {
        this.SetPenColor(this.ToolStrip_Standard_Palette.Color1);
        this.SetBrishColor(this.ToolStrip_Standard_Palette.Color2);
    }

    private void Menu_PaintMode_Magnifier_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Magnifier;

    private void Button_Settings_Click(object sender, EventArgs e) => FormSettings.Show();

    private void Menu_PaintMode_Text_Click(object sender, EventArgs e) => this.Editor_Main.PaintMode = EditorPaintMode.Text;

    private void Menu_PaintMode_TextBox_TextChanged(object sender, EventArgs e) => this.Editor_Main.QuickText = this.Menu_PaintMode_TextBox.Text;

    private void Menu_PaintMode_TextBox_VisibleChanged(object sender, EventArgs e)
    {
        this.Menu_PaintMode_TextBox.Focus();
        this.Menu_PaintMode_TextBox.SelectAll();
    }

    private void Editor_Main_BackgroundImageChanged(object sender, EventArgs e)
    {
        this.MoveResizerLayoutHolder();
        this.MoveResizers();
    }

    private void Editor_Main_CurrentPenWidthChanged(object sender, EventArgs e)
    {
        this.Button_Size.Text = $"{this.Editor_Main.CurrentPen.Width}px";
        this.Button_Size.Tag = this.Editor_Main.CurrentPen.Width;
    }

    private void Menu_PaintMode_Move_Click(object sender, EventArgs e)
    {
        this.Editor_Main.PaintMode = EditorPaintMode.Move;
    }

    private bool isLayersListUpdating;

    private void InitializeLayerIcons()
    {
        var icons = this.List_Layers.SmallImageList!.Images;

        if (icons.Count > 0)
        {
            return;
        }

        icons.Add(nameof(LayerArrow), this.Menu_PaintMode_Arrow.Image!);
        icons.Add(nameof(LayerFree), this.Menu_PaintMode_Free.Image!);
        icons.Add(nameof(LayerImage), Properties.Resources.feather_image);
        icons.Add(nameof(LayerLine), this.Menu_PaintMode_Line.Image!);
        icons.Add(nameof(LayerMagnifier), this.Menu_PaintMode_Magnifier.Image!);
        icons.Add(nameof(LayerNumber), this.Menu_PaintMode_Numbers.Image!);
        icons.Add(nameof(LayerOval), this.Menu_PaintMode_Oval.Image!);
        icons.Add(nameof(LayerRect), this.Menu_PaintMode_Rect.Image!);
        icons.Add(nameof(LayerRuler), this.Menu_PaintMode_Ruler.Image!);
        icons.Add(nameof(LayerText), this.Menu_PaintMode_Text.Image!);
    }

    private static string GetLayerName(Layer layer) => layer switch
    {
        LayerText { Text: { Length: > 0 } text } => $"{Properties.Resources.LayerText}: {text}",
        LayerText => $"{Properties.Resources.LayerText} {layer.Ordinal}",
        LayerArrow => $"{Properties.Resources.LayerArrow} {layer.Ordinal}",
        LayerFree => $"{Properties.Resources.LayerFree} {layer.Ordinal}",
        LayerImage => $"{Properties.Resources.LayerImage} {layer.Ordinal}",
        LayerLine => $"{Properties.Resources.LayerLine} {layer.Ordinal}",
        LayerMagnifier => $"{Properties.Resources.LayerMagnifier} {layer.Ordinal}",
        LayerNumber number => $"{Properties.Resources.LayerNumber} {number.Number}",
        LayerOval => $"{Properties.Resources.LayerOval} {layer.Ordinal}",
        LayerRect => $"{Properties.Resources.LayerRect} {layer.Ordinal}",
        LayerRuler => $"{Properties.Resources.LayerRuler} {layer.Ordinal}",
        _ => layer.GetType().Name,
    };

    /// <summary>
    /// Updates the items in place, because it can be called from the events of the list itself.
    /// </summary>
    private void UpdateLayersList()
    {
        if (this.isLayersListUpdating)
        {
            return;
        }

        var layers = this.Editor_Main.CurrentLayers;
        var selected = this.Editor_Main.SelectedLayer;
        var items = this.List_Layers.Items;

        this.isLayersListUpdating = true;
        this.List_Layers.BeginUpdate();

        while (items.Count > layers.Count)
        {
            items.RemoveAt(items.Count - 1);
        }

        while (items.Count < layers.Count)
        {
            items.Add(new ListViewItem());
        }

        for (var i = 0; i < layers.Count; i++)
        {
            // The topmost layer is the first in the list
            var layer = layers[layers.Count - 1 - i];
            var item = items[i];

            item.Tag = layer;
            item.Text = GetLayerName(layer);
            item.ImageKey = layer.GetType().Name;
            item.ForeColor = layer.Visible ? SystemColors.WindowText : SystemColors.GrayText;
            item.Checked = layer.Visible;
            item.Selected = layer == selected;

            if (item.Selected)
            {
                item.Focused = true;
                item.EnsureVisible();
            }
        }

        this.Column_Layers_Name.Width = -2; // fill the remaining width

        this.List_Layers.EndUpdate();
        this.isLayersListUpdating = false;

        this.Button_Layer_Delete.Enabled = selected is not null;
        this.Button_Layer_Up.Enabled = selected is not null && layers[^1] != selected;
        this.Button_Layer_Down.Enabled = selected is not null && layers[0] != selected;
    }

    private void Editor_Main_LayersChanged(object sender, EventArgs e) => this.UpdateLayersList();

    private void List_Layers_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (this.isLayersListUpdating)
        {
            return;
        }

        this.Editor_Main.SelectedLayer = this.List_Layers.SelectedItems.Count > 0
            ? this.List_Layers.SelectedItems[0].Tag as Layer
            : null;
    }

    private void List_Layers_ItemChecked(object sender, ItemCheckedEventArgs e)
    {
        if (!this.isLayersListUpdating && e.Item.Tag is Layer layer)
        {
            this.Editor_Main.SetLayerVisible(layer, e.Item.Checked);
        }
    }

    private void List_Layers_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyData == Keys.Delete)
        {
            this.Button_Layer_Delete.PerformClick();
        }
    }

    private void Button_Layer_Up_Click(object sender, EventArgs e) => this.MoveSelectedLayer(1);

    private void Button_Layer_Down_Click(object sender, EventArgs e) => this.MoveSelectedLayer(-1);

    private void MoveSelectedLayer(int offset)
    {
        if (this.Editor_Main.SelectedLayer is Layer layer)
        {
            this.Editor_Main.MoveLayer(layer, offset);
        }
    }

    private void Button_Layer_Delete_Click(object sender, EventArgs e)
    {
        if (this.Editor_Main.SelectedLayer is Layer layer)
        {
            this.Editor_Main.DeleteLayer(layer);
        }
    }
}