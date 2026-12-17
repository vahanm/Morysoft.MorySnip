using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Microsoft.VisualBasic;
using Morysoft.MorySnip.Classes;

namespace Morysoft.MorySnip.Modules;

[Flags]
public enum PublishOptions : int
{
    OnlyImageNumber = (1 << 16) - 1,
    CopyPathOrULR = 1 << 17,
    CopyImage = 1 << 18,
    OpenFolder = 1 << 19,
    SaveToFile = 1 << 24,
    SaveAs = 1 << 25,
    Package = 1 << 26,
}

public static class Publisher
{
    public static string? GetPath(bool saveAs = false, string? defaultType = null, string[]? supportedTypes = null)
    {
        if (String.IsNullOrWhiteSpace(defaultType))
        {
            defaultType = Settings.FileTypeString;
        }

        if (supportedTypes is null || supportedTypes.Length == 0)
        {
            supportedTypes = Settings.FileTypes;
        }

        string path = Settings.DefaultPath;

        path += @"\" + DateAndTime.Now.ToString("yyyy-MM-dd HH-mm-ss-ffff") + "." + defaultType.ToLower();

        if (saveAs || !Directory.Exists(Settings.DefaultPath))
        {
            using var sfd = new SaveFileDialog()
            {
                AddExtension = true,
                CheckPathExists = true,
                CheckFileExists = false,
                DefaultExt = $"{defaultType.ToUpper()}|*.{defaultType.ToLower()}",
                Filter = Settings.FileTypes.Aggregate((a, i) => a + $"{i.ToUpper()}|*.{i.ToLower()}|") + "All Files|*.*"
            };

            if (sfd.ShowDialog() != DialogResult.OK)
            {
                return null;
            }

            path = sfd.FileName;
        }

        return path;
    }

    private static void PublishToClipboard(Screenshot screenshot)
    {
        if (screenshot is null)
        {
            throw new ArgumentNullException(nameof(screenshot));
        }

        do
        {
            try
            {
                Clipboard.SetImage(screenshot.Image);

                return;
            }
            catch (Exception ex)
            {
                if (Interaction.MsgBox(ex.Message, MsgBoxStyle.Critical | MsgBoxStyle.RetryCancel) == MsgBoxResult.Cancel)
                {
                    return;
                }
            }
        }
        while (true);
    }

    //private static void ShowToast()
    //{
    //    string title = "featured picture of the day";
    //    string content = "beautiful scenery";
    //    string image = "https://picsum.photos/360/180?image=104";
    //    string logo = "https://picsum.photos/64?image=883";

    //    string xmlString =
    //    $@"<toast><visual>
    //   <binding template='ToastGeneric'>
    //   <text>{title}</text>
    //   <text>{content}</text>
    //   <image src='{image}'/>
    //   <image src='{logo}' placement='appLogoOverride' hint-crop='circle'/>
    //   </binding>
    //  </visual></toast>";

    //    var toastXml = new XmlDocument();
    //    toastXml.LoadXml(xmlString);

    //    var toast = new ToastNotification(toastXml);

    //    ToastNotificationManager.CreateToastNotifier().Show(toast);
    //}

    public static void Publish(PublishOptions options, params Screenshot[] screenshotes)
    {
        if (screenshotes is null || screenshotes.Length == 0)
        {
            throw new ArgumentNullException(nameof(screenshotes));
        }

        int imageNumber = (int)(options & PublishOptions.OnlyImageNumber);
        var screenshot = screenshotes[imageNumber].Image;

        if (options.HasFlag(PublishOptions.CopyImage))
        {
            PublishToClipboard(screenshot);
        }

        if (options.HasFlag(PublishOptions.SaveToFile))
        {
            PublishSaveToFile(options, screenshot);
        }
    }

    private static void PublishSaveToFile(PublishOptions options, Screenshot screenshot)
    {
        string? path = GetPath(saveAs: options.HasFlag(PublishOptions.SaveAs));

        if (path is null)
        {
            return;
        }

        static ImageFormat? imageFormat(string imagePath)
        {
            return Path.GetExtension(imagePath)[1..] switch
            {
                "Bmp" => ImageFormat.Bmp,
                "Emf" => ImageFormat.Emf,
                "Exif" => ImageFormat.Exif,
                "Gif" => ImageFormat.Gif,
                "Ico" => ImageFormat.Icon,
                "Jpeg" or "jpg" => ImageFormat.Jpeg,
                "Png" => ImageFormat.Png,
                "Tiff" => ImageFormat.Tiff,
                "Wmf" => ImageFormat.Wmf,
                _ => null,
            };
        }

        var img = screenshot.Image;
        var format = imageFormat(path);

        if (format is null)
        {
            img.Save(path);
        }
        else
        {
            img.Save(path, format);
        }

        if (options.HasFlag(PublishOptions.OpenFolder))
        {
            Interaction.Shell("explorer /select, \"" + path + "\"", AppWinStyle.NormalFocus);
        }
    }

    private static void SaveAnimatedGif(string path, Image[] frames, int intervalMilliseconds)
    {
        const int PropertyTagFrameDelay = 0x5100;
        const int PropertyTagLoopCount = 0x5101;
        const short PropertyTagTypeShort = 3;
        const short PropertyTagTypeLong = 4;

        static void setProperty(Image image, int id, short type, byte[] value)
        {
            // PropertyItem has no public constructor
            var item = (PropertyItem)RuntimeHelpers.GetUninitializedObject(typeof(PropertyItem));

            item.Id = id;
            item.Type = type;
            item.Len = value.Length;
            item.Value = value;

            image.SetPropertyItem(item);
        }

        var encoder = ImageCodecInfo.GetImageEncoders().First(e => e.FormatID == ImageFormat.Gif.Guid);
        var delay = BitConverter.GetBytes(intervalMilliseconds / 10); // in 1/100 of a second

        using var first = new Bitmap(frames[0]);

        setProperty(first, PropertyTagFrameDelay, PropertyTagTypeLong, frames.SelectMany(_ => delay).ToArray());
        setProperty(first, PropertyTagLoopCount, PropertyTagTypeShort, BitConverter.GetBytes((ushort)0)); // forever

        using var parameters = new EncoderParameters(1);

        void setSaveFlag(EncoderValue value) =>
            parameters.Param[0] = new EncoderParameter(Encoder.SaveFlag, (long)value);

        setSaveFlag(EncoderValue.MultiFrame);
        first.Save(path, encoder, parameters);

        setSaveFlag(EncoderValue.FrameDimensionTime);

        foreach (var frame in frames.Skip(1))
        {
            first.SaveAdd(frame, parameters);
        }

        setSaveFlag(EncoderValue.Flush);
        first.SaveAdd(parameters);
    }

    public static bool PublishMultipleFrames(PublishOptions options, IEnumerable<Screenshot> screenshotes, int intervalMilliseconds)
    {
        if (screenshotes is null)
        {
            throw new ArgumentNullException(nameof(screenshotes));
        }

        var path = GetPath(
            saveAs: options.HasFlag(PublishOptions.SaveAs),
            defaultType: "Gif",
            supportedTypes: new string[] { "Gif" });

        if (path is null)
        {
            return false;
        }

        SaveAnimatedGif(path, screenshotes.Select(s => s.Image).ToArray(), intervalMilliseconds);

        if (options.HasFlag(PublishOptions.OpenFolder))
        {
            Interaction.Shell("explorer /select, \"" + path + "\"", AppWinStyle.NormalFocus);
        }

        return true;
    }
}
