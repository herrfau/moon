using System;
using System.Globalization;
using System.Windows.Data;
using MebelOrgApp.Data;

namespace MebelOrgApp.Converters
{
    /// <summary>
    /// Превращает имя файла фото товара (PhotoPath, может быть null) в абсолютный путь для Image.Source.
    /// Если файла нет — подставляет заглушку picture.png (см. ImageHelper.GetDisplayPath), как требует задание.
    /// </summary>
    public class PhotoPathConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return ImageHelper.GetDisplayPath(value as string);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
