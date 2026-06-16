using System.Windows;
using System.Windows.Controls;
using MebelOrgApp.Session;

namespace MebelOrgApp.Pages
{
    public partial class HomePage : Page
    {
        public HomePage()
        {
            InitializeComponent();
            Loaded += (s, e) =>
            {
                WelcomeText.Text = AppSession.IsGuest
                    ? "Вы вошли как гость"
                    : $"Добро пожаловать, {AppSession.CurrentUser.FullName}! Роль: {AppSession.CurrentUser.RoleName}";

                // Заказы — менеджеру и администратору (по заданию, Модуль 1).
                OrdersButton.Visibility = (AppSession.IsManager || AppSession.IsAdministrator)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            };
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            AppSession.LogOut();
            NavigationService.Navigate(new LoginPage());
        }

        private void CatalogButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new CatalogPage());
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrdersPage());
        }
    }
}
