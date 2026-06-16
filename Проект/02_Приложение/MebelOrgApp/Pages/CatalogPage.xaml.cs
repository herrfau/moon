using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using MebelOrgApp.Data;
using MebelOrgApp.Models;
using MebelOrgApp.Session;

namespace MebelOrgApp.Pages
{
    public partial class CatalogPage : Page
    {
        private List<Product> _allProducts = new List<Product>();

        // Поиск/сортировка/фильтр — менеджеру и администратору (по заданию, Модуль 1).
        public bool IsManagerOrAdmin => AppSession.IsManager || AppSession.IsAdministrator;

        // Добавление/редактирование/удаление товара — только администратору (по заданию, Модуль 3:
        // "Добавлять и Редактировать данные может только администратор").
        public bool IsAdministrator => AppSession.IsAdministrator;

        public CatalogPage()
        {
            InitializeComponent();
            DataContext = this;
            Loaded += CatalogPage_Loaded;
        }

        private void CatalogPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                _allProducts = ProductRepository.GetAll();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить список товаров из базы данных.\n\n" + ex.Message,
                    "Ошибка подключения",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            // Guard: SelectionChanged у ComboBox с IsSelected="True" в XAML срабатывает
            // синхронно во время InitializeComponent(), до того как парсер доходит до
            // карточного списка (он объявлен ниже в разметке) и присваивает поле ProductsList.
            // Без этой проверки — NullReferenceException при первом запуске страницы.
            if (ProductsList == null) return;
            if (_allProducts == null) return;

            IEnumerable<Product> query = _allProducts;

            // Поиск по всем текстовым полям одновременно (по заданию).
            string search = SearchTextBox?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p =>
                    Contains(p.ProductName, search) ||
                    Contains(p.Article, search) ||
                    Contains(p.Description, search) ||
                    Contains(p.CategoryName, search) ||
                    Contains(p.ManufacturerName, search) ||
                    Contains(p.SupplierName, search) ||
                    Contains(p.UnitName, search));
            }

            string discountTag = (DiscountComboBox?.SelectedItem as ComboBoxItem)?.Tag as string;
            switch (discountTag)
            {
                case "Low":
                    query = query.Where(p => p.Discount >= 0 && p.Discount <= 10.99m);
                    break;
                case "Mid":
                    query = query.Where(p => p.Discount >= 11 && p.Discount <= 14.99m);
                    break;
                case "High":
                    query = query.Where(p => p.Discount >= 15);
                    break;
                // "All" / null -> без фильтра по скидке
            }

            string sortTag = (SortComboBox?.SelectedItem as ComboBoxItem)?.Tag as string;
            switch (sortTag)
            {
                case "NameDesc":
                    query = query.OrderByDescending(p => p.ProductName);
                    break;
                case "PriceAsc":
                    query = query.OrderBy(p => p.Price);
                    break;
                case "PriceDesc":
                    query = query.OrderByDescending(p => p.Price);
                    break;
                case "DiscountAsc":
                    query = query.OrderBy(p => p.Discount);
                    break;
                case "DiscountDesc":
                    query = query.OrderByDescending(p => p.Discount);
                    break;
                case "StockAsc":
                    query = query.OrderBy(p => p.StockQuantity);
                    break;
                case "StockDesc":
                    query = query.OrderByDescending(p => p.StockQuantity);
                    break;
                default: // "NameAsc"
                    query = query.OrderBy(p => p.ProductName);
                    break;
            }

            ProductsList.ItemsSource = query.ToList();
        }

        /// <summary>Регистронезависимая проверка вхождения подстроки с защитой от null.</summary>
        private static bool Contains(string value, string search) =>
            value != null && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            var product = (sender as Button)?.Tag as Product;
            if (product == null) return;
            OpenEditWindow(product);
        }

        private void OpenEditWindow(Product existing)
        {
            if (ProductEditWindow.IsOpen)
            {
                MessageBox.Show("Окно редактирования товара уже открыто. Закройте его перед тем, как открыть новое.",
                    "Действие недоступно", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var window = new ProductEditWindow(existing) { Owner = Window.GetWindow(this) };
            window.ShowDialog();

            if (window.SaveSucceeded)
                LoadProducts();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var product = (sender as Button)?.Tag as Product;
            if (product == null) return;

            try
            {
                if (ProductRepository.IsReferencedInOrders(product.ProductId))
                {
                    MessageBox.Show(
                        $"Невозможно удалить товар \"{product.ProductName}\" — он присутствует в одном или нескольких заказах.",
                        "Удаление запрещено",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var confirm = MessageBox.Show(
                    $"Удалить товар \"{product.ProductName}\"?",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes) return;

                ProductRepository.Delete(product.ProductId);
                LoadProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось удалить товар.\n\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
