using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using MebelOrgApp.Data;
using MebelOrgApp.Models;

namespace MebelOrgApp.Pages
{
    public partial class OrderEditWindow : Window
    {
        /// <summary>Запрет открытия второго окна редактирования одновременно (по заданию).</summary>
        public static bool IsOpen { get; private set; }

        private readonly Order _existing; // null => режим добавления
        private readonly ObservableCollection<OrderItem> _items = new ObservableCollection<OrderItem>();

        public bool SaveSucceeded { get; private set; }

        public OrderEditWindow(Order existing = null)
        {
            InitializeComponent();
            _existing = existing;
            IsOpen = true;
            Closed += (s, e) => IsOpen = false;

            ItemsGrid.ItemsSource = _items;
            Loaded += (s, e) => LoadLookupsAndFill();
        }

        private void LoadLookupsAndFill()
        {
            try
            {
                StatusComboBox.ItemsSource = LookupRepository.GetOrderStatuses();
                ClientComboBox.ItemsSource = LookupRepository.GetClients();
                PickupPointComboBox.ItemsSource = LookupRepository.GetPickupPoints();
                ProductComboBox.ItemsSource = ProductRepository.GetAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить справочники из базы данных.\n\n" + ex.Message,
                    "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            if (_existing == null)
            {
                Title = "Добавление заказа";
                OrderIdText.Text = "(новый заказ)";
                OrderDatePicker.SelectedDate = DateTime.Today;
                DeliveryDatePicker.SelectedDate = DateTime.Today;
                return;
            }

            Title = "Редактирование заказа";
            OrderIdText.Text = _existing.OrderId.ToString(CultureInfo.InvariantCulture);
            OrderDatePicker.SelectedDate = _existing.OrderDate;
            DeliveryDatePicker.SelectedDate = _existing.DeliveryDate;
            PickupCodeTextBox.Text = _existing.PickupCode.ToString(CultureInfo.InvariantCulture);

            SelectComboBoxItem(StatusComboBox, ((OrderStatus s) => s.OrderStatusId == _existing.OrderStatusId));
            SelectComboBoxItem(ClientComboBox, ((User u) => u.UserId == _existing.ClientId));
            SelectComboBoxItem(PickupPointComboBox, ((PickupPoint p) => p.PickupPointId == _existing.PickupPointId));

            try
            {
                foreach (var item in OrderRepository.GetItems(_existing.OrderId))
                    _items.Add(item);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить позиции заказа из базы данных.\n\n" + ex.Message,
                    "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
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

        private void AddItem_Click(object sender, RoutedEventArgs e)
        {
            var product = ProductComboBox.SelectedItem as Product;
            if (product == null)
            {
                MessageBox.Show("Выберите товар.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(QuantityTextBox.Text?.Trim(), out int quantity) || quantity <= 0)
            {
                MessageBox.Show("Поле \"Кол-во\" должно быть целым числом больше нуля.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // В одном заказе товар не может повторяться (UNIQUE (OrderId, ProductId) в БД).
            if (_items.Any(i => i.ProductId == product.ProductId))
            {
                MessageBox.Show($"Товар \"{product.ProductName}\" уже добавлен в этот заказ. Измените количество в существующей строке вместо добавления повторной.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _items.Add(new OrderItem
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                Article = product.Article,
                Quantity = quantity
            });

            QuantityTextBox.Text = string.Empty;
        }

        private void RemoveItem_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as System.Windows.Controls.Button)?.Tag as OrderItem;
            if (item == null) return;
            _items.Remove(item);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrderDatePicker.SelectedDate == null || DeliveryDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Заполните обязательные поля: Дата заказа и Дата доставки.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DeliveryDatePicker.SelectedDate.Value < OrderDatePicker.SelectedDate.Value)
            {
                MessageBox.Show("Дата доставки не может быть раньше даты заказа.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(PickupCodeTextBox.Text?.Trim(), out int pickupCode) || pickupCode <= 0)
            {
                MessageBox.Show("Поле \"Код выдачи\" должно быть целым числом больше нуля.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var status = StatusComboBox.SelectedItem as OrderStatus;
            var client = ClientComboBox.SelectedItem as User;
            var pickupPoint = PickupPointComboBox.SelectedItem as PickupPoint;

            if (status == null || client == null || pickupPoint == null)
            {
                MessageBox.Show("Заполните обязательные поля: Статус заказа, Клиент, Пункт выдачи.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_items.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы одну позицию заказа.",
                    "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var order = new Order
                {
                    OrderId = _existing?.OrderId ?? 0,
                    OrderDate = OrderDatePicker.SelectedDate.Value,
                    DeliveryDate = DeliveryDatePicker.SelectedDate.Value,
                    PickupCode = pickupCode,
                    OrderStatusId = status.OrderStatusId,
                    ClientId = client.UserId,
                    PickupPointId = pickupPoint.PickupPointId
                };

                var itemsList = _items.ToList();

                if (_existing == null)
                    OrderRepository.Insert(order, itemsList);
                else
                    OrderRepository.Update(order, itemsList);

                SaveSucceeded = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить заказ.\n\n" + ex.Message,
                    "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
