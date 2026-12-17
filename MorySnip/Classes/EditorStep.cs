using System.Drawing;
using Morysoft.MorySnip.Classes.Layers;

namespace Morysoft.MorySnip.Classes;

public class EditorStep
{
    public EditorStep(Image? image, Point imagePosition, Size size, int lastNumber, List<Layer> layers)
    {
        this.Image = image;
        this.ImagePosition = imagePosition;
        this.Size = size;
        this.LastNumber = lastNumber;
        this.Layers = layers ?? throw new ArgumentNullException(nameof(layers));
    }

    public Image? Image { get; set; }

    public Point ImagePosition { get; set; }

    public Size Size { get; set; }

    public int LastNumber { get; set; }

    public List<Layer> Layers { get; set; }
}
