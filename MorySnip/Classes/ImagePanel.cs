using System.Drawing;
using System.Windows.Forms;

namespace Morysoft.MorySnip.Classes;

/// <summary>
/// Keeps the scroll position when the image gets the focus, e.g. on drawing after a click in the layers list.
/// </summary>
public class ImagePanel : Panel
{
    protected override Point ScrollToControl(Control activeControl) => this.DisplayRectangle.Location;
}
