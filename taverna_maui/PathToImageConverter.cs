using System.Globalization;

namespace taverna_maui;

// "Fiona/card_26.jpg" -> картинка из Resources/Raw (если файла нет, карта показывается без картинки)
public class PathToImageConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var path = value as string;
        if (string.IsNullOrEmpty(path)) return null;
        return ImageSource.FromStream(async _ => await FileSystem.OpenAppPackageFileAsync(path));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}