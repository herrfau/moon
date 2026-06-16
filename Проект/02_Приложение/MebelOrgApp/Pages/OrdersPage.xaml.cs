using System;
using System.Windows;
using System.Windows.Controls;
using MebelOrgApp.Data;
using MebelOrgApp.Models;
using MebelOrgApp.Session;

namespace MebelOrgApp.Pages
{
    public partial class OrdersPage : Page
    {
        // Просмотр заказов — менеджеру и администратору (по заданию, Модуль 1).
        public bool IsManagerOrAdmin => AppSession.IsManager || AppSession.IsAdministrator;

        // Добавление/редактирование/удаление заказа — только администратору (по заданию, Модуль 3).
        public bool IsAdministrator => AppSession.IsAdministrator;

        public OrdersPage()
        {
            InitializeComponent();
            DataContext = this;
            Loaded += OrdersPage_Loaded;
        }

        private void OrdersPage_Loaded(object sender, RoutedEventArgs e)
        {
            // DataGridColumn не входит в визуальное дерево — RelativeSource/Binding на нём
            // не резолвится, поэтому видимость колонки с кнопками выставляется кодом.
            ActionsColumn.Visibility = IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                OrdersGrid.ItemsSource = OrderRepository.GetAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить список заказов из базы данных.\n\n" + ex.Message,
                    "Ошибка подключения",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            var order = (sender as Button)?.Tag as Order;
            if (order == null) return;
            OpenEditWindow(order);
        }

        private void OpenEditWindow(Order existing)
        {
            if (OrderEditWindow.IsOpen)
            {
                MessageBox.Show("Окно редактирования заказа уже открыто. Закройте его перед тем, как открыть новое.",
                    "Действие недоступно", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var window = new OrderEditWindow(existing) { Owner = Window.GetWindow(this) };
            window.ShowDialog();

            if (window.SaveSucceeded)
                LoadOrders();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var order = (sender as Button)?.Tag as Order;
            if (order == null) return;

            try
            {
                var confirm = MessageBox.Show(
                    $"Удалить заказ №{order.OrderId}?",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes) return;

                OrderRepository.Delete(order.OrderId);
                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось удалить заказ.\n\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
