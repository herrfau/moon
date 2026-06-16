using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace MebelOrgApp.Data
{
    /// <summary>Изменение размера фото товара до 300x200 и сопутствующая работа с файлами.</summary>
    public static class ImageHelper
    {
        public const int TargetWidth = 300;
        public const int TargetHeight = 200;

        /// <summary>Имя файла-заглушки из ресурсов (по заданию: picture.png), лежит вместе с фото товаров.</summary>
        private const string PlaceholderFileName = "picture.png";

        public static string PhotosFolder =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Photos");

        /// <summary>
        /// Возвращает абсолютный путь к фото товара для отображения. Если путь не указан (новый товар)
        /// или файл физически отсутствует — возвращает путь к картинке-заглушке picture.png (по заданию).
        /// Используется и в списке товаров, и в форме добавления/редактирования.
        /// </summary>
        public static string GetDisplayPath(string photoFileName)
        {
            if (!string.IsNullOrEmpty(photoFileName))
            {
                string fullPath = Path.Combine(PhotosFolder, photoFileName);
                if (File.Exists(fullPath))
                    return fullPath;
            }
            return Path.Combine(PhotosFolder, PlaceholderFileName);
        }

        /// <summary>
        /// Читает изображение из sourcePath, приводит его ровно к 300x200 (с обрезкой по центру,
        /// чтобы не искажать пропорции) и сохраняет результат в destPath в формате JPEG.
        /// </summary>
        public static void ResizeAndSave(string sourcePath, string destPath)
        {
            using (var original = Image.FromFile(sourcePath))
            using (var resized = new Bitmap(TargetWidth, TargetHeight))
            {
                resized.SetResolution(original.HorizontalResolution, original.VerticalResolution);

                // Масштаб "заполнить и обрезать по центру", чтобы итог был ровно 300x200 без искажений.
                float scale = System.Math.Max((float)TargetWidth / original.Width, (float)TargetHeight / original.Height);
                int scaledWidth = (int)System.Math.Round(original.Width * scale);
                int scaledHeight = (int)System.Math.Round(original.Height * scale);
                int offsetX = (scaledWidth - TargetWidth) / 2;
                int offsetY = (scaledHeight - TargetHeight) / 2;

                using (var graphics = Graphics.FromImage(resized))
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = SmoothingMode.HighQuality;
                    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    graphics.DrawImage(original, new Rectangle(-offsetX, -offsetY, scaledWidth, scaledHeight));
                }

                string directory = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                ImageCodecInfo jpegEncoder = ImageCodecInfo.GetImageEncoders()
                    .First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                var encoderParams = new EncoderParameters(1);
                encoderParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 90L);

                resized.Save(destPath, jpegEncoder, encoderParams);
            }
        }

        /// <summary>Удаляет файл фото, если он существует. Не бросает исключение при ошибке доступа.</summary>
        public static void DeleteIfExists(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    File.Delete(path);
            }
            catch (System.IO.IOException)
            {
                // Файл занят/недоступен — не критично для основной операции, просто не удаляем.
            }
        }
    }
}
