using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using MebelOrgApp.Data;
using MebelOrgApp.Models;

namespace MebelOrgApp.Pages
{
    public partial class ProductEditWindow : Window
    {
        /// <summary>Запрет открытия второго окна редактирования одновременно (по заданию).</summary>
        public static bool IsOpen { get; private set; }

        // Единая точка для пути к Photos — см. ImageHelper.GetDisplayPath (там же фолбэк на picture.png).
        private static string PhotosFolder => ImageHelper.PhotosFolder;

        private readonly Product _existing;   // null => режим добавления
        private string _pendingPhotoSourcePath; // путь к новому фото, выбранному пользователем (ещё не сохранён в Photos)
        private string _newPhotoFileName;       // имя файла, которое будет записано в PhotoPath при сохранении

        public bool SaveSucceeded { get; private set; }

        public ProductEditWindow(Product existing = null)
        {
            InitializeComponent();
            _existing = existing;
            IsOpen = true;
            Closed += (s, e) => IsOpen = false;

            Loaded += (s, e) => LoadLookupsAndFill();
        }

        private void LoadLookupsAndFill()
        {
            try
            {
                CategoryComboBox.ItemsSource = LookupRepository.GetCategories();
                ManufacturerComboBox.ItemsSource = LookupRepository.GetManufacturers();
                SupplierComboBox.ItemsSource = LookupRepository.GetSuppliers();
                UnitComboBox.ItemsSource = LookupRepository.GetUnits();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить справочники из базы данных.\n\n" + ex.Message,
                    "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            // Фото: показываем существующее, либо заглушку picture.png (по заданию — и для
            // нового товара, и если файл физически отсутствует). Грузим всегда, до раннего
            // return для режима добавления, иначе для нового товара поле осталось бы пустым.
            string photoPath = ImageHelper.GetDisplayPath(_existing?.PhotoPath);
            try
            {
                PhotoPreview.Source = LoadBitmapNoLock(photoPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить изображение (" + photoPath + ").\n\n" + ex.Message,
                    "Ошибка загрузки изображения", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            if (_existing == null)
            {
                Title = "Добавление товара";
                ProductIdText.Text = "(новый товар)";
                DiscountTextBox.Text = "0";
                return;
            }

            Title = "Редактирование товара";
            ProductIdText.Text = _existing.ProductId.ToString(CultureInfo.InvariantCulture);
            ArticleTextBox.Text = _existing.Article;
            NameTextBox.Text = _existing.ProductName;
            PriceTextBox.Text = _existing.Price.ToString(CultureInfo.InvariantCulture);
            DiscountTextBox.Text = _existing.Discount.ToString(CultureInfo.InvariantCulture);
            StockTextBox.Text = _existing.StockQuantity.ToString(CultureInfo.InvariantCulture);
            DescriptionTextBox.Text = _existing.Description;

            SelectComboBoxItem(CategoryComboBox, ((Category c) => c.CategoryId == _existing.CategoryId));
            SelectComboBoxItem(ManufacturerComboBox, ((Manufacturer m) => m.ManufacturerId == _existing.ManufacturerId));
            SelectComboBoxItem(SupplierComboBox, ((Supplier s) => s.SupplierId == _existing.SupplierId));
            SelectComboBoxItem(UnitComboBox, ((Unit u) => u.UnitId == _existing.UnitId));
        }

        private static void SelectComboBoxItem<T>(System.Windows.Controls.ComboBox box, Func<T, bool> predicate)
        {
            if (box.ItemsSource == null) return;
            foreach (var item in box.ItemsSource)
            {
                if (item is T typed && predicate(typed))
                {
                    box.SelectedItem = item;
                    return;
                }
            }
        }

        private static BitmapImage LoadBitmapNoLock(string path)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit(); // без BeginInit() EndInit() не запускает декодирование -> Source остаётся пустым
            bitmap.CacheOption = BitmapCacheOption.OnLoad; // чтобы не держать файл открытым/заблокированным
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }

        private void ChoosePhoto_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp",
                Title = "Выбор фото товара"
            };

            if (dialog.ShowDialog(this) == true)
            {
                _pendingPhotoSourcePath = dialog.FileName;
                PhotoPreview.Source = LoadBitmapNoLock(dialog.FileName);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string article = ArticleTextBox.Text?.Trim();
            string name = NameTextBox.Text?.Trim();

            if (string.IsNullOrEmpty(article) || string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Заполните обязательные поля: Артикул и Наименование.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var category = CategoryComboBox.SelectedItem as Category;
            var manufacturer = ManufacturerComboBox.SelectedItem as Manufacturer;
            var supplier = SupplierComboBox.SelectedItem as Supplier;
            var unit = UnitComboBox.SelectedItem as Unit;

            if (category == null || manufacturer == null || supplier == null || unit == null)
            {
                MessageBox.Show("Заполните обязательные поля: Категория, Производитель, Поставщик, Единица измерения.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TryParseDecimal(PriceTextBox.Text, out decimal price) || price < 0)
            {
                MessageBox.Show("Поле \"Цена\" должно быть положительным числом.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string discountText = string.IsNullOrWhiteSpace(DiscountTextBox.Text) ? "0" : DiscountTextBox.Text;
            if (!TryParseDecimal(discountText, out decimal discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Поле \"Скидка\" должно быть числом от 0 до 100.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(StockTextBox.Text?.Trim(), out int stock) || stock < 0)
            {
                MessageBox.Show("Поле \"Остаток\" должно быть целым неотрицательным числом.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string oldPhotoFileName = _existing?.PhotoPath;
            string photoFileNameToSave = oldPhotoFileName;

            try
            {
                if (_pendingPhotoSourcePath != null)
                {
                    string ext = ".jpg";
                    string newFileName = (_existing != null ? _existing.ProductId.ToString(CultureInfo.InvariantCulture) : Guid.NewGuid().ToString("N")) + ext;
                    string destPath = Path.Combine(PhotosFolder, newFileName);

                    ImageHelper.ResizeAndSave(_pendingPhotoSourcePath, destPath);
                    photoFileNameToSave = newFileName;
                    _newPhotoFileName = newFileName;
                }

                var product = new Product
                {
                    ProductId = _existing?.ProductId ?? 0,
                    Article = article,
                    ProductName = name,
                    UnitId = unit.UnitId,
                    Price = price,
                    StockQuantity = stock,
                    Discount = discount,
                    Description = string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text.Trim(),
                    PhotoPath = photoFileNameToSave,
                    CategoryId = category.CategoryId,
                    ManufacturerId = manufacturer.ManufacturerId,
                    SupplierId = supplier.SupplierId
                };

                if (_existing == null)
                    ProductRepository.Insert(product);
                else
                    ProductRepository.Update(product);

                // Если фото заменили на новое и старое отличается по имени — удаляем старый файл.
                if (_newPhotoFileName != null && !string.IsNullOrEmpty(oldPhotoFileName) &&
                    !string.Equals(oldPhotoFileName, _newPhotoFileName, StringComparison.OrdinalIgnoreCase))
                {
                    ImageHelper.DeleteIfExists(Path.Combine(PhotosFolder, oldPhotoFileName));
                }

                SaveSucceeded = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить товар.\n\n" + ex.Message,
                    "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>Парсинг decimal с поддержкой и точки, и запятой как разделителя дробной части.</summary>
        private static bool TryParseDecimal(string text, out decimal value)
        {
            text = (text ?? string.Empty).Trim().Replace(',', '.');
            return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
