using System.Globalization;
using System.Windows.Data;
using WaferVision.Models;

namespace WaferVision.Converters;

public class SegmentDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is EdgeSegmentResult seg)
            return $"S{seg.SegmentIndex + 1}: {seg.Confidence:P0}";
        return "";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
