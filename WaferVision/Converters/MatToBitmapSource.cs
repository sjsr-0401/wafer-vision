using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OpenCvSharp;

namespace WaferVision.Converters;

public static class MatExtensions
{
    public static BitmapSource ToBitmapSource(this Mat mat)
    {
        var converted = mat;
        bool dispose = false;

        if (mat.Type() == MatType.CV_8UC1)
        {
            converted = new Mat();
            Cv2.CvtColor(mat, converted, ColorConversionCodes.GRAY2BGR);
            dispose = true;
        }

        var pixelFormat = PixelFormats.Bgr24;
        int channels = 3;

        if (converted.Channels() == 4)
        {
            pixelFormat = PixelFormats.Bgra32;
            channels = 4;
        }

        var bitmap = BitmapSource.Create(
            converted.Width,
            converted.Height,
            96, 96,
            pixelFormat,
            null,
            converted.Data,
            converted.Height * converted.Width * channels,
            converted.Width * channels);

        bitmap.Freeze();

        if (dispose)
            converted.Dispose();

        return bitmap;
    }
}
